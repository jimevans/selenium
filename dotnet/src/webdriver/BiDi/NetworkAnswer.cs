// <copyright file="NetworkAnswer.cs" company="Selenium Committers">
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
using WebDriverBiDi.Network;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Sends the browser the commands that let a paused request go on, and deals with those that fail.
/// </summary>
internal sealed class NetworkAnswer
{
    private static readonly ILogger _logger = Log.GetLogger<NetworkAnswer>();

    private readonly BiDiSession session;
    private readonly NetworkErrors errors;

    public NetworkAnswer(BiDiSession session, NetworkErrors errors)
    {
        this.session = session;
        this.errors = errors;
    }

    /// <summary>
    /// Sends an answer. If the browser does not accept it, sends another instead, so that the request is never left
    /// paused.
    /// </summary>
    /// <param name="answer">Sends the answer.</param>
    /// <param name="alternative">Sends the other answer.</param>
    /// <returns>A task that completes when the browser has accepted one of them, or the request no longer exists.</returns>
    public async Task SendAsync(Func<Task> answer, Func<Task> alternative)
    {
        try
        {
            await answer().ConfigureAwait(false);
        }
        catch (WebDriverBiDiErrorResponseException ex) when (ex.ErrorCode == ErrorCode.NoSuchRequest)
        {
            _logger.Debug($"A request ended before its handlers had finished: {ex.ProtocolErrorMessage}");
        }
        catch (WebDriverBiDiErrorResponseException ex)
        {
            this.errors.Add(new WebDriverException($"The browser did not accept the result of a network handler: {ex.ProtocolErrorMessage}", ex));
            await this.TryAsync(alternative).ConfigureAwait(false);
        }
        catch (WebDriverBiDiException ex)
        {
            // There is no connection any more, and so no request.
            _logger.Debug($"A paused request could not be answered: {ex.Message}");
        }
    }

    /// <summary>
    /// Sends an answer whose failure does not matter.
    /// </summary>
    /// <param name="answer">Sends the answer.</param>
    /// <returns>A task that completes when the browser has answered.</returns>
    public async Task TryAsync(Func<Task> answer)
    {
        try
        {
            await answer().ConfigureAwait(false);
        }
        catch (WebDriverBiDiException ex)
        {
            _logger.Debug($"A paused request could not be answered: {ex.Message}");
        }
    }

    /// <summary>
    /// Fails a request.
    /// </summary>
    /// <param name="requestId">The ID of the request.</param>
    /// <returns>A task that completes when the request has failed.</returns>
    public Task FailAsync(string requestId)
    {
        return this.session.Connection.Network.FailRequestAsync(new FailRequestCommandParameters(requestId));
    }
}
