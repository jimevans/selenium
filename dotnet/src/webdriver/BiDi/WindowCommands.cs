// <copyright file="WindowCommands.cs" company="Selenium Committers">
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

using System.Globalization;
using WebDriverBiDi.Browser;
using WebDriverBiDi.BrowsingContext;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The commands that open, close, choose and resize windows, and choose frames.
/// </summary>
internal sealed class WindowCommands : ICommandGroup
{
    private readonly BiDiSession session;
    private readonly ScriptRunner scripts;

    public WindowCommands(BiDiSession session, ScriptRunner scripts)
    {
        this.session = session;
        this.scripts = scripts;
    }

    /// <inheritdoc/>
    public void AddHandlers(Dictionary<string, CommandHandler> handlers)
    {
        handlers[DriverCommand.GetCurrentWindowHandle] = this.GetWindowHandleAsync;
        handlers[DriverCommand.GetWindowHandles] = this.GetWindowHandlesAsync;
        handlers[DriverCommand.SwitchToWindow] = this.SwitchToWindowAsync;
        handlers[DriverCommand.NewWindow] = this.NewWindowAsync;
        handlers[DriverCommand.Close] = this.CloseAsync;
        handlers[DriverCommand.SwitchToFrame] = this.SwitchToFrameAsync;
        handlers[DriverCommand.SwitchToParentFrame] = this.SwitchToParentFrameAsync;
        handlers[DriverCommand.GetWindowRect] = this.GetWindowRectAsync;
        handlers[DriverCommand.SetWindowRect] = this.SetWindowRectAsync;
        handlers[DriverCommand.MaximizeWindow] = this.MaximizeAsync;
        handlers[DriverCommand.MinimizeWindow] = this.MinimizeAsync;
        handlers[DriverCommand.FullScreenWindow] = this.FullScreenAsync;
    }

    private static long? ReadInteger(Dictionary<string, object?> parameters, string name)
    {
        return parameters.TryGetValue(name, out object? value) && value is not null ? Convert.ToInt64(value, CultureInfo.InvariantCulture) : null;
    }

    private Task<object?> GetWindowHandleAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        this.session.EnsureWindow();
        return Task.FromResult<object?>(this.session.CurrentWindow);
    }

    private async Task<object?> GetWindowHandlesAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        // Chrome can be slightly late to announce a window that a script opened or closed.
        GetTreeCommandResult tree = await this.session.Connection.BrowsingContext.GetTreeAsync(null, null, cancellationToken).ConfigureAwait(false);
        this.session.State.Merge(tree.ContextTree, true);
        return this.session.State.GetWindowIds().Cast<object?>().ToArray();
    }

    private async Task<object?> SwitchToWindowAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        string handle = (string)parameters["handle"]!;
        if (!this.session.State.IsWindow(handle))
        {
            await this.GetWindowHandlesAsync(parameters, cancellationToken).ConfigureAwait(false);
            if (!this.session.State.IsWindow(handle))
            {
                throw new BiDiCommandException(WebDriverError.NoSuchWindow, $"no such window: there is no window with the handle '{handle}'");
            }
        }

        this.session.UseWindow(handle);
        await this.session.ActivateCurrentWindowAsync(cancellationToken).ConfigureAwait(false);
        return null;
    }

    private async Task<object?> NewWindowAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        BrowsingContextInfo opener = await this.session.GetWindowInfoAsync(cancellationToken).ConfigureAwait(false);
        bool isWindow = parameters.TryGetValue("type", out object? type) && type is "window";
        CreateCommandParameters command = new(isWindow ? CreateType.Window : CreateType.Tab) { UserContextId = opener.UserContextId };
        string id = (await this.session.Connection.BrowsingContext.CreateAsync(command, null, cancellationToken).ConfigureAwait(false)).BrowsingContextId;
        this.session.State.ContextCreated(id, null, "about:blank");
        return new Dictionary<string, object?> { ["handle"] = id, ["type"] = isWindow ? "window" : "tab" };
    }

    private async Task<object?> CloseAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        this.session.EnsureWindow();
        string window = this.session.CurrentWindow;
        await this.session.Connection.BrowsingContext.CloseAsync(new WebDriverBiDi.BrowsingContext.CloseCommandParameters(window), null, cancellationToken).ConfigureAwait(false);
        this.session.State.ContextDestroyed(window);
        return this.session.State.GetWindowIds().Cast<object?>().ToArray();
    }

    private async Task<object?> SwitchToFrameAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        object? id = parameters["id"];
        if (id is null)
        {
            this.session.EnsureWindow();
            this.session.UseContext(this.session.CurrentWindow);
            return null;
        }

        this.session.EnsureContext();
        string function = id is IDictionary<string, object> ? PageFunctions.GetFrameByElement : PageFunctions.GetFrameByIndex;
        object? result = await this.scripts.CallAsync(function, [id], cancellationToken).ConfigureAwait(false);
        string frame = result is Dictionary<string, object?> reference && reference.TryGetValue(ScriptValues.WindowReferenceKey, out object? value) && value is string found
            ? found
            : throw new BiDiCommandException(WebDriverError.NoSuchFrame, "no such frame: the frame has no browsing context");

        if (!this.session.State.Exists(frame))
        {
            GetTreeCommandResult tree = await this.session.Connection.BrowsingContext.GetTreeAsync(null, null, cancellationToken).ConfigureAwait(false);
            this.session.State.Merge(tree.ContextTree, false);
        }

        this.session.UseContext(frame);
        return null;
    }

    private Task<object?> SwitchToParentFrameAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        this.session.EnsureContext();
        this.session.UseContext(this.session.State.GetParentId(this.session.CurrentContext) ?? this.session.CurrentWindow);
        return Task.FromResult<object?>(null);
    }

    private async Task<object?> GetWindowRectAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        string clientWindow = (await this.session.GetWindowInfoAsync(cancellationToken).ConfigureAwait(false)).ClientWindowId;
        GetClientWindowsCommandResult result = await this.session.Connection.Browser.GetClientWindowsAsync(null, null, cancellationToken).ConfigureAwait(false);
        ClientWindowInfo info = result.ClientWindows.First(w => w.ClientWindowId == clientWindow);
        return new Dictionary<string, object?> { ["x"] = info.X, ["y"] = info.Y, ["width"] = (long)info.Width, ["height"] = (long)info.Height };
    }

    private async Task<object?> SetWindowRectAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        long? width = ReadInteger(parameters, "width");
        long? height = ReadInteger(parameters, "height");
        if (width < 0 || height < 0)
        {
            throw new BiDiCommandException(WebDriverError.InvalidArgument, "invalid argument: a window cannot have a negative size");
        }

        string clientWindow = (await this.session.GetWindowInfoAsync(cancellationToken).ConfigureAwait(false)).ClientWindowId;
        SetClientWindowStateRectCommandParameters command = new(clientWindow)
        {
            X = ReadInteger(parameters, "x"),
            Y = ReadInteger(parameters, "y"),
            Width = (ulong?)width,
            Height = (ulong?)height,
        };
        return await this.SetClientWindowAsync(command, cancellationToken).ConfigureAwait(false);
    }

    private Task<object?> MaximizeAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.SetWindowStateAsync(ClientWindowNamedState.Maximized, cancellationToken);
    }

    private Task<object?> MinimizeAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.SetWindowStateAsync(ClientWindowNamedState.Minimized, cancellationToken);
    }

    private Task<object?> FullScreenAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.SetWindowStateAsync(ClientWindowNamedState.Fullscreen, cancellationToken);
    }

    private async Task<object?> SetWindowStateAsync(ClientWindowNamedState windowState, CancellationToken cancellationToken)
    {
        string clientWindow = (await this.session.GetWindowInfoAsync(cancellationToken).ConfigureAwait(false)).ClientWindowId;
        return await this.SetClientWindowAsync(new SetClientWindowStateNamedCommandParameters(clientWindow, windowState), cancellationToken).ConfigureAwait(false);
    }

    private async Task<object?> SetClientWindowAsync(SetClientWindowStateCommandParameters command, CancellationToken cancellationToken)
    {
        SetClientWindowStateCommandResult result = await this.session.Connection.Browser.SetClientWindowStateAsync(command, null, cancellationToken).ConfigureAwait(false);
        return new Dictionary<string, object?> { ["x"] = result.X, ["y"] = result.Y, ["width"] = (long)result.Width, ["height"] = (long)result.Height };
    }
}
