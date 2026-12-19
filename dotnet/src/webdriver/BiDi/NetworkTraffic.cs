// <copyright file="NetworkTraffic.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Everything that deals with the network traffic of a session.
/// </summary>
internal sealed class NetworkTraffic
{
    private const string BeforeRequestSent = "network.beforeRequestSent";
    private const string ResponseStarted = "network.responseStarted";
    private const string ResponseCompleted = "network.responseCompleted";
    private const string AuthRequired = "network.authRequired";

    private readonly NetworkSubscriptions subscriptions;
    private readonly RequestInterception requests;
    private readonly ResponseInterception responses;
    private readonly AuthenticationInterception authentication;

    /// <summary>
    /// Initializes a new instance of the <see cref="NetworkTraffic"/> class.
    /// </summary>
    /// <param name="session">The session.</param>
    public NetworkTraffic(BiDiSession session)
    {
        NetworkAnswer answer = new(session, this.Errors);
        this.subscriptions = new NetworkSubscriptions(session);
        this.requests = new RequestInterception(session, this.Errors, answer);
        this.responses = new ResponseInterception(session, this.Errors, answer);
        this.authentication = new AuthenticationInterception(session, this.Errors, answer);
        this.Observer = new NetworkObserver(session, this.Errors);
    }

    /// <summary>
    /// Gets the exceptions that handlers have thrown.
    /// </summary>
    public NetworkErrors Errors { get; } = new();

    /// <summary>
    /// Gets the object that reports traffic without pausing it.
    /// </summary>
    public NetworkObserver Observer { get; }

    /// <summary>
    /// Gets the handlers of requests.
    /// </summary>
    public NetworkHandlerRegistry<InterceptedRequest> RequestHandlers => this.requests.Handlers;

    /// <summary>
    /// Gets the handlers of responses.
    /// </summary>
    public NetworkHandlerRegistry<InterceptedResponse> ResponseHandlers => this.responses.Handlers;

    /// <summary>
    /// Gets the handlers of authentication challenges.
    /// </summary>
    public NetworkHandlerRegistry<AuthenticationChallenge> AuthenticationHandlers => this.authentication.Handlers;

    /// <summary>
    /// Makes sure that the session receives what request handlers need.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when it does.</returns>
    public Task PrepareForRequestsAsync(CancellationToken cancellationToken)
    {
        return this.subscriptions.EnsureAsync(BeforeRequestSent, cancellationToken);
    }

    /// <summary>
    /// Makes sure that the session receives what response handlers need.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when it does.</returns>
    public Task PrepareForResponsesAsync(CancellationToken cancellationToken)
    {
        return this.subscriptions.EnsureAsync(ResponseStarted, cancellationToken);
    }

    /// <summary>
    /// Makes sure that the session receives what authentication handlers need.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when it does.</returns>
    public Task PrepareForAuthenticationAsync(CancellationToken cancellationToken)
    {
        return this.subscriptions.EnsureAsync(AuthRequired, cancellationToken);
    }

    /// <summary>
    /// Makes sure that the session receives what the observer needs.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when it does.</returns>
    public async Task PrepareForObserverAsync(CancellationToken cancellationToken)
    {
        await this.subscriptions.EnsureAsync(BeforeRequestSent, cancellationToken).ConfigureAwait(false);
        await this.subscriptions.EnsureAsync(ResponseCompleted, cancellationToken).ConfigureAwait(false);
    }
}
