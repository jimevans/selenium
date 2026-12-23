// <copyright file="PageInstaller.cs" company="Selenium Committers">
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
using WebDriverBiDi.Script;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Puts functions into pages, both those that are open and those that open later.
/// </summary>
internal sealed class PageInstaller
{
    private readonly BiDiSession session;
    private readonly PageWaiter waiter;

    public PageInstaller(BiDiSession session)
    {
        this.session = session;
        this.waiter = new PageWaiter(session);
    }

    /// <summary>
    /// Runs a function in every page, including those that are open now.
    /// </summary>
    /// <param name="declaration">The function. A page that opens meanwhile can run it twice.</param>
    /// <param name="channel">A channel to pass to it, if it sends messages.</param>
    /// <param name="sandbox">The sandbox to run it in, or <see langword="null"/> for the page itself.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <param name="window">The only window to run it in, or <see langword="null"/> for every window.</param>
    /// <returns>The ID of the preload script.</returns>
    /// <exception cref="JavaScriptException">If the function fails in an open page. It is then not installed.</exception>
    public async Task<string> InstallAsync(string declaration, string? channel, string? sandbox, CancellationToken cancellationToken, string? window = null)
    {
        string id = await this.AddPreloadScriptAsync(declaration, channel, sandbox, cancellationToken, window).ConfigureAwait(false);
        try
        {
            await this.RunInOpenPagesAsync(declaration, channel, sandbox, cancellationToken, window).ConfigureAwait(false);
            return id;
        }
        catch
        {
            await this.RemovePreloadScriptAsync(id, CancellationToken.None).ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>
    /// Runs a function in every page that opens from now on, before the page's own scripts.
    /// </summary>
    /// <param name="declaration">The function.</param>
    /// <param name="channel">A channel to pass to it, if it sends messages.</param>
    /// <param name="sandbox">The sandbox to run it in, or <see langword="null"/> for the page itself.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <param name="window">The only window to run it in, or <see langword="null"/> for every window.</param>
    /// <returns>The ID of the preload script.</returns>
    public async Task<string> AddPreloadScriptAsync(string declaration, string? channel, string? sandbox, CancellationToken cancellationToken, string? window = null)
    {
        AddPreloadScriptCommandParameters command = new(declaration) { Sandbox = sandbox };
        if (window is not null)
        {
            command.BrowsingContextIds.Add(window);
        }

        if (channel is not null)
        {
            command.Arguments.Add(CreateChannel(channel));
        }

        return (await this.session.Connection.Script.AddPreloadScriptAsync(command, null, cancellationToken).ConfigureAwait(false)).PreloadScriptId;
    }

    /// <summary>
    /// Stops running a function in new pages.
    /// </summary>
    /// <param name="id">The ID of the preload script.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when it has been removed.</returns>
    public Task RemovePreloadScriptAsync(string id, CancellationToken cancellationToken)
    {
        return this.session.Connection.Script.RemovePreloadScriptAsync(new RemovePreloadScriptCommandParameters(id), null, cancellationToken);
    }

    /// <summary>
    /// Runs a function in every window and frame that is open.
    /// </summary>
    /// <param name="declaration">The function.</param>
    /// <param name="channel">A channel to pass to it, if it sends messages.</param>
    /// <param name="sandbox">The sandbox to run it in, or <see langword="null"/> for the page itself.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <param name="window">The only window to run it in, with its frames, or <see langword="null"/> for every window.</param>
    /// <returns>A task that completes when every page that can has run it.</returns>
    /// <exception cref="JavaScriptException">If the function fails.</exception>
    public async Task RunInOpenPagesAsync(string declaration, string? channel, string? sandbox, CancellationToken cancellationToken, string? window = null)
    {
        foreach (string id in this.session.State.GetAllIds())
        {
            if (window is not null && this.session.State.GetWindowId(id) != window)
            {
                continue;
            }

            CallFunctionCommandParameters command = new(declaration, false, new ContextTarget(id) { Sandbox = sandbox });
            if (channel is not null)
            {
                command.Arguments.Add(CreateChannel(channel));
            }

            try
            {
                // A page with an open prompt runs it once the prompt has been closed.
                Task<EvaluateResult> call = this.session.Connection.Script.CallFunctionAsync(command, System.Threading.Timeout.InfiniteTimeSpan, cancellationToken);
                if (await this.waiter.FinishesBeforePromptAsync(call, this.session.CommandTimeout, WebDriverError.Timeout, cancellationToken, this.session.State.GetWindowId(id)).ConfigureAwait(false)
                    && await call.ConfigureAwait(false) is EvaluateResultException failure)
                {
                    throw new JavaScriptException($"javascript error: {failure.ExceptionDetails.Text}");
                }
            }
            catch (WebDriverBiDiErrorResponseException ex) when (ex.ErrorCode == ErrorCode.NoSuchFrame)
            {
                // The page has closed.
            }
        }
    }

    private static ChannelValue CreateChannel(string id)
    {
        // An element only has to be named, not described.
        return new ChannelValue(new ChannelProperties(id) { SerializationOptions = new() { MaxDomDepth = 0 } });
    }
}
