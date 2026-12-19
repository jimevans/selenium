// <copyright file="RequestInterception.cs" company="Selenium Committers">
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
/// Runs the handlers of requests, before the browser sends them.
/// </summary>
internal sealed class RequestInterception
{
    private static readonly ILogger _logger = Log.GetLogger<RequestInterception>();

    private readonly BiDiSession session;
    private readonly NetworkErrors errors;
    private readonly NetworkAnswer answer;

    public RequestInterception(BiDiSession session, NetworkErrors errors, NetworkAnswer answer)
    {
        this.session = session;
        this.errors = errors;
        this.answer = answer;
        this.Handlers = new NetworkHandlerRegistry<InterceptedRequest>(session, InterceptPhase.BeforeRequestSent);
        session.Connection.Network.OnBeforeRequestSent.AddObserver(this.HandleAsync, ObservableEventHandlerOptions.RunHandlerAsynchronously);
    }

    /// <summary>
    /// Gets the handlers.
    /// </summary>
    public NetworkHandlerRegistry<InterceptedRequest> Handlers { get; }

    private async Task HandleAsync(BeforeRequestSentEventArgs networkEvent)
    {
        if (!networkEvent.IsBlocked)
        {
            return;
        }

        IReadOnlyList<NetworkRegistration<InterceptedRequest>>? handlers = await this.Handlers.FindAsync(networkEvent).ConfigureAwait(false);
        if (handlers is not null)
        {
            // Handlers must not run on the thread that delivers events, which commands depend on.
            await Task.Run(() => this.RunAsync(networkEvent, handlers)).ConfigureAwait(false);
        }
    }

    private async Task RunAsync(BeforeRequestSentEventArgs networkEvent, IReadOnlyList<NetworkRegistration<InterceptedRequest>> handlers)
    {
        string requestId = networkEvent.Request.RequestId;
        InterceptedRequest request = new(NetworkConverter.ReadRequest(networkEvent, this.session.State));
        try
        {
            foreach (NetworkRegistration<InterceptedRequest> handler in handlers)
            {
                request.CollectedBody = await this.GetBodyAsync(networkEvent.Request, handler.CollectorId).ConfigureAwait(false);
                await NetworkHandlerScope.RunAsync(handler.Callback, request).ConfigureAwait(false);
                if (request.Settlement.GetDecision() != NetworkDisposition.None)
                {
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            request.Settlement.Close();
            this.errors.Add(ex);
            await this.answer.TryAsync(() => this.answer.FailAsync(requestId)).ConfigureAwait(false);
            return;
        }

        NetworkDisposition decision = request.Settlement.Close();
        await this.answer.SendAsync(() => this.AnswerAsync(requestId, request, decision), () => this.answer.FailAsync(requestId)).ConfigureAwait(false);

        // Chrome can lose track of a paused request whose body is let go before it has been answered.
        foreach (string collector in handlers.Select(handler => handler.CollectorId).OfType<string>())
        {
            await this.answer.TryAsync(() => this.session.Connection.Network.DisownDataAsync(new DisownDataCommandParameters(collector, requestId, DataType.Request))).ConfigureAwait(false);
        }
    }

    private Task AnswerAsync(string requestId, InterceptedRequest request, NetworkDisposition decision)
    {
        if (decision == NetworkDisposition.Fail)
        {
            return this.answer.FailAsync(requestId);
        }

        if (decision == NetworkDisposition.Respond)
        {
            MockResponse response = request.Response!;
            byte[] body = response.Body ?? [];
            return this.session.Connection.Network.ProvideResponseAsync(new ProvideResponseCommandParameters(requestId)
            {
                StatusCode = (ulong)response.StatusCode,
                ReasonPhrase = response.ReasonPhrase,
                Headers = NetworkConverter.CreateHeadersForBody(response.Headers, body),
                Body = BytesValue.FromByteArray(body),
            });
        }

        return this.session.Connection.Network.ContinueRequestAsync(new ContinueRequestCommandParameters(requestId)
        {
            Url = request.Url == request.Original.Url ? null : request.Url,
            Method = request.Method == request.Original.Method ? null : request.Method,
            Headers = NetworkConverter.CreateHeadersIfChanged(request.Headers, request.Original.Headers),
            Body = request.ReplacedBody is null ? null : BytesValue.FromByteArray(request.ReplacedBody),
        });
    }

    private async Task<byte[]?> GetBodyAsync(RequestData request, string? collectorId)
    {
        if (collectorId is null || request.BodySize is null or 0)
        {
            return null;
        }

        try
        {
            GetDataCommandParameters command = new(request.RequestId, DataType.Request) { CollectorId = collectorId };
            GetDataCommandResult data = await this.session.Connection.Network.GetDataAsync(command).ConfigureAwait(false);
            return data.Bytes.ValueAsByteArray;
        }
        catch (WebDriverBiDiErrorResponseException ex)
        {
            _logger.Warn($"The body of a request is not available to its handler: {ex.ProtocolErrorMessage}");
            return null;
        }
    }
}
