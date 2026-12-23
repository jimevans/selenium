// <copyright file="NetworkManager.cs" company="Selenium Committers">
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

using OpenQA.Selenium.BiDi;
using WebDriverBiDi;

namespace OpenQA.Selenium;

/// <summary>
/// The network API of a driver.
/// </summary>
internal sealed class NetworkManager : INetwork
{
    private readonly WebDriver driver;

    /// <summary>
    /// Initializes a new instance of the <see cref="NetworkManager"/> class.
    /// </summary>
    /// <param name="driver">The driver.</param>
    public NetworkManager(WebDriver driver)
    {
        this.driver = driver;
    }

    /// <inheritdoc/>
    public Task<NetworkHandler> AddRequestHandlerAsync(Action<InterceptedRequest> handler, RequestHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddRequestHandlerAsync(networkEvent => RunSynchronously(handler, networkEvent), options, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<NetworkHandler> AddRequestHandlerAsync(Func<InterceptedRequest, Task> handler, RequestHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        NetworkTraffic traffic = this.GetTraffic();
        NetworkHandler added = await AddAsync(traffic.RequestHandlers, traffic.PrepareForRequestsAsync, handler, options, cancellationToken).ConfigureAwait(false);
        added.Remover = () => this.RemoveRequestHandlerAsync(added);
        return added;
    }

    /// <inheritdoc/>
    public async Task RemoveRequestHandlerAsync(NetworkHandler handler, CancellationToken cancellationToken = default)
    {
        await RemoveAsync(this.GetTraffic().RequestHandlers, handler, "requests", cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task ClearRequestHandlersAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (this.FindTraffic() is { } traffic)
        {
            await TranslateErrorsAsync(traffic.RequestHandlers.ClearAsync).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public Task<NetworkHandler> AddResponseHandlerAsync(Action<InterceptedResponse> handler, NetworkHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddResponseHandlerAsync(networkEvent => RunSynchronously(handler, networkEvent), options, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<NetworkHandler> AddResponseHandlerAsync(Func<InterceptedResponse, Task> handler, NetworkHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        NetworkTraffic traffic = this.GetTraffic();
        NetworkHandler added = await AddAsync(traffic.ResponseHandlers, traffic.PrepareForResponsesAsync, handler, options, cancellationToken).ConfigureAwait(false);
        added.Remover = () => this.RemoveResponseHandlerAsync(added);
        return added;
    }

    /// <inheritdoc/>
    public async Task RemoveResponseHandlerAsync(NetworkHandler handler, CancellationToken cancellationToken = default)
    {
        await RemoveAsync(this.GetTraffic().ResponseHandlers, handler, "responses", cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task ClearResponseHandlersAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (this.FindTraffic() is { } traffic)
        {
            await TranslateErrorsAsync(traffic.ResponseHandlers.ClearAsync).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public Task<NetworkHandler> AddAuthenticationHandlerAsync(Action<AuthenticationChallenge> handler, NetworkHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddAuthenticationHandlerAsync(networkEvent => RunSynchronously(handler, networkEvent), options, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<NetworkHandler> AddAuthenticationHandlerAsync(Func<AuthenticationChallenge, Task> handler, NetworkHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        NetworkTraffic traffic = this.GetTraffic();
        NetworkHandler added = await AddAsync(traffic.AuthenticationHandlers, traffic.PrepareForAuthenticationAsync, handler, options, cancellationToken).ConfigureAwait(false);
        added.Remover = () => this.RemoveAuthenticationHandlerAsync(added);
        return added;
    }

    /// <inheritdoc/>
    public async Task RemoveAuthenticationHandlerAsync(NetworkHandler handler, CancellationToken cancellationToken = default)
    {
        await RemoveAsync(this.GetTraffic().AuthenticationHandlers, handler, "authentication challenges", cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task ClearAuthenticationHandlersAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (this.FindTraffic() is { } traffic)
        {
            await TranslateErrorsAsync(traffic.AuthenticationHandlers.ClearAsync).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public Task<NetworkHandler> AddAuthenticationAsync(ICredentials credentials, NetworkHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        AuthenticationChallenge.CheckCredentials(credentials);
        return this.AddAuthenticationHandlerAsync(new CredentialsHandler(credentials).HandleAsync, options, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<NetworkHandler> AddAuthenticationAsync(string userName, string password, NetworkHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(userName);
        ArgumentNullException.ThrowIfNull(password);
        return this.AddAuthenticationAsync(new PasswordCredentials(userName, password), options, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<NetworkHandler> AddRequestSentHandlerAsync(Action<NetworkRequestInfo> handler, NetworkMonitorOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddRequestSentHandlerAsync(networkEvent => RunSynchronously(handler, networkEvent), options, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<NetworkHandler> AddRequestSentHandlerAsync(Func<NetworkRequestInfo, Task> handler, NetworkMonitorOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        NetworkMonitorOptions checkedOptions = this.CheckMonitorOptions(options);
        NetworkTraffic traffic = this.GetTraffic();
        await TranslateErrorsAsync(() => traffic.PrepareForObserverAsync(cancellationToken)).ConfigureAwait(false);
        NetworkHandler added = traffic.Observer.AddRequestSentHandler(handler, checkedOptions);
        added.Remover = () => this.RemoveRequestSentHandlerAsync(added);
        return added;
    }

    /// <inheritdoc/>
    public Task RemoveRequestSentHandlerAsync(NetworkHandler handler, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        cancellationToken.ThrowIfCancellationRequested();
        if (!this.GetTraffic().Observer.RemoveRequestSentHandler(handler))
        {
            throw new ArgumentException("There is no such monitoring handler for requests sent.", nameof(handler));
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task ClearRequestSentHandlersAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        this.FindTraffic()?.Observer.ClearRequestSentHandlers();
        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task<NetworkHandler> AddResponseReceivedHandlerAsync(Action<ReceivedResponse> handler, NetworkMonitorOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddResponseReceivedHandlerAsync(networkEvent => RunSynchronously(handler, networkEvent), options, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<NetworkHandler> AddResponseReceivedHandlerAsync(Func<ReceivedResponse, Task> handler, NetworkMonitorOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        NetworkMonitorOptions checkedOptions = this.CheckMonitorOptions(options);
        NetworkTraffic traffic = this.GetTraffic();
        await TranslateErrorsAsync(() => traffic.PrepareForObserverAsync(cancellationToken)).ConfigureAwait(false);
        NetworkHandler added = traffic.Observer.AddResponseReceivedHandler(handler, checkedOptions);
        added.Remover = () => this.RemoveResponseReceivedHandlerAsync(added);
        return added;
    }

    /// <inheritdoc/>
    public Task RemoveResponseReceivedHandlerAsync(NetworkHandler handler, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        cancellationToken.ThrowIfCancellationRequested();
        if (!this.GetTraffic().Observer.RemoveResponseReceivedHandler(handler))
        {
            throw new ArgumentException("There is no such monitoring handler for responses received.", nameof(handler));
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    public Task ClearResponseReceivedHandlersAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        this.FindTraffic()?.Observer.ClearResponseReceivedHandlers();
        return Task.CompletedTask;
    }

    private static Task RunSynchronously<TEvent>(Action<TEvent> handler, TEvent networkEvent)
    {
        handler(networkEvent);
        return Task.CompletedTask;
    }

    private static async Task<NetworkHandler> AddAsync<TEvent>(
        NetworkHandlerRegistry<TEvent> registry,
        Func<CancellationToken, Task> prepare,
        Func<TEvent, Task> handler,
        NetworkHandlerOptions? options,
        CancellationToken cancellationToken)
    {
        options ??= new NetworkHandlerOptions();
        if (options.WindowHandle is not null && options.UserContext is not null)
        {
            throw new ArgumentException("A network handler can be for a window or for a user context, but not both.", nameof(options));
        }

        if (options.UrlPatterns.Contains(null!))
        {
            throw new ArgumentException("A URL pattern cannot be null.", nameof(options));
        }

        NetworkHandler? added = null;
        await TranslateErrorsAsync(async () =>
        {
            await prepare(cancellationToken).ConfigureAwait(false);
            added = await registry.AddAsync(handler, options, cancellationToken).ConfigureAwait(false);
        }).ConfigureAwait(false);
        return added!;
    }

    private static async Task RemoveAsync<TEvent>(NetworkHandlerRegistry<TEvent> registry, NetworkHandler handler, string kind, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handler);
        cancellationToken.ThrowIfCancellationRequested();
        bool isRemoved = false;
        await TranslateErrorsAsync(async () => isRemoved = await registry.RemoveAsync(handler).ConfigureAwait(false)).ConfigureAwait(false);
        if (!isRemoved)
        {
            throw new ArgumentException($"There is no such handler for {kind}.", nameof(handler));
        }
    }

    private static async Task TranslateErrorsAsync(Func<Task> operation)
    {
        try
        {
            await operation().ConfigureAwait(false);
        }
        catch (WebDriverBiDiErrorResponseException ex) when (ex.ErrorCode == ErrorCode.NoSuchFrame)
        {
            throw new NoSuchWindowException("There is no window with the handle that the network handler is for.", ex);
        }
        catch (WebDriverBiDiErrorResponseException ex) when (ex.ErrorCode == ErrorCode.InvalidArgument)
        {
            throw new WebDriverArgumentException(ex.ProtocolErrorMessage, ex);
        }
        catch (WebDriverBiDiException ex)
        {
            throw new WebDriverException($"The browser could not change how network traffic is handled: {ex.Message}", ex);
        }
    }

    private NetworkTraffic? FindTraffic()
    {
        return (this.driver.CommandExecutor as BiDiCommandExecutor)?.Network;
    }

    private NetworkTraffic GetTraffic()
    {
        return this.FindTraffic() ?? throw new WebDriverException("The network API needs a session that uses WebDriver BiDi.");
    }

    private NetworkMonitorOptions CheckMonitorOptions(NetworkMonitorOptions? options)
    {
        options ??= new NetworkMonitorOptions();
        if (options.WindowHandle is not null && options.UserContext is not null)
        {
            throw new ArgumentException("A network handler can be for a window or for a user context, but not both.", nameof(options));
        }

        if (options.WindowHandle is { } window && this.FindTraffic() is not null && !this.GetSession().State.IsWindow(window))
        {
            throw new NoSuchWindowException("There is no window with the handle that the network handler is for.");
        }

        return options;
    }

    private BiDiSession GetSession()
    {
        return ((BiDiCommandExecutor)this.driver.CommandExecutor).Session!;
    }
}
