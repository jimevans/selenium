// <copyright file="HttpFallback.cs" company="Selenium Committers">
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
using OpenQA.Selenium.Internal.Logging;
using WebDriverBiDi.Script;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Runs the commands that BiDi cannot over classic HTTP, in the same session.
/// </summary>
internal sealed class HttpFallback
{
    private static readonly ILogger _logger = Log.GetLogger<HttpFallback>();

    /// <summary>
    /// Commands that go over classic HTTP even though the session uses BiDi.
    /// </summary>
    // ****************************************************************************************************************
    // CLASSIC HTTP FALLBACK: every entry here is a gap in WebDriver BiDi. Remove an entry as soon as its reason is gone.
    // Commands registered through TryAddCommand also use HTTP, because an HTTP end point is all that describes them.
    // ****************************************************************************************************************
    private static readonly HashSet<string> httpCommands =
    [
        // Asks the server, not the session.
        DriverCommand.Status,

        // BiDi can find elements by role and label but cannot read them.
        DriverCommand.GetComputedAccessibleLabel,
        DriverCommand.GetComputedAccessibleRole,

        // BiDi has no module for virtual authenticators.
        DriverCommand.AddVirtualAuthenticator,
        DriverCommand.RemoveVirtualAuthenticator,
        DriverCommand.AddCredential,
        DriverCommand.GetCredentials,
        DriverCommand.RemoveCredential,
        DriverCommand.RemoveAllCredentials,
        DriverCommand.SetUserVerified,

        // These are end points of Selenium Grid, not of the browser.
        DriverCommand.UploadFile,
        DriverCommand.GetDownloadableFiles,
        DriverCommand.DownloadFile,
        DriverCommand.DeleteDownloadableFiles,
        DriverCommand.FireSessionEvent,

        // Chromedriver extensions, including performance logs, which need CDP.
        DriverCommand.GetAvailableLogTypes,
        DriverCommand.GetLog,
    ];

    /// <summary>
    /// Commands that go over classic HTTP and act on the current window, which the browser driver must be sent to first.
    /// </summary>
    // ****************************************************************************************************************
    // CLASSIC HTTP FALLBACK: FedCM's spec defines only classic commands, and no browser offers them over BiDi. Unlike
    // the commands above, these read and act on the dialog of the current window. Remove them once BiDi has a module.
    // ****************************************************************************************************************
    private static readonly HashSet<string> pageHttpCommands =
    [
        DriverCommand.CancelFedCmDialog,
        DriverCommand.SelectFedCmAccount,
        DriverCommand.ClickFedCmDialogButton,
        DriverCommand.GetFedCmAccounts,
        DriverCommand.GetFedCmTitle,
        DriverCommand.GetFedCmDialogType,
        DriverCommand.SetFedCmDelayEnabled,
        DriverCommand.ResetFedCmCooldown,
    ];

    private readonly ICommandExecutor httpExecutor;
    private readonly HashSet<string> registeredCommands;
    private readonly ICollection<string> bidiCommands;
    private readonly BiDiSession session;
    private readonly FrameLocator frames;

    // The window and frame the browser driver thinks are current.
    private string httpWindow;

    // Whether input has gone over HTTP since it was last released.
    private bool hasHttpInput;
    private string httpFrame;

    public HttpFallback(ICommandExecutor httpExecutor, HashSet<string> registeredCommands, ICollection<string> bidiCommands, BiDiSession session, FrameLocator frames)
    {
        this.httpExecutor = httpExecutor;
        this.registeredCommands = registeredCommands;
        this.bidiCommands = bidiCommands;
        this.session = session;
        this.frames = frames;
        this.httpWindow = session.CurrentWindow;
        this.httpFrame = session.CurrentWindow;
    }

    /// <summary>
    /// Gets a value indicating whether commands act on the Firefox browser itself instead of on pages. BiDi has no
    /// such context, so every command then uses HTTP.
    /// </summary>
    public bool UsesChromeContext { get; private set; }

    /// <summary>
    /// Gets a value indicating whether a command can wait for the current page or not.
    /// </summary>
    /// <param name="commandName">The name of the command.</param>
    /// <returns><see langword="true"/> if the command has nothing to do with the page.</returns>
    public static bool IsIndependentOfPage(string commandName)
    {
        return httpCommands.Contains(commandName);
    }

    /// <summary>
    /// Gets a value indicating whether a command uses HTTP.
    /// </summary>
    /// <param name="commandName">The name of the command.</param>
    /// <returns><see langword="true"/> if it does.</returns>
    public bool Handles(string commandName)
    {
        // A browser driver registers its own commands with an HTTP end point, but some of them BiDi can do too.
        return this.UsesChromeContext || httpCommands.Contains(commandName) || pageHttpCommands.Contains(commandName) || (this.registeredCommands.Contains(commandName) && !this.bidiCommands.Contains(commandName));
    }

    /// <summary>
    /// Gets a value indicating whether a command uses HTTP, allowing for what its parameters ask for.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <returns><see langword="true"/> if it does.</returns>
    public bool Handles(Command command)
    {
        return this.Handles(command.Name) || this.SendsPenInputOverHttp(command);
    }

    /// <summary>
    /// Releases the input that went over HTTP, if any did. The browser driver keeps that input's state apart from the
    /// state that BiDi input changes, so releasing over BiDi alone would leave keys or buttons pressed.
    /// </summary>
    /// <param name="command">The command that releases input.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the input is released.</returns>
    public async Task ReleaseHttpInputAsync(Command command, CancellationToken cancellationToken)
    {
        if (!this.hasHttpInput)
        {
            return;
        }

        this.hasHttpInput = false;
        Response response = await this.ExecuteAsync(command, cancellationToken).ConfigureAwait(false);
        if (response.Status != WebDriverResult.Success)
        {
            _logger.Warn($"Releasing the input that was sent over classic HTTP failed: {response.Value}");
        }
    }

    /// <summary>
    /// Sends a command over HTTP, after making the browser driver use the current window and frame.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>The response.</returns>
    public async Task<Response> ExecuteAsync(Command command, CancellationToken cancellationToken)
    {
        if (!this.UsesChromeContext)
        {
            await this.SwitchHttpContextAsync(command.SessionId, cancellationToken).ConfigureAwait(false);
        }

        if (command.Name == DriverCommand.Actions)
        {
            this.hasHttpInput = true;
        }

        Response response = await this.httpExecutor.ExecuteAsync(command, cancellationToken).ConfigureAwait(false);
        if (command.Name == Firefox.FirefoxDriver.SetContextCommand && response.Status == WebDriverResult.Success)
        {
            this.UsesChromeContext = command.Parameters.TryGetValue("context", out object? context) && context is "chrome";
        }

        return response;
    }

    // ****************************************************************************************************************
    // CLASSIC HTTP FALLBACK: over BiDi, Chrome sends no pointer or mouse events while a pen hovers, and reports pen
    // positions that are off by up to two pixels. Over classic HTTP it does both properly, so actions that use a pen go
    // that way in Chrome. Remove this once Chrome's BiDi input handles pens.
    // ****************************************************************************************************************
    private bool SendsPenInputOverHttp(Command command)
    {
        if (this.session.IsFirefox || command.Name != DriverCommand.Actions || command.Parameters is null || !command.Parameters.TryGetValue("actions", out object? actions) || actions is not IEnumerable sources)
        {
            return false;
        }

        foreach (object? source in sources)
        {
            if (source is IDictionary sourceProperties && sourceProperties["parameters"] is IDictionary pointerParameters && pointerParameters["pointerType"] is "pen")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Switches the browser driver to the current window and frame, which it has no other way to know.
    /// </summary>
    private async Task SwitchHttpContextAsync(SessionId? sessionId, CancellationToken cancellationToken)
    {
        if ((this.httpWindow == this.session.CurrentWindow && this.httpFrame == this.session.CurrentContext) || !this.session.State.Exists(this.session.CurrentContext))
        {
            return;
        }

        await SendAsync(DriverCommand.SwitchToWindow, "handle", this.session.CurrentWindow).ConfigureAwait(false);

        Stack<string> frames = new();
        for (string? id = this.session.CurrentContext; id is not null && id != this.session.CurrentWindow; id = this.session.State.GetParentId(id))
        {
            frames.Push(id);
        }

        foreach (string frame in frames)
        {
            SharedReference element = await this.frames.FindFrameElementAsync(frame, cancellationToken).ConfigureAwait(false);
            await SendAsync(DriverCommand.SwitchToFrame, "id", new Dictionary<string, object> { [WebElement.ElementReferencePropertyName] = element.SharedId }).ConfigureAwait(false);
        }

        this.httpWindow = this.session.CurrentWindow;
        this.httpFrame = this.session.CurrentContext;

        async Task SendAsync(string name, string parameter, object value)
        {
            Response response = await this.httpExecutor.ExecuteAsync(new Command(sessionId, name, new() { [parameter] = value }), cancellationToken).ConfigureAwait(false);
            if (response.Status != WebDriverResult.Success)
            {
                throw new BiDiCommandException(WebDriverError.NoSuchWindow, "no such window: the browser driver could not switch to the current window or frame");
            }
        }
    }
}
