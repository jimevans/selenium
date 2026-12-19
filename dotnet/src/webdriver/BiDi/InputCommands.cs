// <copyright file="InputCommands.cs" company="Selenium Committers">
// Licensed to the Software Freedom Conservancy (SFC) under one
// or more contributor license agreements.  See the NOTICE file
// distributed with this work for additional information
// regarding copyright ownership.  The SFC licenses this file
// to you under the Apache License, Version 2.0 (the
// "License"); you may not use this file except in compliance
// with the License.  You may obtain a copy of the License at
//
//   http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing,
// software distributed under the License is distributed on an
// "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
// KIND, either express or implied.  See the License for the
// specific language governing permissions and limitations
// under the License.
// </copyright>

using System.Collections;
using System.Diagnostics;
using OpenQA.Selenium.Internal.Logging;
using WebDriverBiDi;
using WebDriverBiDi.Input;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The commands that use the mouse and keyboard.
/// </summary>
internal sealed class InputCommands : ICommandGroup
{
    private const string ClickPointerId = "mouse";

    private static readonly ILogger _logger = Log.GetLogger<InputCommands>();

    private readonly BiDiSession session;
    private readonly PageWaiter waiter;
    private readonly ScriptRunner scripts;
    private readonly NavigationSettler settler;
    private readonly FrameLocator frames;
    private readonly PointerTracker pointers = new();

    public InputCommands(BiDiSession session, PageWaiter waiter, ScriptRunner scripts, NavigationSettler settler, FrameLocator frames)
    {
        this.session = session;
        this.waiter = waiter;
        this.scripts = scripts;
        this.settler = settler;
        this.frames = frames;
    }

    /// <summary>
    /// Gets the context to send actions to. Chrome puts input in the wrong place when it is sent to a frame, so it is
    /// sent to the window, with positions worked out here.
    /// </summary>
    private string InputContext
    {
        get { return this.session.IsFirefox ? this.session.CurrentContext : this.session.CurrentWindow; }
    }

    /// <inheritdoc/>
    public void AddHandlers(Dictionary<string, CommandHandler> handlers)
    {
        handlers[DriverCommand.ClickElement] = this.ClickAsync;
        handlers[DriverCommand.ClearElement] = this.ClearAsync;
        handlers[DriverCommand.SendKeysToElement] = this.SendKeysAsync;
        handlers[DriverCommand.Actions] = this.PerformActionsAsync;
        handlers[DriverCommand.CancelActions] = this.ReleaseActionsAsync;
    }

    private async Task<object?> ClickAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        long activityBefore = await this.BeginInputAsync(cancellationToken).ConfigureAwait(false);
        object? point = await this.PrepareInputAsync(() => this.scripts.CallAsync(PageFunctions.PrepareClick, [ElementReference.ForElement(parameters)], cancellationToken), cancellationToken).ConfigureAwait(false);
        if (point is Dictionary<string, object?> position)
        {
            ViewportPoint frame = await this.frames.GetFramePositionAsync(cancellationToken).ConfigureAwait(false);
            ViewportPoint target = new(ScriptValues.ReadDouble(position, "x") + frame.X, ScriptValues.ReadDouble(position, "y") + frame.Y);
            PointerSourceActions mouse = new(ClickPointerId) { Parameters = new PointerParameters { PointerType = PointerType.Mouse } };
            if (!this.pointers.MoveTo(ClickPointerId, target))
            {
                // Chrome does not report a move to where the mouse already is, but pages expect one before a click.
                mouse.Actions.Add(new PointerMoveAction { X = target.X > 0 ? target.X - 1 : target.X + 1, Y = target.Y, Origin = Origin.Viewport });
            }

            mouse.Actions.Add(new PointerMoveAction { X = target.X, Y = target.Y, Origin = Origin.Viewport });
            mouse.Actions.Add(new PointerDownAction(0));
            mouse.Actions.Add(new PointerUpAction(0));
            await this.SendInputAsync([mouse], this.session.CurrentWindow, activityBefore, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await this.scripts.ActAsync(PageFunctions.SelectOption, [ElementReference.ForElement(parameters)], cancellationToken).ConfigureAwait(false);
            await this.settler.SettleAsync(activityBefore, null, cancellationToken).ConfigureAwait(false);
        }

        return null;
    }

    private async Task<object?> ClearAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        await this.scripts.CallAsync(PageFunctions.ScrollIntoView, [ElementReference.ForElement(parameters)], cancellationToken).ConfigureAwait(false);
        long activityBefore = this.session.State.GetActivityCount(this.session.CurrentContext);
        await this.scripts.ActAsync(PageFunctions.Clear, [ElementReference.ForElement(parameters)], cancellationToken).ConfigureAwait(false);
        await this.settler.SettleAsync(activityBefore, false, cancellationToken).ConfigureAwait(false);
        return null;
    }

    private async Task<object?> SendKeysAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        long activityBefore = await this.BeginInputAsync(cancellationToken).ConfigureAwait(false);
        string text = parameters["text"]!.ToString()!;
        object? kind = await this.PrepareInputAsync(() => this.scripts.ActAsync(PageFunctions.PrepareSendKeys, [ElementReference.ForElement(parameters), text, this.session.StrictFileInteractability], cancellationToken), cancellationToken).ConfigureAwait(false);
        if (kind is "file")
        {
            SetFilesCommandParameters command = new(this.session.CurrentContext, ElementReference.ToSharedReference(parameters));
            command.Files.AddRange(text.Split('\n'));
            await this.SendInputAsync(this.session.Connection.Input.SetFilesAsync(command, System.Threading.Timeout.InfiniteTimeSpan, cancellationToken), activityBefore, cancellationToken).ConfigureAwait(false);
        }
        else if (kind is "type")
        {
            await this.SendInputAsync([KeySequence.Create(text)], this.session.CurrentContext, activityBefore, cancellationToken).ConfigureAwait(false);
        }

        return null;
    }

    private async Task<object?> PerformActionsAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        long activityBefore = await this.BeginInputAsync(cancellationToken).ConfigureAwait(false);
        List<Dictionary<string, object>> sources = ((IEnumerable)parameters["actions"]!).Cast<Dictionary<string, object>>().ToList();
        Dictionary<string, ViewportPoint> elements = await this.LocateOriginsAsync(sources, cancellationToken).ConfigureAwait(false);
        if (!this.session.IsFirefox)
        {
            // In a frame, Chrome allows for neither a scrolled parent nor the frame's offset in relative moves, so the
            // positions are worked out here and the input goes to the window.
            ViewportPoint frame = await this.frames.GetFramePositionAsync(cancellationToken).ConfigureAwait(false);
            object? size = await this.scripts.CallAsync(PageFunctions.GetViewportSize, [], cancellationToken, this.session.CurrentWindow).ConfigureAwait(false);
            ViewportSize viewport = new(ScriptValues.ReadDouble(size, "width"), ScriptValues.ReadDouble(size, "height"));
            bool isInFrame = this.session.CurrentContext != this.session.CurrentWindow;
            sources = this.pointers.Place(sources, elements, isInFrame, frame, viewport);
        }

        await this.SendInputAsync([.. sources.Select(ActionConverter.ConvertSource)], this.InputContext, activityBefore, cancellationToken).ConfigureAwait(false);
        return null;
    }

    private async Task<object?> ReleaseActionsAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        this.session.EnsureContext();
        long activityBefore = this.session.State.GetActivityCount(this.session.CurrentContext);
        this.pointers.Reset();
        await this.scripts.CallAsync(PageFunctions.ResetNavigations, [], cancellationToken).ConfigureAwait(false);
        Task release = this.session.Connection.Input.ReleaseActionsAsync(new ReleaseActionsCommandParameters(this.InputContext), System.Threading.Timeout.InfiniteTimeSpan, cancellationToken);
        await this.SendInputAsync(release, activityBefore, cancellationToken).ConfigureAwait(false);
        return null;
    }

    /// <summary>
    /// Runs the checks that come before input, repeating them for as long as the implicit wait allows while the element
    /// cannot be used.
    /// </summary>
    private async Task<object?> PrepareInputAsync(Func<Task<object?>> check, CancellationToken cancellationToken)
    {
        Stopwatch elapsed = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return await check().ConfigureAwait(false);
            }
            catch (BiDiCommandException ex) when (ex.Error == WebDriverError.ElementNotInteractable && !this.session.Timeouts.ImplicitWaitHasExpired(elapsed))
            {
                await Task.Delay(SessionTimeouts.ImplicitWaitInterval, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Makes the current window the one that gets input.
    /// </summary>
    /// <returns>The activity count of the current context before the input, for waiting on what the input starts.</returns>
    private async Task<long> BeginInputAsync(CancellationToken cancellationToken)
    {
        this.session.EnsureContext();
        await this.session.BringToFrontAsync(cancellationToken).ConfigureAwait(false);
        return this.session.State.GetActivityCount(this.session.CurrentContext);
    }

    /// <summary>
    /// Finds the elements that actions start from, and brings those that scrolling starts from into view.
    /// </summary>
    private async Task<Dictionary<string, ViewportPoint>> LocateOriginsAsync(List<Dictionary<string, object>> sources, CancellationToken cancellationToken)
    {
        Dictionary<string, object?> elements = [];
        Dictionary<string, object?> scrolled = [];
        foreach (Dictionary<string, object> source in sources)
        {
            foreach (Dictionary<string, object> action in ((IEnumerable)source["actions"]).Cast<Dictionary<string, object>>())
            {
                if (action.TryGetValue("origin", out object? origin) && origin is IDictionary reference)
                {
                    string id = reference[WebElement.ElementReferencePropertyName]!.ToString()!;
                    elements[id] = reference;
                    if (source["type"] is "wheel")
                    {
                        scrolled[id] = reference;
                    }
                }
            }
        }

        object? result = await this.scripts.CallAsync(PageFunctions.PrepareActions, [elements.Values.ToArray(), scrolled.Values.ToArray()], cancellationToken).ConfigureAwait(false);
        object?[] points = result as object?[] ?? [];
        Dictionary<string, ViewportPoint> positions = [];
        string[] ids = [.. elements.Keys];
        for (int i = 0; i < points.Length; i++)
        {
            positions[ids[i]] = new ViewportPoint(ScriptValues.ReadDouble(points[i], "x"), ScriptValues.ReadDouble(points[i], "y"));
        }

        return positions;
    }

    private Task SendInputAsync(SourceActions[] sources, string context, long activityBefore, CancellationToken cancellationToken)
    {
        PerformActionsCommandParameters command = new(context);
        command.Actions.AddRange(sources);
        return this.SendInputAsync(this.session.Connection.Input.PerformActionsAsync(command, System.Threading.Timeout.InfiniteTimeSpan, cancellationToken), activityBefore, cancellationToken);
    }

    /// <summary>
    /// Waits for input to be handled, and then for any navigation it began.
    /// </summary>
    private async Task SendInputAsync(Task input, long activityBefore, CancellationToken cancellationToken)
    {
        // Actions can contain pauses of any length, so there is no time limit.
        string context = this.session.CurrentContext;
        try
        {
            if (!await this.waiter.FinishesBeforePromptAsync(input, null, WebDriverError.Timeout, cancellationToken).ConfigureAwait(false))
            {
                this.session.BlockedInput = input;
                return;
            }
        }
        catch (WebDriverBiDiErrorResponseException ex) when (ex.ErrorCode == ErrorCode.NoSuchFrame)
        {
            // The input did what it should, and that removed the frame or window it was sent to.
            _logger.Debug($"Input closed the window or frame it was sent to: {ex.ProtocolErrorMessage}");
            await this.waiter.WaitForStateAsync(() => !this.session.State.Exists(context), PageWaiter.AnnouncementTimeout, cancellationToken).ConfigureAwait(false);
            return;
        }

        await this.settler.SettleAsync(activityBefore, null, cancellationToken).ConfigureAwait(false);
    }
}
