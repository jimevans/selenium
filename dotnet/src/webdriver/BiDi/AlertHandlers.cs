// <copyright file="AlertHandlers.cs" company="Selenium Committers">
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

using System.Collections.Concurrent;
using System.Globalization;
using OpenQA.Selenium.Internal.Logging;
using WebDriverBiDi;
using WebDriverBiDi.BrowsingContext;
using WebDriverBiDi.Session;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The user's alert handlers. Chooses one for each prompt as it opens and runs it, accepts the <c>beforeunload</c>
/// prompts that no handler is for, and lets commands wait for either.
/// </summary>
/// <remarks>
/// The browser is told to leave every prompt open, <c>beforeunload</c> included, so that the client decides. A handler
/// is chosen when the prompt opens, and the prompt is recorded with it, so a command never sees a prompt whose handler
/// is not known yet. Handlers run in the order prompts open, away from the thread that delivers events.
/// </remarks>
internal sealed class AlertHandlers
{
    private static readonly ILogger _logger = Log.GetLogger<AlertHandlers>();

    private readonly BiDiSession session;
    private readonly PageWaiter waiter;
    private readonly EventQueue events;
    private readonly object registrationLock = new();
    private readonly List<Registration> registrations = [];
    private readonly ConcurrentDictionary<string, long> activityBeforeClosing = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="AlertHandlers"/> class.
    /// </summary>
    /// <param name="session">The session.</param>
    public AlertHandlers(BiDiSession session)
    {
        this.session = session;
        this.waiter = new PageWaiter(session);

        // Each handler's own exceptions are kept in Errors, so anything that reaches the queue is a fault of this class.
        this.events = new EventQueue(error => _logger.Warn($"Running an alert handler failed: {error}"));
        this.events.Start();
    }

    /// <summary>
    /// Gets the exceptions that handlers have thrown, for the next command to throw.
    /// </summary>
    public HandlerErrors Errors { get; } = new("An alert handler");

    /// <summary>
    /// Adds a handler, which is chosen ahead of those added before it.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="windowHandle">The only window it is for, or <see langword="null"/>.</param>
    /// <param name="userContext">The only user context it is for, or <see langword="null"/>.</param>
    /// <returns>The handler's identity.</returns>
    public AlertHandler Add(Func<HandledAlert, Task> handler, string? windowHandle, string? userContext)
    {
        AlertHandler handle = new();
        lock (this.registrationLock)
        {
            this.registrations.Add(new Registration(handle, handler, windowHandle, userContext));
        }

        return handle;
    }

    /// <summary>
    /// Removes a handler.
    /// </summary>
    /// <param name="handle">The handler's identity.</param>
    /// <returns><see langword="true"/> if it was there to remove.</returns>
    public bool Remove(AlertHandler handle)
    {
        lock (this.registrationLock)
        {
            return this.registrations.RemoveAll(registration => registration.Handle == handle) > 0;
        }
    }

    /// <summary>
    /// Records a prompt that has opened, and starts whatever is to handle it. Runs on the thread that delivers events,
    /// in order, and sends nothing itself.
    /// </summary>
    /// <param name="opened">The event.</param>
    public void PromptOpened(UserPromptOpenedEventArgs opened)
    {
        string windowId = this.session.State.GetWindowId(opened.BrowsingContextId);
        Registration? registration = this.Find(windowId, opened.UserContextId);
        bool isBeforeUnload = opened.PromptType == UserPromptType.BeforeUnload;
        if (opened.Handler != UserPromptHandlerType.Ignore)
        {
            // The browser is closing it itself, which it should not have been told to do.
            if (isBeforeUnload)
            {
                if (registration is not null)
                {
                    _logger.Warn($"The browser closed a beforeunload prompt itself ({opened.Handler}), so no alert handler was called for it.");
                }

                return;
            }

            this.session.State.PromptOpened(new BrowserState.Prompt(windowId, opened.PromptType, opened.Message, opened.DefaultValue));
            return;
        }

        if (registration is null && !isBeforeUnload)
        {
            // Left for the next command, which applies the unhandled prompt behavior, or for the Alert API.
            this.session.State.PromptOpened(new BrowserState.Prompt(windowId, opened.PromptType, opened.Message, opened.DefaultValue));
            return;
        }

        TaskCompletionSource<bool> handled = new(TaskCreationOptions.RunContinuationsAsynchronously);
        BrowserState.Prompt prompt = new(windowId, opened.PromptType, opened.Message, opened.DefaultValue)
        {
            IsCoveredByHandler = registration is not null,
            Handling = handled.Task,
        };

        // Recorded before anything can act on it, so that a handler finds it open.
        this.session.State.PromptOpened(prompt);
        if (registration is not null)
        {
            HandledAlert alert = new(this, prompt);
            this.events.Add("alert handler", () => this.RunHandlerAsync(registration.Handler, alert, handled));
        }
        else
        {
            // Classic WebDriver has no beforeunload prompts, and BiDi accepts them by default.
            _ = Task.Run(() => this.AcceptBeforeUnloadAsync(prompt, handled));
        }
    }

    /// <summary>
    /// Waits while whatever was chosen to handle a prompt as it opened is running.
    /// </summary>
    /// <param name="prompt">The prompt.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns><see langword="true"/> if it waited; <see langword="false"/> if there was nothing to wait for.</returns>
    /// <exception cref="BiDiCommandException">If the handler did not finish within the command timeout.</exception>
    public async Task<bool> WaitForHandlingAsync(BrowserState.Prompt prompt, CancellationToken cancellationToken)
    {
        // A command that a handler sends must not wait for a handler, which could be the one that sent it.
        if (prompt.Handling is not { IsCompleted: false } handling || prompt.IsHandlingAbandoned || HandlerScope.IsActive)
        {
            return false;
        }

        using CancellationTokenSource timerSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task timer = PageWaiter.StartTimer(this.session.CommandTimeout, timerSource.Token);
        try
        {
            await Task.WhenAny(handling, timer).ConfigureAwait(false);
        }
        finally
        {
            timerSource.Cancel();
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (!handling.IsCompleted)
        {
            prompt.AbandonHandling();
            string limit = this.session.CommandTimeout.TotalMilliseconds.ToString(CultureInfo.InvariantCulture);
            throw new BiDiCommandException(
                WebDriverError.Timeout,
                $"timeout: the alert handler did not finish within {limit} ms. A handler cannot finish while it waits for something that waits for it, such as the test acting on the alert: it should act only through the alert it is given. The alert is now treated as left open.");
        }

        return true;
    }

    /// <summary>
    /// Takes the record that a prompt in a window was closed here, after which the page may have begun a navigation that
    /// nothing has waited for.
    /// </summary>
    /// <param name="windowId">The window.</param>
    /// <returns>The window's activity count before the last such prompt closed, or <see langword="null"/> if none has
    /// closed since the last call.</returns>
    public long? TakeActivityBeforeClosing(string windowId)
    {
        return this.activityBeforeClosing.TryRemove(windowId, out long activity) ? activity : null;
    }

    /// <summary>
    /// Stores text to type into a prompt, which is sent when it is accepted.
    /// </summary>
    /// <param name="prompt">The prompt.</param>
    /// <param name="text">The text.</param>
    /// <exception cref="NoAlertPresentException">If the prompt has closed.</exception>
    /// <exception cref="ElementNotInteractableException">If it is not a prompt that takes text.</exception>
    public void TypeInto(BrowserState.Prompt prompt, string text)
    {
        this.EnsureOpen(prompt);
        if (prompt.Type != UserPromptType.Prompt)
        {
            throw new ElementNotInteractableException("Text can only be typed into a prompt.");
        }

        prompt.TypedText = text;
    }

    /// <summary>
    /// Accepts or dismisses a prompt, whichever window the driver is using, without waiting for other commands.
    /// </summary>
    /// <param name="prompt">The prompt.</param>
    /// <param name="accept"><see langword="true"/> to accept it.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes once the prompt is known to have closed.</returns>
    /// <exception cref="NoAlertPresentException">If the prompt has closed.</exception>
    public async Task CloseAsync(BrowserState.Prompt prompt, bool accept, CancellationToken cancellationToken)
    {
        this.EnsureOpen(prompt);
        HandleUserPromptCommandParameters command = new(prompt.WindowId) { Accept = accept };
        if (accept && prompt.Type == UserPromptType.Prompt)
        {
            // Without this, browsers submit an empty string instead of the default value.
            command.UserText = prompt.TypedText ?? prompt.DefaultValue ?? string.Empty;
        }

        // Recorded before the prompt can close, so that no command finds it closed without knowing this.
        this.activityBeforeClosing[prompt.WindowId] = this.session.State.GetActivityCount(prompt.WindowId);
        try
        {
            await this.session.Connection.BrowsingContext.HandleUserPromptAsync(command, null, cancellationToken).ConfigureAwait(false);
        }
        catch (WebDriverBiDiErrorResponseException ex) when (ex.ErrorCode == ErrorCode.NoSuchAlert)
        {
            this.session.State.PromptGone(prompt.WindowId, prompt);
            throw new NoAlertPresentException("The alert has already closed.", ex);
        }
        catch (WebDriverBiDiException ex)
        {
            throw new WebDriverException($"The alert could not be closed: {ex.Message}", ex);
        }

        // A command waiting for the handler looks at the prompts once the handler has finished, so this one must be gone
        // from them by then. The event that says so can come after the answer.
        await this.waiter.WaitForStateAsync(() => this.session.State.GetPrompt(prompt.WindowId) != prompt, this.session.CommandTimeout, cancellationToken).ConfigureAwait(false);
    }

    private async Task RunHandlerAsync(Func<HandledAlert, Task> handler, HandledAlert alert, TaskCompletionSource<bool> handled)
    {
        try
        {
            await HandlerScope.RunAsync(handler, alert).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // Kept before the waiting command is let go, so that it is the one to throw it.
            this.Errors.Add(ex);
        }
        finally
        {
            handled.TrySetResult(true);
        }
    }

    private async Task AcceptBeforeUnloadAsync(BrowserState.Prompt prompt, TaskCompletionSource<bool> handled)
    {
        try
        {
            await this.CloseAsync(prompt, true, CancellationToken.None).ConfigureAwait(false);
        }
        catch (WebDriverException ex)
        {
            // It may have closed already, or a command will find it open and accept it then.
            _logger.Debug($"A beforeunload prompt was not accepted as it opened: {ex.Message}");
        }
        finally
        {
            handled.TrySetResult(true);
        }
    }

    private void EnsureOpen(BrowserState.Prompt prompt)
    {
        if (this.session.State.GetPrompt(prompt.WindowId) != prompt)
        {
            throw new NoAlertPresentException("The alert has already closed.");
        }
    }

    private Registration? Find(string windowId, string? userContext)
    {
        lock (this.registrationLock)
        {
            for (int i = this.registrations.Count - 1; i >= 0; i--)
            {
                Registration registration = this.registrations[i];
                if ((registration.WindowHandle is null || registration.WindowHandle == windowId) && (registration.UserContext is null || registration.UserContext == userContext))
                {
                    return registration;
                }
            }
        }

        return null;
    }

    private sealed class Registration(AlertHandler handle, Func<HandledAlert, Task> handler, string? windowHandle, string? userContext)
    {
        public AlertHandler Handle { get; } = handle;

        public Func<HandledAlert, Task> Handler { get; } = handler;

        public string? WindowHandle { get; } = windowHandle;

        public string? UserContext { get; } = userContext;
    }
}
