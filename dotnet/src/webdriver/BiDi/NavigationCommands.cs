// <copyright file="NavigationCommands.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The commands that load pages and describe the one that is loaded.
/// </summary>
internal sealed class NavigationCommands : ICommandGroup
{
    private static readonly TimeSpan pollingInterval = TimeSpan.FromMilliseconds(10);

    private static readonly ILogger _logger = Log.GetLogger<NavigationCommands>();

    private readonly BiDiSession session;
    private readonly PageWaiter waiter;
    private readonly ScriptRunner scripts;
    private EmptyErrorPage? emptyErrorPage;

    public NavigationCommands(BiDiSession session, PageWaiter waiter, ScriptRunner scripts)
    {
        this.session = session;
        this.waiter = waiter;
        this.scripts = scripts;
    }

    /// <inheritdoc/>
    public void AddHandlers(Dictionary<string, CommandHandler> handlers)
    {
        handlers[DriverCommand.Get] = this.NavigateAsync;
        handlers[DriverCommand.GoBack] = this.GoBackAsync;
        handlers[DriverCommand.GoForward] = this.GoForwardAsync;
        handlers[DriverCommand.Refresh] = this.RefreshAsync;
        handlers[DriverCommand.GetCurrentUrl] = this.GetUrlAsync;
        handlers[DriverCommand.GetTitle] = this.GetTitleAsync;
        handlers[DriverCommand.GetPageSource] = this.GetPageSourceAsync;
    }

    private async Task<object?> NavigateAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        this.session.EnsureWindow();
        this.session.UseContext(this.session.CurrentWindow);
        long activityBefore = this.session.State.GetActivityCount(this.session.CurrentWindow);
        NavigateCommandParameters command = new(this.session.CurrentWindow, (string)parameters["url"]!) { Wait = this.GetReadinessState() };
        Task navigation = this.session.Connection.BrowsingContext.NavigateAsync(command, System.Threading.Timeout.InfiniteTimeSpan, cancellationToken);
        try
        {
            await this.FinishNavigationAsync(navigation, activityBefore, cancellationToken).ConfigureAwait(false);
        }
        catch (WebDriverBiDiErrorResponseException ex) when (ex.ProtocolErrorMessage.Contains("ERR_HTTP_RESPONSE_CODE_FAILURE"))
        {
            this.emptyErrorPage = new EmptyErrorPage(this.session.CurrentWindow, this.session.State.GetActivityCount(this.session.CurrentWindow), command.Url);
        }

        return null;
    }

    private async Task<object?> GoBackAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        await this.TraverseHistoryAsync(-1, cancellationToken).ConfigureAwait(false);
        return null;
    }

    private async Task<object?> GoForwardAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        await this.TraverseHistoryAsync(1, cancellationToken).ConfigureAwait(false);
        return null;
    }

    private async Task<object?> RefreshAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        this.session.EnsureWindow();
        this.session.UseContext(this.session.CurrentWindow);
        long activityBefore = this.session.State.GetActivityCount(this.session.CurrentWindow);
        ReloadCommandParameters command = new(this.session.CurrentWindow) { Wait = this.GetReadinessState() };
        Task navigation = this.session.Connection.BrowsingContext.ReloadAsync(command, System.Threading.Timeout.InfiniteTimeSpan, cancellationToken);
        await this.FinishNavigationAsync(navigation, activityBefore, cancellationToken).ConfigureAwait(false);
        return null;
    }

    private async Task<object?> GetUrlAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        if (this.emptyErrorPage is { } error && error.WindowId == this.session.CurrentWindow && error.ActivityCount == this.session.State.GetActivityCount(error.WindowId))
        {
            return error.Url;
        }

        return (await this.session.GetWindowInfoAsync(cancellationToken).ConfigureAwait(false)).Url;
    }

    private Task<object?> GetTitleAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        this.session.EnsureWindow();
        return this.scripts.CallInPageAsync(PageScripts.GetTitle, [], cancellationToken, this.session.CurrentWindow);
    }

    private Task<object?> GetPageSourceAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.scripts.CallAsync(PageFunctions.GetPageSource, [], cancellationToken);
    }

    private async Task TraverseHistoryAsync(int delta, CancellationToken cancellationToken)
    {
        this.session.EnsureWindow();
        string window = this.session.CurrentWindow;
        long activityBefore = this.session.State.TotalActivityCount;
        string mark = Guid.NewGuid().ToString();
        await this.scripts.ActAsync(PageFunctions.MarkDocument, [mark], cancellationToken, window).ConfigureAwait(false);

        try
        {
            Task<TraverseHistoryCommandResult> traversal = this.session.Connection.BrowsingContext.TraverseHistoryAsync(new TraverseHistoryCommandParameters(window, delta), System.Threading.Timeout.InfiniteTimeSpan, cancellationToken);
            if (!await this.waiter.FinishesBeforePromptAsync(traversal, this.session.Timeouts.PageLoad, WebDriverError.Timeout, cancellationToken).ConfigureAwait(false))
            {
                return;
            }
        }
        catch (WebDriverBiDiErrorResponseException ex) when (ex.ProtocolErrorType == "no such history entry")
        {
            // Classic does nothing at either end of the history.
            return;
        }

        // Events are not enough here. Chrome does not announce every step, and a page restored from the browser's cache
        // is announced but never loads. So look for a different document, or a change within the same one.
        using CancellationTokenSource timerSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task timer = PageWaiter.StartTimer(this.session.Timeouts.PageLoad, timerSource.Token);
        try
        {
            while (this.session.WaitsForPages && this.session.State.GetPrompt(window) is null && !timer.IsCompleted)
            {
                Task changed = this.session.State.Changed;
                object? loaded = null;
                try
                {
                    loaded = await this.scripts.ActAsync(PageFunctions.GetMarkedState, [mark], cancellationToken, window).ConfigureAwait(false);
                    if (loaded is null && this.session.State.TotalActivityCount != activityBefore && !this.session.State.IsNavigating(window))
                    {
                        break;
                    }
                }
                catch (WebDriverBiDiErrorResponseException)
                {
                    // The old document has gone and the new one is not ready yet.
                }

                if (loaded is "complete" || (loaded is "interactive" && this.session.State.FinishesWhenInteractive))
                {
                    this.session.State.NavigationFinished(window, null);
                    break;
                }

                await Task.WhenAny(changed, Task.Delay(pollingInterval, cancellationToken)).ConfigureAwait(false);
            }
        }
        finally
        {
            timerSource.Cancel();
        }

        cancellationToken.ThrowIfCancellationRequested();
        await this.waiter.WaitForPageAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task FinishNavigationAsync(Task navigation, long activityBefore, CancellationToken cancellationToken)
    {
        try
        {
            if (!this.session.WaitsForPages)
            {
                // Even when told not to wait, browsers only answer once the server has.
                string window = this.session.CurrentWindow;
                Task<bool> started = this.waiter.WaitForStateAsync(() => this.session.State.GetActivityCount(window) != activityBefore, this.session.Timeouts.PageLoad, cancellationToken);
                if (await Task.WhenAny(navigation, started).ConfigureAwait(false) == started)
                {
                    PageWaiter.Abandon(navigation);
                    return;
                }
            }

            if (!await this.waiter.FinishesBeforePromptAsync(navigation, this.session.Timeouts.PageLoad, WebDriverError.Timeout, cancellationToken).ConfigureAwait(false))
            {
                return;
            }
        }
        catch (BiDiCommandException ex) when (ex.Error == WebDriverError.Timeout)
        {
            this.waiter.StopLoading();
            throw;
        }
        catch (WebDriverBiDiErrorResponseException ex) when (IsCertificateError(ex.ProtocolErrorMessage))
        {
            // Classic WebDriver calls this "insecure certificate", when the session does not accept such certificates.
            // BiDi calls it "unknown error", with the browser's own reason.
            throw new BiDiCommandException(WebDriverError.InsecureCertificate, $"insecure certificate: {ex.ProtocolErrorMessage}");
        }
        catch (WebDriverBiDiErrorResponseException ex) when (
            ex.ProtocolErrorMessage.Contains("ERR_ABORTED") || ex.ProtocolErrorMessage.Contains("NS_BINDING_ABORTED") || ex.ProtocolErrorMessage.Contains("Beforeunload prompt was rejected") || this.session.State.GetActivityCount(this.session.CurrentWindow) - activityBefore > 1)
        {
            // No page will be shown, as for a download, or because an alert handler dismissed a beforeunload prompt and
            // stayed on the page (Chrome reports that as ERR_ABORTED). Or the page itself went elsewhere, which shows as
            // a second navigation. That one may already be over. Classic accepts all of these.
            _logger.Debug($"The navigation was replaced or ended early: {ex.ProtocolErrorMessage}");
        }

        // The page may have sent the browser somewhere else as soon as it loaded.
        await this.waiter.WaitForPageAsync(cancellationToken).ConfigureAwait(false);
    }

    private static bool IsCertificateError(string message)
    {
        // Chrome names its certificate errors net::ERR_CERT_..., and Firefox names them after its security libraries.
        return message.Contains("ERR_CERT_") || message.Contains("MOZILLA_PKIX_ERROR_") || message.Contains("SEC_ERROR_") || message.Contains("SSL_ERROR_");
    }

    private ReadinessState GetReadinessState()
    {
        if (!this.session.WaitsForPages)
        {
            return ReadinessState.None;
        }

        return this.session.State.FinishesWhenInteractive ? ReadinessState.Interactive : ReadinessState.Complete;
    }
}
