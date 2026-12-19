// <copyright file="CaptureCommands.cs" company="Selenium Committers">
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
using System.Globalization;
using WebDriverBiDi.BrowsingContext;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The commands that take screenshots and print.
/// </summary>
internal sealed class CaptureCommands : ICommandGroup
{
    private readonly BiDiSession session;
    private readonly PageWaiter waiter;
    private readonly ScriptRunner scripts;
    private readonly FrameLocator frames;

    public CaptureCommands(BiDiSession session, PageWaiter waiter, ScriptRunner scripts, FrameLocator frames)
    {
        this.session = session;
        this.waiter = waiter;
        this.scripts = scripts;
        this.frames = frames;
    }

    /// <inheritdoc/>
    public void AddHandlers(Dictionary<string, CommandHandler> handlers)
    {
        handlers[DriverCommand.Screenshot] = this.CaptureWindowAsync;
        handlers[DriverCommand.ElementScreenshot] = this.CaptureElementAsync;
        handlers[DriverCommand.Print] = this.PrintAsync;

        // Firefox registers an HTTP end point for this, but BiDi can do it.
        handlers[Firefox.FirefoxDriver.GetFullPageScreenshotCommand] = this.CaptureDocumentAsync;
    }

    private static double? ReadOptional(IDictionary values, string name)
    {
        return values.Contains(name) ? Convert.ToDouble(values[name], CultureInfo.InvariantCulture) : null;
    }

    private async Task<object?> CaptureWindowAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        this.session.EnsureWindow();
        await this.session.BringToFrontAsync(cancellationToken).ConfigureAwait(false);
        return await this.CaptureAsync(new(this.session.CurrentWindow), cancellationToken).ConfigureAwait(false);
    }

    private async Task<object?> CaptureDocumentAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        this.session.EnsureWindow();
        await this.session.BringToFrontAsync(cancellationToken).ConfigureAwait(false);
        return await this.CaptureAsync(new(this.session.CurrentWindow) { Origin = ScreenshotOrigin.Document }, cancellationToken).ConfigureAwait(false);
    }

    private async Task<object?> CaptureElementAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        this.session.EnsureContext();
        await this.session.BringToFrontAsync(cancellationToken).ConfigureAwait(false);
        await this.scripts.CallAsync(PageFunctions.ScrollIntoView, [ElementReference.ForElement(parameters)], cancellationToken).ConfigureAwait(false);

        // Chrome only captures whole windows, so work out where the element is in the window.
        object? size = await this.scripts.CallAsync(
            PageFunctions.GetViewportRect,
            [ElementReference.ForElement(parameters)],
            cancellationToken).ConfigureAwait(false);
        ViewportPoint frame = await this.frames.GetFramePositionAsync(cancellationToken).ConfigureAwait(false);
        BoxClipRectangle clip = new(
            ScriptValues.ReadDouble(size, "x") + frame.X,
            ScriptValues.ReadDouble(size, "y") + frame.Y,
            ScriptValues.ReadDouble(size, "width"),
            ScriptValues.ReadDouble(size, "height"));
        return await this.CaptureAsync(new(this.session.CurrentWindow) { Clip = clip }, cancellationToken).ConfigureAwait(false);
    }

    private async Task<object?> PrintAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        this.session.EnsureWindow();
        PrintCommandParameters command = new(this.session.CurrentWindow)
        {
            Scale = ReadOptional(parameters, "scale"),
            Background = parameters.TryGetValue("background", out object? background) ? (bool)background! : null,
            ShrinkToFit = parameters.TryGetValue("shrinkToFit", out object? shrink) ? (bool)shrink! : null,
            Orientation = parameters.TryGetValue("orientation", out object? orientation) && orientation is "landscape"
                ? WebDriverBiDi.BrowsingContext.PrintOrientation.Landscape
                : null,
        };
        if (parameters.TryGetValue("page", out object? page) && page is IDictionary size)
        {
            command.Page = new PrintPageParameters { Width = ReadOptional(size, "width"), Height = ReadOptional(size, "height") };
        }

        if (parameters.TryGetValue("margin", out object? margin) && margin is IDictionary margins)
        {
            command.Margins = new PrintMarginParameters { Top = ReadOptional(margins, "top"), Bottom = ReadOptional(margins, "bottom"), Left = ReadOptional(margins, "left"), Right = ReadOptional(margins, "right") };
        }

        if (parameters.TryGetValue("pageRanges", out object? ranges) && ranges is IEnumerable list)
        {
            foreach (object? range in list)
            {
                command.PageRanges.Add(range is string text ? text : Convert.ToUInt64(range, CultureInfo.InvariantCulture));
            }
        }

        return (await this.waiter.GetAnswerAsync(this.session.Connection.BrowsingContext.PrintAsync(command, null, cancellationToken), cancellationToken).ConfigureAwait(false)).Data;
    }

    private async Task<object?> CaptureAsync(CaptureScreenshotCommandParameters command, CancellationToken cancellationToken)
    {
        CaptureScreenshotCommandResult result = await this.waiter.GetAnswerAsync(this.session.Connection.BrowsingContext.CaptureScreenshotAsync(command, null, cancellationToken), cancellationToken).ConfigureAwait(false);
        return result.Data;
    }
}
