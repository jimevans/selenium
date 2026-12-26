// <copyright file="PromptCommands.cs" company="Selenium Committers">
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
using WebDriverBiDi;
using WebDriverBiDi.BrowsingContext;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The commands for alerts, confirms and prompts, and what to do with one that a command did not expect.
/// </summary>
internal sealed class PromptCommands : ICommandGroup
{
    private static readonly ILogger _logger = Log.GetLogger<PromptCommands>();

    private readonly BiDiSession session;
    private readonly PageWaiter waiter;
    private readonly NavigationSettler settler;

    public PromptCommands(BiDiSession session, PageWaiter waiter, NavigationSettler settler)
    {
        this.session = session;
        this.waiter = waiter;
        this.settler = settler;
    }

    /// <inheritdoc/>
    public void AddHandlers(Dictionary<string, CommandHandler> handlers)
    {
        handlers[DriverCommand.GetAlertText] = this.GetAlertTextAsync;
        handlers[DriverCommand.SetAlertValue] = this.SetAlertTextAsync;
        handlers[DriverCommand.AcceptAlert] = this.AcceptAlertAsync;
        handlers[DriverCommand.DismissAlert] = this.DismissAlertAsync;
    }

    /// <summary>
    /// Waits for the navigation that the page may have begun once an alert handler closed a prompt in the current window.
    /// The handler does not wait for it itself, because a command may be waiting for the handler.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns><see langword="true"/> if there was a closed prompt to look into, in which case another prompt may be
    /// open now.</returns>
    public async Task<bool> SettleAfterHandlerAsync(CancellationToken cancellationToken)
    {
        string window = this.session.CurrentWindow;
        if (this.session.Alerts.TakeActivityBeforeClosing(window) is not { } activityBefore || !this.session.State.Exists(this.session.CurrentContext))
        {
            return false;
        }

        // A navigation that has been announced needs no question. Every command waits for those.
        if (this.session.State.GetActivityCount(window) == activityBefore)
        {
            await this.settler.SettleAsync(this.session.State.GetActivityCount(this.session.CurrentContext), null, cancellationToken).ConfigureAwait(false);
        }

        return true;
    }

    /// <summary>
    /// Applies the unhandled prompt behavior, if a prompt is open that the command did not expect. A prompt that an
    /// alert handler is running for is waited for first; one that a handler left open is treated as under "ignore".
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when no prompt is open.</returns>
    /// <exception cref="BiDiCommandException">If the user asked to be told about the prompt, or to leave it open, or if
    /// an alert handler did not finish in time.</exception>
    public async Task HandleUnexpectedPromptAsync(CancellationToken cancellationToken)
    {
        // Closing one prompt can open the next.
        while (this.session.State.GetPrompt(this.session.CurrentWindow) is { } prompt)
        {
            if (await this.session.Alerts.WaitForHandlingAsync(prompt, cancellationToken).ConfigureAwait(false))
            {
                continue;
            }

            string behavior = prompt.IsCoveredByHandler ? BiDiSessionRequest.IgnorePrompts : this.GetPromptBehavior(prompt.Type);
            if (behavior != BiDiSessionRequest.IgnorePrompts
                && !await this.ClosePromptAsync(prompt, behavior.StartsWith("accept", StringComparison.Ordinal), cancellationToken).ConfigureAwait(false))
            {
                // It closed by itself, so there is nothing to report.
                continue;
            }

            if (behavior is not ("accept" or "dismiss"))
            {
                throw ReportOpenPrompt(prompt);
            }
        }
    }

    /// <summary>
    /// Fails a command that one of the user's handlers sends, if a prompt that an alert handler was chosen for blocks
    /// the current window. Such a command must not wait for that handler, which may be the one that sent it.
    /// </summary>
    /// <param name="commandName">The name of the command.</param>
    /// <exception cref="BiDiCommandException">If such a prompt is open.</exception>
    public void ThrowIfHandledPromptBlocks(string commandName)
    {
        if (!BiDiCommandRunner.IgnoresPrompts(commandName) && this.session.State.GetPrompt(this.session.CurrentWindow) is { IsCoveredByHandler: true } prompt)
        {
            throw ReportOpenPrompt(prompt);
        }
    }

    private static BiDiCommandException ReportOpenPrompt(BrowserState.Prompt prompt)
    {
        return new BiDiCommandException(WebDriverError.UnexpectedAlertOpen, $"unexpected alert open: {{Alert text : {prompt.Message}}}", prompt.Message);
    }

    private async Task<object?> GetAlertTextAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return (await this.GetOpenPromptAsync(cancellationToken).ConfigureAwait(false)).Message;
    }

    private async Task<object?> SetAlertTextAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        BrowserState.Prompt prompt = await this.GetOpenPromptAsync(cancellationToken).ConfigureAwait(false);
        if (prompt.Type != UserPromptType.Prompt)
        {
            throw new BiDiCommandException(WebDriverError.ElementNotInteractable, "element not interactable: text can only be typed into a prompt");
        }

        prompt.TypedText = parameters.TryGetValue("text", out object? text) ? text?.ToString() : parameters["value"]?.ToString();
        return null;
    }

    private async Task<object?> AcceptAlertAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        if (!await this.ClosePromptAsync(await this.GetOpenPromptAsync(cancellationToken).ConfigureAwait(false), true, cancellationToken).ConfigureAwait(false))
        {
            throw new BiDiCommandException(WebDriverError.NoSuchAlert, "no such alert: the prompt had already closed");
        }

        return null;
    }

    private async Task<object?> DismissAlertAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        if (!await this.ClosePromptAsync(await this.GetOpenPromptAsync(cancellationToken).ConfigureAwait(false), false, cancellationToken).ConfigureAwait(false))
        {
            throw new BiDiCommandException(WebDriverError.NoSuchAlert, "no such alert: the prompt had already closed");
        }

        return null;
    }

    /// <summary>
    /// Closes a prompt, and lets whatever opened it finish.
    /// </summary>
    /// <returns><see langword="false"/> if the prompt had already closed.</returns>
    private async Task<bool> ClosePromptAsync(BrowserState.Prompt prompt, bool accept, CancellationToken cancellationToken)
    {
        HandleUserPromptCommandParameters command = new(this.session.CurrentWindow) { Accept = accept };
        if (accept && prompt.Type == UserPromptType.Prompt)
        {
            // Without this, browsers submit an empty string instead of the default value.
            command.UserText = prompt.TypedText ?? prompt.DefaultValue ?? string.Empty;
        }

        long activityBefore = this.session.State.GetActivityCount(this.session.CurrentContext);
        try
        {
            await this.session.Connection.BrowsingContext.HandleUserPromptAsync(command, null, cancellationToken).ConfigureAwait(false);
        }
        catch (WebDriverBiDiErrorResponseException ex) when (ex.ErrorCode == ErrorCode.NoSuchAlert)
        {
            // A navigation can close a prompt just before the command arrives, and the event that says so can come later.
            _logger.Debug($"The prompt had already closed: {ex.ProtocolErrorMessage}");
            this.session.State.PromptGone(this.session.CurrentWindow, prompt);
            if (this.session.BlockedInput is { } blocked)
            {
                this.session.BlockedInput = null;
                PageWaiter.Abandon(blocked);
            }

            return false;
        }

        await this.waiter.WaitForStateAsync(() => this.session.State.GetPrompt(this.session.CurrentWindow) != prompt, this.session.CommandTimeout, cancellationToken).ConfigureAwait(false);

        if (this.session.BlockedInput is { } input)
        {
            // Let the input that opened the prompt finish, and then anything it led to.
            this.session.BlockedInput = null;
            try
            {
                if (!await this.waiter.FinishesBeforePromptAsync(input, this.session.Timeouts.PageLoad, WebDriverError.Timeout, cancellationToken).ConfigureAwait(false))
                {
                    this.session.BlockedInput = input;
                    return true;
                }
            }
            catch (WebDriverBiDiErrorResponseException ex)
            {
                _logger.Debug($"Input interrupted by a prompt ended with an error: {ex.ProtocolErrorMessage}");
            }
        }

        // A script or a timer that opened the prompt goes on too, and can also begin a navigation. Firefox may never
        // answer a command that navigates while another navigation is under way.
        if (this.session.State.Exists(this.session.CurrentContext))
        {
            await this.settler.SettleAsync(activityBefore, null, cancellationToken).ConfigureAwait(false);
        }

        return true;
    }

    /// <summary>
    /// Gets the prompt open in the current window, once any alert handler running for it has finished.
    /// </summary>
    private async Task<BrowserState.Prompt> GetOpenPromptAsync(CancellationToken cancellationToken)
    {
        this.session.EnsureWindow();
        while (true)
        {
            BrowserState.Prompt prompt = this.session.State.GetPrompt(this.session.CurrentWindow) ?? throw new BiDiCommandException(WebDriverError.NoSuchAlert, "no such alert: no prompt is open");
            if (!await this.session.Alerts.WaitForHandlingAsync(prompt, cancellationToken).ConfigureAwait(false))
            {
                return prompt;
            }
        }
    }

    private string GetPromptBehavior(UserPromptType type)
    {
        if (type == UserPromptType.BeforeUnload)
        {
            // Classic WebDriver has no such prompts, so its behaviors do not apply. BiDi accepts them unless told otherwise.
            return this.session.PromptBehavior is IDictionary map && map["beforeUnload"] is { } beforeUnload ? beforeUnload.ToString()! : "accept";
        }

        if (this.session.PromptBehavior is IDictionary behaviors)
        {
            object? behavior = behaviors[type.ToString().ToLowerInvariant()] ?? behaviors["default"];
            return behavior?.ToString() ?? BiDiSessionRequest.DefaultPromptBehavior;
        }

        return (string)this.session.PromptBehavior;
    }
}
