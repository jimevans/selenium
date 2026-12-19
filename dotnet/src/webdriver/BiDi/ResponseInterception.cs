// <copyright file="ResponseInterception.cs" company="Selenium Committers">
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
using WebDriverBiDi.Network;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Runs the handlers of responses, before the page receives them.
/// </summary>
internal sealed class ResponseInterception
{
    private readonly BiDiSession session;
    private readonly NetworkErrors errors;
    private readonly NetworkAnswer answer;

    public ResponseInterception(BiDiSession session, NetworkErrors errors, NetworkAnswer answer)
    {
        this.session = session;
        this.errors = errors;
        this.answer = answer;
        this.Handlers = new NetworkHandlerRegistry<InterceptedResponse>(session, InterceptPhase.ResponseStarted);
        session.Connection.Network.OnResponseStarted.AddObserver(this.HandleAsync, ObservableEventHandlerOptions.RunHandlerAsynchronously);
    }

    /// <summary>
    /// Gets the handlers.
    /// </summary>
    public NetworkHandlerRegistry<InterceptedResponse> Handlers { get; }

    private async Task HandleAsync(ResponseStartedEventArgs networkEvent)
    {
        if (!networkEvent.IsBlocked)
        {
            return;
        }

        IReadOnlyList<NetworkRegistration<InterceptedResponse>>? handlers = await this.Handlers.FindAsync(networkEvent).ConfigureAwait(false);
        if (handlers is not null)
        {
            // Handlers must not run on the thread that delivers events, which commands depend on.
            await Task.Run(() => this.RunAsync(networkEvent, handlers)).ConfigureAwait(false);
        }
    }

    private async Task RunAsync(ResponseStartedEventArgs networkEvent, IReadOnlyList<NetworkRegistration<InterceptedResponse>> handlers)
    {
        string requestId = networkEvent.Request.RequestId;
        InterceptedResponse response = new(NetworkConverter.ReadRequest(networkEvent, this.session.State), NetworkConverter.ReadResponse(networkEvent.Response));
        try
        {
            foreach (NetworkRegistration<InterceptedResponse> handler in handlers)
            {
                await NetworkHandlerScope.RunAsync(handler.Callback, response).ConfigureAwait(false);
                if (response.Settlement.GetDecision() != NetworkDisposition.None)
                {
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            response.Settlement.Close();
            this.errors.Add(ex);
            await this.answer.TryAsync(() => this.answer.FailAsync(requestId)).ConfigureAwait(false);
            return;
        }

        NetworkDisposition decision = response.Settlement.Close();
        await this.answer.SendAsync(() => this.AnswerAsync(requestId, response, decision), () => this.answer.FailAsync(requestId)).ConfigureAwait(false);
    }

    private Task AnswerAsync(string requestId, InterceptedResponse response, NetworkDisposition decision)
    {
        if (decision == NetworkDisposition.Fail)
        {
            return this.answer.FailAsync(requestId);
        }

        if (response.Body is not null)
        {
            return this.session.Connection.Network.ProvideResponseAsync(new ProvideResponseCommandParameters(requestId)
            {
                StatusCode = (ulong)response.StatusCode,
                ReasonPhrase = response.ReasonPhrase,
                Headers = NetworkConverter.CreateHeadersForBody(response.Headers, response.Body),
                Body = BytesValue.FromByteArray(response.Body),
            });
        }

        return this.session.Connection.Network.ContinueResponseAsync(new ContinueResponseCommandParameters(requestId)
        {
            StatusCode = response.StatusCode == response.Original.StatusCode ? null : (ulong)response.StatusCode,
            ReasonPhrase = response.ReasonPhrase == response.Original.ReasonPhrase ? null : response.ReasonPhrase,
            Headers = NetworkConverter.CreateHeadersIfChanged(response.Headers, response.Original.Headers),
        });
    }
}
