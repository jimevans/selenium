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
    /// Waits for a BiDi command, or for a prompt in its window, which stops the command from finishing.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="timeout">How long to wait, or <see langword="null"/> for no limit.</param>
    /// <param name="timeoutError">The classic error to report if time runs out.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <param name="window">The window that the command is for. The default is the current one.</param>
    /// <returns><see langword="true"/> if the command finished; <see langword="false"/> if a prompt opened.</returns>
    /// <exception cref="BiDiCommandException">If time ran out first.</exception>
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

                if (this.session.State.GetPrompt(window ?? this.session.CurrentWindow) is not null)
                {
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
        bool isReady = await this.WaitForStateAsync(
            () => !this.session.State.IsNavigating(context) || this.session.State.GetPrompt(this.session.CurrentWindow) is not null,
            this.session.Timeouts.PageLoad,
            cancellationToken).ConfigureAwait(false);
        if (!isReady)
        {
            this.StopLoading();
            throw new BiDiCommandException(WebDriverError.Timeout, "timeout: the page did not finish loading in time");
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
            CallFunctionCommandParameters command = new(PageScripts.StopLoading, new ContextTarget(this.session.CurrentWindow) { Sandbox = PageScripts.Sandbox }, false);
            Abandon(this.session.Connection.Script.CallFunctionAsync(command));
        }

        foreach (string id in this.session.State.GetAllIds())
        {
            this.session.State.NavigationFinished(id, null);
        }
    }
}
