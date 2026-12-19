// <copyright file="NavigationSettler.cs" company="Selenium Committers">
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

using WebDriverBiDi;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Waits for the navigation that a command may have begun without saying so.
/// </summary>
internal sealed class NavigationSettler
{
    private readonly BiDiSession session;
    private readonly PageWaiter waiter;
    private readonly ScriptRunner scripts;

    public NavigationSettler(BiDiSession session, PageWaiter waiter, ScriptRunner scripts)
    {
        this.session = session;
        this.waiter = waiter;
        this.scripts = scripts;
    }

    /// <summary>
    /// Waits for the navigation that input or a script began, if it began one.
    /// </summary>
    /// <param name="activityBefore">The activity count of the current context before the command.</param>
    /// <param name="hasNavigated">Whether the page says that a navigation began, or <see langword="null"/> to ask it.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the page is ready, or a prompt is open.</returns>
    public async Task SettleAsync(long activityBefore, bool? hasNavigated, CancellationToken cancellationToken)
    {
        string context = this.session.CurrentContext;
        if (!this.session.WaitsForPages)
        {
            return;
        }

        // A prompt in any window ends the wait. A popup from the same site shares the page's event loop, so a prompt
        // that the popup opens stops the page's scripts, and the page cannot answer until the prompt is closed.
        bool IsAnnounced()
        {
            return !this.session.State.Exists(context)
                || this.session.State.GetActivityCount(context) != activityBefore
                || this.session.State.HasOpenPrompt;
        }

        if (!IsAnnounced())
        {
            // Chrome can answer before it announces a navigation, so silence proves nothing. See PageScripts.
            // It can also hold the question back until the new page arrives, so do not wait for the answer alone.
            using CancellationTokenSource announcementSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            if (hasNavigated is null)
            {
                Task<bool> answer = this.AskWhetherNavigatedAsync(context, cancellationToken);
                Task<bool> announcement = this.waiter.WaitForStateAsync(IsAnnounced, null, announcementSource.Token);
                PageWaiter.Abandon(announcement);
                if (await Task.WhenAny(answer, announcement).ConfigureAwait(false) == answer)
                {
                    hasNavigated = await answer.ConfigureAwait(false);
                }
                else
                {
                    PageWaiter.Abandon(answer);
                }

                announcementSource.Cancel();
            }

            if (hasNavigated is true && !IsAnnounced())
            {
                await this.waiter.WaitForStateAsync(IsAnnounced, PageWaiter.AnnouncementTimeout, cancellationToken).ConfigureAwait(false);
            }
        }

        await this.waiter.WaitForPageAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<bool> AskWhetherNavigatedAsync(string context, CancellationToken cancellationToken)
    {
        try
        {
            return await this.scripts.ActAsync(PageFunctions.HasNavigated, [], cancellationToken, context).ConfigureAwait(false) is true;
        }
        catch (WebDriverBiDiErrorResponseException)
        {
            // The document went away before it could answer.
            return true;
        }
    }
}
