// <copyright file="PageWaiter.cs" company="Selenium Committers">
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

using System.Diagnostics;
using System.Globalization;
using WebDriverBiDi.Script;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Waits for pages, for BiDi commands, and for anything else that only an event can tell.
/// </summary>
internal sealed class PageWaiter
{
    /// <summary>
    /// How long to wait for a navigation to be announced once the page has said that it began one.
    /// </summary>
    public static readonly TimeSpan AnnouncementTimeout = TimeSpan.FromSeconds(1);

    private readonly BiDiSession session;

    public PageWaiter(BiDiSession session)
    {
        this.session = session;
    }

    /// <summary>
    /// Marks a task that nothing will wait for, so that its failure is not reported as unobserved.
    /// </summary>
    /// <param name="task">The task.</param>
    public static void Abandon(Task task)
    {
        _ = task.ContinueWith(t => _ = t.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
    }

    /// <summary>
    /// Starts a timer that never ends before its time. Timers count whole milliseconds, so one can otherwise end up to a
    /// millisecond early.
    /// </summary>
    /// <param name="timeout">How long to wait, or <see langword="null"/> for no limit.</param>
    /// <param name="cancellationToken">A token that stops the timer.</param>
    /// <returns>A task that completes when the time is up.</returns>
    public static Task StartTimer(TimeSpan? timeout, CancellationToken cancellationToken)
    {
        return Task.Delay(timeout is { } limit ? limit + TimeSpan.FromMilliseconds(1) : System.Threading.Timeout.InfiniteTimeSpan, cancellationToken);
    }

    /// <summary>
    /// Waits for a condition that only a BiDi event can make true.
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <param name="timeout">How long to wait, or <see langword="null"/> for no limit.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns><see langword="false"/> if time ran out first.</returns>
    public async Task<bool> WaitForStateAsync(Func<bool> condition, TimeSpan? timeout, CancellationToken cancellationToken)
    {
        // The condition usually holds already, so check it before setting up a timer.
        if (condition())
        {
            return true;
        }

        using CancellationTokenSource timerSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task timer = StartTimer(timeout, timerSource.Token);
        try
        {
            while (true)
            {
                Task changed = this.session.State.Changed;
                if (condition())
                {
                    return true;
                }

                if (timer.IsCompleted)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    return false;
                }

                await Task.WhenAny(changed, timer).ConfigureAwait(false);
            }
        }
        finally
        {
            timerSource.Cancel();
        }
    }

    /// <summary>
    /// Waits for a BiDi command, or for a prompt in its window, which stops the command from finishing. If an alert
    /// handler is running for the prompt, or the client is accepting it, that is waited for, and if the prompt closes,
    /// so does the wait for the command go on.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="timeout">How long to wait, or <see langword="null"/> for no limit.</param>
    /// <param name="timeoutError">The classic error to report if time runs out.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <param name="window">The window that the command is for. The default is the current one.</param>
    /// <returns><see langword="true"/> if the command finished; <see langword="false"/> if a prompt opened and stayed
    /// open.</returns>
    /// <exception cref="BiDiCommandException">If time ran out first, or an alert handler did not finish in time.</exception>
    public async Task<bool> FinishesBeforePromptAsync(Task command, TimeSpan? timeout, string timeoutError, CancellationToken cancellationToken, string? window = null)
    {
        using CancellationTokenSource timerSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task timer = StartTimer(timeout, timerSource.Token);
        try
        {
            while (true)
            {
                Task changed = this.session.State.Changed;
                if (command.IsCompleted)
                {
                    await command.ConfigureAwait(false);
                    return true;
                }

                string promptWindow = window ?? this.session.CurrentWindow;
                if (this.session.State.GetPrompt(promptWindow) is { } prompt)
                {
                    bool hasWaited;
                    try
                    {
                        hasWaited = await this.session.Alerts.WaitForHandlingAsync(prompt, cancellationToken).ConfigureAwait(false);
                    }
                    catch (Exception)
                    {
                        Abandon(command);
                        throw;
                    }

                    if (hasWaited && this.session.State.GetPrompt(promptWindow) != prompt)
                    {
                        // Whatever handled the prompt closed it, so the command can finish as if it had never opened.
                        continue;
                    }

                    Abandon(command);
                    return false;
                }

                if (timer.IsCompleted)
                {
                    Abandon(command);
                    cancellationToken.ThrowIfCancellationRequested();
                    string limit = timeout!.Value.TotalMilliseconds.ToString(CultureInfo.InvariantCulture);
                    throw new BiDiCommandException(timeoutError, $"{timeoutError}: the command did not finish within {limit} ms");
                }

                await Task.WhenAny(command, changed, timer).ConfigureAwait(false);
            }
        }
        finally
        {
            timerSource.Cancel();
        }
    }

    /// <summary>
    /// Waits for a BiDi command that only asks for something, and so can be sent again if a prompt gets in its way.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="command">The command.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>The result.</returns>
    /// <exception cref="PromptInterruptionException">If a prompt opened first.</exception>
    public async Task<TResult> GetAnswerAsync<TResult>(Task<TResult> command, CancellationToken cancellationToken)
    {
        if (!await this.FinishesBeforePromptAsync(command, this.session.CommandTimeout, WebDriverError.Timeout, cancellationToken).ConfigureAwait(false))
        {
            throw new PromptInterruptionException();
        }

        return await command.ConfigureAwait(false);
    }

    /// <summary>
    /// Waits for the current page to finish loading, if it is, as far as the page load strategy asks.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the page is ready, or a prompt is open.</returns>
    public async Task WaitForPageAsync(CancellationToken cancellationToken)
    {
        if (!this.session.WaitsForPages)
        {
            return;
        }

        string context = this.session.CurrentContext;
        Stopwatch elapsed = Stopwatch.StartNew();
        while (true)
        {
            TimeSpan? remaining = this.session.Timeouts.PageLoad is { } limit ? (limit > elapsed.Elapsed ? limit - elapsed.Elapsed : TimeSpan.Zero) : null;
            bool isReady = await this.WaitForStateAsync(
                () => !this.session.State.IsNavigating(context) || this.session.State.GetPrompt(this.session.CurrentWindow) is not null || this.session.State.HasDocumentToCheck(context),
                remaining,
                cancellationToken).ConfigureAwait(false);
            if (!isReady)
            {
                this.StopLoading();
                throw new BiDiCommandException(WebDriverError.Timeout, "timeout: the page did not finish loading in time");
            }

            if (this.session.State.TakeDocumentToCheck(context) is not { } navigation)
            {
                return;
            }

            await this.FinishIfRestoredAsync(navigation, cancellationToken).ConfigureAwait(false);
        }
    }

    // ****************************************************************************************************************
    // WORKAROUND: neither browser sends "load" for a page restored from the back-forward cache, and the WebDriver BiDi
    // specification does not yet say what it should send (w3c/webdriver-bidi#1019). Chrome sends navigationCommitted;
    // Firefox sends only navigationStarted. A preload script cannot say so either: both browsers stop delivering the
    // messages of a document that has been in the cache. So once the document that the navigation replaces has gone,
    // ask the page whether it is the one the navigation went to, and ready. Remove this once browsers announce restores.
    // ****************************************************************************************************************
    private async Task FinishIfRestoredAsync(PendingNavigation navigation, CancellationToken cancellationToken)
    {
        EvaluateCommandParameters query = new("location.href + ' ' + document.readyState", new ContextTarget(navigation.ContextId) { Sandbox = PageScripts.Sandbox }, false);
        string? answer;
        try
        {
            EvaluateResult result = await this.GetAnswerAsync(this.session.Connection.Script.EvaluateAsync(query, null, cancellationToken), cancellationToken).ConfigureAwait(false);
            answer = ((result as EvaluateResultSuccess)?.Result as StringRemoteValue)?.Value;
        }
        catch (Exception ex) when (ex is WebDriverBiDi.WebDriverBiDiException || ex is PromptInterruptionException)
        {
            // The document is still changing, or a prompt is in the way; the events that follow settle the navigation.
            return;
        }

        bool isReady = answer == navigation.Url + " complete" || (this.session.State.FinishesWhenInteractive && answer == navigation.Url + " interactive");
        if (isReady)
        {
            this.session.State.NavigationFinished(navigation.ContextId, navigation.NavigationId);
        }
    }

    /// <summary>
    /// Stops a page that has taken too long. BiDi has no command for this, and the page may be unable to answer.
    /// </summary>
    public void StopLoading()
    {
        if (!this.session.IsFirefox)
        {
            // Chromedriver stops the page, but geckodriver lets it carry on.
            CallFunctionCommandParameters command = new(PageScripts.StopLoading, false, new ContextTarget(this.session.CurrentWindow) { Sandbox = PageScripts.Sandbox });
            Abandon(this.session.Connection.Script.CallFunctionAsync(command));
        }

        foreach (string id in this.session.State.GetAllIds())
        {
            this.session.State.NavigationFinished(id, null);
        }
    }
}
