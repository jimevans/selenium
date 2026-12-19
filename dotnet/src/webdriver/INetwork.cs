// <copyright file="INetwork.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium;

/// <summary>
/// Observes and changes the network traffic of a session. It needs a session that uses WebDriver BiDi.
/// </summary>
/// <remarks>
/// <para>The handler added last is run first. A handler can change what it is given, which passes to the next one, or
/// settle it, which stops the others from being run. If no handler settles it, it goes on with the changes made.</para>
/// <para>If a handler throws, the request fails, and the next or current driver command throws a
/// <see cref="WebDriverException"/> whose inner exception is the one from the handler. If there is no other command,
/// <see cref="IWebDriver.QuitAsync"/> throws it once the session has ended.</para>
/// <para>A handler can use the driver, but not to wait for the page whose request it is holding.</para>
/// </remarks>
public interface INetwork
{
    /// <summary>
    /// Occurs when the browser sends a request, after <see cref="StartMonitoringAsync"/>. The request does not wait.
    /// </summary>
    event EventHandler<NetworkRequestSentEventArgs>? NetworkRequestSent;

    /// <summary>
    /// Occurs when the browser has received a response, after <see cref="StartMonitoringAsync"/>. The response does not wait, and its
    /// body is not available.
    /// </summary>
    event EventHandler<NetworkResponseReceivedEventArgs>? NetworkResponseReceived;

    /// <summary>
    /// Adds a handler that is run for each request, which waits for it. It can change the request, fail it, or answer it.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">Which requests to handle, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    Task<NetworkHandler> AddRequestHandlerAsync(Action<InterceptedRequest> handler, RequestHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an asynchronous handler that is run for each request, which waits for it. It can change the request, fail it, or answer it.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">Which requests to handle, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    Task<NetworkHandler> AddRequestHandlerAsync(Func<InterceptedRequest, Task> handler, RequestHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a handler added for requests. Those it is already handling are not affected.
    /// </summary>
    /// <param name="handler">The handler, as returned when it was added.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentException">If <paramref name="handler"/> was not added for requests in this session, or was already removed.</exception>
    Task RemoveRequestHandlerAsync(NetworkHandler handler, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes every handler added for requests.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task ClearRequestHandlersAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a handler that is run for each response, which waits for it. It can change the response or fail it.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">Which responses to handle, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    Task<NetworkHandler> AddResponseHandlerAsync(Action<InterceptedResponse> handler, NetworkHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an asynchronous handler that is run for each response, which waits for it. It can change the response or fail it.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">Which responses to handle, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    Task<NetworkHandler> AddResponseHandlerAsync(Func<InterceptedResponse, Task> handler, NetworkHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a handler added for responses. Those it is already handling are not affected.
    /// </summary>
    /// <param name="handler">The handler, as returned when it was added.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentException">If <paramref name="handler"/> was not added for responses in this session, or was already removed.</exception>
    Task RemoveResponseHandlerAsync(NetworkHandler handler, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes every handler added for responses.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task ClearResponseHandlersAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a handler that is run for each authentication challenge, which waits for it. It can give credentials or refuse.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">Which authentication challenges to handle, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    Task<NetworkHandler> AddAuthenticationHandlerAsync(Action<AuthenticationChallenge> handler, NetworkHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an asynchronous handler that is run for each authentication challenge, which waits for it. It can give credentials or refuse.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">Which authentication challenges to handle, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    Task<NetworkHandler> AddAuthenticationHandlerAsync(Func<AuthenticationChallenge, Task> handler, NetworkHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Answers authentication challenges with credentials.
    /// </summary>
    /// <param name="credentials">The credentials, which must be <see cref="PasswordCredentials"/>.</param>
    /// <param name="options">Which authentication challenges to answer, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, which is removed like any other for authentication.</returns>
    /// <exception cref="ArgumentException">If <paramref name="credentials"/> are of another kind, or have no user name or password.</exception>
    Task<NetworkHandler> AddAuthenticationAsync(ICredentials credentials, NetworkHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Answers authentication challenges with a user name and password.
    /// </summary>
    /// <param name="userName">The user name.</param>
    /// <param name="password">The password.</param>
    /// <param name="options">Which authentication challenges to answer, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, which is removed like any other for authentication.</returns>
    Task<NetworkHandler> AddAuthenticationAsync(string userName, string password, NetworkHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a handler added for authentication challenges. Those it is already handling are not affected.
    /// </summary>
    /// <param name="handler">The handler, as returned when it was added.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentException">If <paramref name="handler"/> was not added for authentication challenges in this session, or was already removed.</exception>
    Task RemoveAuthenticationHandlerAsync(NetworkHandler handler, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes every handler added for authentication challenges.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task ClearAuthenticationHandlersAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts raising <see cref="NetworkRequestSent"/> and <see cref="NetworkResponseReceived"/>. Handlers do not need it.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task StartMonitoringAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops raising <see cref="NetworkRequestSent"/> and <see cref="NetworkResponseReceived"/>, once those already
    /// received have been raised.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task StopMonitoringAsync();
}
