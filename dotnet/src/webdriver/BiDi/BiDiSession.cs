// <copyright file="BiDiSession.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Internal.Logging;
using WebDriverBiDi;
using WebDriverBiDi.BrowsingContext;
using WebDriverBiDi.Chromium.BrowsingContext;
using WebDriverBiDi.Chromium.Cdp;
using WebDriverBiDi.Firefox.Debugging;
using WebDriverBiDi.Firefox.Profiler;
using WebDriverBiDi.Firefox.WebExtension;
using WebDriverBiDi.Script;
using WebDriverBiDi.Session;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// A BiDi connection, and the state that classic WebDriver would keep in the browser driver.
/// </summary>
internal sealed class BiDiSession : IAsyncDisposable
{
    private static readonly ILogger _logger = Log.GetLogger<BiDiSession>();

    private static readonly string[] subscribedEvents =
    [
        "browsingContext.contextCreated",
        "browsingContext.contextDestroyed",
        "browsingContext.navigationStarted",
        "browsingContext.navigationCommitted",
        "browsingContext.navigationFailed",
        "browsingContext.navigationAborted",
        "browsingContext.fragmentNavigated",
        "browsingContext.historyUpdated",
        "browsingContext.domContentLoaded",
        "browsingContext.load",
        "browsingContext.downloadWillBegin",
        "browsingContext.userPromptOpened",
        "browsingContext.userPromptClosed",
        "script.realmCreated",
        "script.realmDestroyed",
    ];

    // How many documents the window had shown when its current frame was chosen.
    private long commitsAtFrameSwitch;

    // The window known to be in front, and the windows that were open when that was true.
    private string? frontWindow;
    private string frontWindowPeers = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="BiDiSession"/> class, which is not connected yet.
    /// </summary>
    /// <param name="capabilities">The capabilities returned by the browser driver.</param>
    /// <param name="promptBehavior">The unhandled prompt behavior the user asked for.</param>
    /// <param name="commandTimeout">How long to wait for a BiDi command that has no limit of its own.</param>
    public BiDiSession(Dictionary<string, object?> capabilities, object promptBehavior, TimeSpan commandTimeout)
    {
        this.CommandTimeout = commandTimeout;
        this.PromptBehavior = promptBehavior;
        this.Connection = new BiDiDriver(commandTimeout);
        this.Subscriptions = new EventSubscriptions(this);
        this.Alerts = new AlertHandlers(this);
        this.IsFirefox = capabilities.TryGetValue(CapabilityType.BrowserName, out object? browser) && browser is "firefox";
        this.AddVendorModules();
        this.StrictFileInteractability = capabilities.TryGetValue(CapabilityType.UseStrictFileInteractability, out object? strict) && strict is true;
        if (capabilities.TryGetValue(CapabilityType.PageLoadStrategy, out object? strategy))
        {
            this.WaitsForPages = strategy is not "none";
            this.State.FinishesWhenInteractive = strategy is "eager";
        }

        if (capabilities.TryGetValue(CapabilityType.Timeouts, out object? timeouts) && timeouts is Dictionary<string, object?> initialTimeouts)
        {
            this.Timeouts.Update(initialTimeouts);
        }
    }

    /// <summary>
    /// Gets the BiDi connection.
    /// </summary>
    public BiDiDriver Connection { get; }

    /// <summary>
    /// Gets the subscriptions to events that not every session needs.
    /// </summary>
    public EventSubscriptions Subscriptions { get; }

    /// <summary>
    /// Gets what events have said about windows, frames, navigations and prompts.
    /// </summary>
    public BrowserState State { get; } = new();

    /// <summary>
    /// Gets the user's alert handlers, which decide what happens to each prompt as it opens.
    /// </summary>
    public AlertHandlers Alerts { get; }

    /// <summary>
    /// Gets the timeouts of the session.
    /// </summary>
    public SessionTimeouts Timeouts { get; } = new();

    /// <summary>
    /// Gets how long to wait for a BiDi command that has no limit of its own.
    /// </summary>
    public TimeSpan CommandTimeout { get; }

    /// <summary>
    /// Gets the unhandled prompt behavior the user asked for: a name, or a name for each type of prompt.
    /// </summary>
    public object PromptBehavior { get; }

    /// <summary>
    /// Gets a value indicating whether the browser is Firefox. If not, it is Chrome or Edge, which share their code.
    /// </summary>
    public bool IsFirefox { get; }

    /// <summary>
    /// Gets a value indicating whether files can be sent only to a file input that the keyboard can reach.
    /// </summary>
    public bool StrictFileInteractability { get; }

    /// <summary>
    /// Gets a value indicating whether commands wait for pages to load, which the "none" page load strategy turns off.
    /// </summary>
    public bool WaitsForPages { get; } = true;

    /// <summary>
    /// Gets the window that commands act on.
    /// </summary>
    public string CurrentWindow { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the window or frame that commands act on.
    /// </summary>
    public string CurrentContext { get; private set; } = string.Empty;

    /// <summary>
    /// Gets or sets the input that opened a prompt, which the browser only finishes once the prompt is closed.
    /// </summary>
    public Task? BlockedInput { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the session is being ended, which closes the connection from the other
    /// side.
    /// </summary>
    public bool IsEnding { get; set; }

    /// <summary>
    /// Opens the connection and starts following what happens in the browser.
    /// </summary>
    /// <param name="webSocketUrl">The address of the connection.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the session can be used.</returns>
    public async Task ConnectAsync(string webSocketUrl, CancellationToken cancellationToken)
    {
        this.Connection.TransportConfiguration.LogLevel = _logger.IsEnabled(LogEventLevel.Trace) ? WebDriverBiDiLogLevel.Trace : WebDriverBiDiLogLevel.Warn;
        this.Connection.OnLogMessage.AddObserver(this.LogConnectionMessage);

        await this.Connection.StartAsync(webSocketUrl, cancellationToken).ConfigureAwait(false);
        this.ObserveEvents();

        foreach (string name in subscribedEvents)
        {
            await this.SubscribeAsync(name, cancellationToken).ConfigureAwait(false);
        }

        if (this.IsFirefox)
        {
            // When a page is never shown, such as for a 204 response, Firefox reports only that the request failed.
            await this.SubscribeAsync("network.fetchError", cancellationToken).ConfigureAwait(false);
        }

        await this.Connection.Script.AddPreloadScriptAsync(new AddPreloadScriptCommandParameters(PageScripts.Preload) { Sandbox = PageScripts.Sandbox }, null, cancellationToken).ConfigureAwait(false);

        GetTreeCommandResult tree = await this.Connection.BrowsingContext.GetTreeAsync(null, null, cancellationToken).ConfigureAwait(false);
        this.State.Merge(tree.ContextTree, false);

        // A preload script only affects documents created after it.
        foreach (string id in this.State.GetAllIds())
        {
            try
            {
                await this.Connection.Script.CallFunctionAsync(new CallFunctionCommandParameters(PageScripts.Preload, false, new ContextTarget(id) { Sandbox = PageScripts.Sandbox }), null, cancellationToken).ConfigureAwait(false);
            }
            catch (WebDriverBiDiErrorResponseException ex) when (ex.ErrorCode == ErrorCode.UnsupportedOperation)
            {
                // Observed: started with a profile of the user's, Firefox opens its first page in the parent process,
                // where scripts need system access. The preload script still runs in the documents that come after.
                _logger.Debug($"The preload script could not run in a page that was already open: {ex.ProtocolErrorMessage}");
            }
        }

        this.CurrentWindow = this.State.GetWindowIds().FirstOrDefault()
            ?? throw new WebDriverException("The browser started without a window.");
        this.CurrentContext = this.CurrentWindow;
        this.frontWindow = this.CurrentWindow;
    }

    /// <summary>
    /// Makes a window current, with no frame selected.
    /// </summary>
    /// <param name="id">The ID of the window.</param>
    public void UseWindow(string id)
    {
        this.CurrentWindow = id;
        this.UseContext(id);
    }

    /// <summary>
    /// Makes the current window, or a frame in it, the one that commands act on.
    /// </summary>
    /// <param name="id">The ID of the window or frame.</param>
    public void UseContext(string id)
    {
        this.CurrentContext = id;
        this.commitsAtFrameSwitch = this.State.GetCommitCount(this.CurrentWindow);
    }

    /// <summary>
    /// Checks that the current window is still open.
    /// </summary>
    /// <exception cref="BiDiCommandException">If it is not.</exception>
    public void EnsureWindow()
    {
        if (!this.State.IsWindow(this.CurrentWindow))
        {
            throw new BiDiCommandException(WebDriverError.NoSuchWindow, "no such window: the current window has been closed");
        }
    }

    /// <summary>
    /// Checks that the current window or frame still exists.
    /// </summary>
    /// <exception cref="BiDiCommandException">If it does not.</exception>
    public void EnsureContext()
    {
        this.EnsureWindow();
        if (this.State.Exists(this.CurrentContext))
        {
            return;
        }

        // A new page in the window takes its frames with it, and becomes current. A frame that the page removed leaves
        // nothing to use until the user switches.
        if (this.State.GetCommitCount(this.CurrentWindow) != this.commitsAtFrameSwitch)
        {
            this.UseContext(this.CurrentWindow);
            return;
        }

        throw new BiDiCommandException(WebDriverError.NoSuchWindow, "no such window: the current frame has been removed");
    }

    /// <summary>
    /// Asks the browser about the current window.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>The details of the window, without its frames.</returns>
    public async Task<BrowsingContextInfo> GetWindowInfoAsync(CancellationToken cancellationToken)
    {
        this.EnsureWindow();
        GetTreeCommandParameters command = new() { RootBrowsingContextId = this.CurrentWindow, MaxDepth = 0 };
        GetTreeCommandResult tree = await this.Connection.BrowsingContext.GetTreeAsync(command, null, cancellationToken).ConfigureAwait(false);
        return tree.ContextTree[0];
    }

    /// <summary>
    /// Brings the current window to the front, as classic WebDriver does when it switches to a window. A page behind
    /// another one is hidden, so its animation frames stop and its timers slow down.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the window is in front.</returns>
    public async Task ActivateCurrentWindowAsync(CancellationToken cancellationToken)
    {
        await this.Connection.BrowsingContext.ActivateAsync(new ActivateCommandParameters(this.CurrentWindow), null, cancellationToken).ConfigureAwait(false);
        this.frontWindow = this.CurrentWindow;
        this.frontWindowPeers = string.Join(" ", this.State.GetWindowIds());
    }

    /// <summary>
    /// Brings the current window to the front, unless it is known to be there already. A window opened since the switch
    /// can cover it, and Chrome gives no input to a page behind another one, and a screenshot of it can wait forever.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the window is in front.</returns>
    public async Task BringToFrontAsync(CancellationToken cancellationToken)
    {
        string peers = string.Join(" ", this.State.GetWindowIds());
        if (this.frontWindow == this.CurrentWindow && (this.frontWindowPeers == peers || peers == this.CurrentWindow))
        {
            return;
        }

        await this.ActivateCurrentWindowAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        try
        {
            await this.Connection.DisposeAsync().ConfigureAwait(false);
        }
        catch (WebDriverBiDiException ex)
        {
            // The browser has already gone, or is going, so there is nothing left to close.
            _logger.Debug($"Closing the BiDi connection failed: {ex.Message}");
        }
    }

    /// <summary>
    /// Adds the modules for what only this browser can do. Users of the connection cannot add them, because a module has
    /// to be created before the connection opens.
    /// </summary>
    private void AddVendorModules()
    {
        if (this.IsFirefox)
        {
            this.Connection.RegisterModule(new DebuggingModule(this.Connection));
            this.Connection.RegisterModule(new FirefoxWebExtensionModule(this.Connection));
            this.Connection.RegisterModule(new ProfilerModule(this.Connection));
            return;
        }

        this.Connection.RegisterModule(new CdpModule(this.Connection));
        this.Connection.RegisterModule(new ChromiumBrowsingContextModule(this.Connection));
    }

    /// <summary>
    /// Passes on what the library has to say about the connection. A problem there can be the only sign of why a
    /// command never finishes, such as an event that could not be read.
    /// </summary>
    private void LogConnectionMessage(LogMessageEventArgs message)
    {
        _logger.Trace($"{message.ComponentName}: {message.Message}");
        if (message.Level < WebDriverBiDiLogLevel.Warn || this.IsEnding)
        {
            return;
        }

        // Some messages end with the data that caused them, which can include cookies and passwords.
        int data = message.Message.IndexOf(" (JSON: ", StringComparison.Ordinal);
        string summary = data < 0 ? message.Message : message.Message.Substring(0, data);
        _logger.Warn($"Problem with the WebDriver BiDi connection: {summary}");
    }

    private async Task SubscribeAsync(string eventName, CancellationToken cancellationToken)
    {
        try
        {
            await this.Connection.Session.SubscribeAsync(new SubscribeCommandParameters(eventName), null, cancellationToken).ConfigureAwait(false);
        }
        catch (WebDriverBiDiErrorResponseException ex)
        {
            // Browsers do not all have every event. Firefox 162 lacks browsingContext.navigationAborted, for example.
            _logger.Debug($"The browser does not support the {eventName} event: {ex.ProtocolErrorMessage}");
        }
    }

    private void ObserveEvents()
    {
        BrowserState target = this.State;
        BrowsingContextModule module = this.Connection.BrowsingContext;
        module.OnContextCreated.AddObserver(e => target.ContextCreated(e.BrowsingContextId, e.ParentId, e.Url));
        module.OnContextDestroyed.AddObserver(e => target.ContextDestroyed(e.BrowsingContextId));
        module.OnNavigationStarted.AddObserver(e => target.NavigationStarted(e.BrowsingContextId, e.NavigationId, e.Url));
        module.OnNavigationCommitted.AddObserver(e => target.NavigationCommitted(e.BrowsingContextId, e.NavigationId, e.Url));
        module.OnNavigationFailed.AddObserver(e => target.NavigationFinished(e.BrowsingContextId, e.NavigationId));
        module.OnNavigationAborted.AddObserver(e => target.NavigationFinished(e.BrowsingContextId, e.NavigationId));
        module.OnFragmentNavigated.AddObserver(e => target.NavigatedWithinDocument(e.BrowsingContextId, e.Url));
        module.OnHistoryUpdated.AddObserver(e => target.NavigatedWithinDocument(e.BrowsingContextId, e.Url));
        module.OnDomContentLoaded.AddObserver(e => target.DomContentLoaded(e.BrowsingContextId, e.NavigationId));
        module.OnLoad.AddObserver(e => target.NavigationFinished(e.BrowsingContextId, e.NavigationId));

        // A navigation that turns out to be a download never shows a page.
        module.OnDownloadWillBegin.AddObserver(e => target.NavigationFinished(e.BrowsingContextId, e.NavigationId));
        module.OnUserPromptOpened.AddObserver(this.Alerts.PromptOpened);
        module.OnUserPromptClosed.AddObserver(e => target.PromptClosed(e.BrowsingContextId, e.IsAccepted));

        // Only a document's own realm runs the user's scripts: not a sandbox, nor a worker.
        this.Connection.Script.OnRealmCreated.AddObserver(e =>
        {
            if (e.TryAs(out WindowRealmInfo? window) && window.Sandbox is null)
            {
                target.PageRealmCreated(window.BrowsingContextId, e.RealmId);
            }
        });
        this.Connection.Script.OnRealmDestroyed.AddObserver(e => target.RealmDestroyed(e.RealmId));
        this.Connection.Network.OnFetchError.AddObserver(e =>
        {
            if (e.NavigationId is not null && e.BrowsingContextId is not null)
            {
                target.NavigationFinished(e.BrowsingContextId, e.NavigationId);
            }
        });
    }
}
