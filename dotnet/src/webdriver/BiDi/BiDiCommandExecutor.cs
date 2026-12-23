// <copyright file="BiDiCommandExecutor.cs" company="Selenium Committers">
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

using System.Diagnostics.CodeAnalysis;
using OpenQA.Selenium.Internal.Logging;
using WebDriverBiDi;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Runs classic WebDriver commands over WebDriver BiDi.
/// </summary>
/// <remarks>
/// It wraps another executor, which starts and ends the session and runs the commands that BiDi cannot. If the session
/// has no BiDi connection, the other executor runs everything.
/// </remarks>
internal sealed class BiDiCommandExecutor : ICommandExecutor
{
    private static readonly ILogger _logger = Log.GetLogger<BiDiCommandExecutor>();

    private readonly ICommandExecutor httpExecutor;
    private readonly TimeSpan commandTimeout;
    private readonly HashSet<string> registeredCommands = [];
    private readonly SemaphoreSlim commandLock = new(1, 1);
    private BiDiSession? session;
    private BiDiCommandRunner? runner;
    private bool isDisposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="BiDiCommandExecutor"/> class.
    /// </summary>
    /// <param name="httpExecutor">The executor that sends commands over HTTP.</param>
    /// <param name="commandTimeout">The maximum amount of time to wait for a BiDi command that has no limit of its own.</param>
    public BiDiCommandExecutor(ICommandExecutor httpExecutor, TimeSpan commandTimeout)
    {
        this.httpExecutor = httpExecutor;
        this.commandTimeout = commandTimeout;
    }

    /// <summary>
    /// Gets the executor that sends commands over HTTP.
    /// </summary>
    public ICommandExecutor HttpExecutor => this.httpExecutor;

    /// <summary>
    /// Gets the BiDi session, or <see langword="null"/> if there is none.
    /// </summary>
    public BiDiSession? Session => this.session;

    /// <summary>
    /// Gets the BiDi connection, or <see langword="null"/> if the session does not use BiDi.
    /// </summary>
    public BiDiDriver? Connection => this.session?.Connection;

    /// <summary>
    /// Gets everything that deals with network traffic, or <see langword="null"/> if the session does not use BiDi.
    /// </summary>
    public NetworkTraffic? Network => this.runner?.Network;

    /// <summary>
    /// Gets everything that deals with the events of scripts in pages, once the session has begun.
    /// </summary>
    public ScriptTraffic? Script => this.runner?.Script;

    /// <summary>
    /// Finds the driver inside any that wrap it.
    /// </summary>
    /// <param name="driver">The driver, or an object that wraps it.</param>
    /// <returns>The driver.</returns>
    public static IWebDriver Unwrap(IWebDriver driver)
    {
        IWebDriver unwrapped = driver;
        while (unwrapped is IWrapsDriver wrapper)
        {
            unwrapped = wrapper.WrappedDriver;
        }

        return unwrapped;
    }

    /// <inheritdoc/>
    public bool TryAddCommand(string commandName, [NotNullWhen(true)] CommandInfo? info)
    {
        if (!this.httpExecutor.TryAddCommand(commandName, info))
        {
            return false;
        }

        this.registeredCommands.Add(commandName);
        return true;
    }

    /// <inheritdoc/>
    [Obsolete("Use ExecuteAsync instead.")]
    public Response Execute(Command commandToExecute)
    {
        return Task.Run(() => this.ExecuteAsync(commandToExecute)).GetAwaiter().GetResult();
    }

    /// <inheritdoc/>
    public async Task<Response> ExecuteAsync(Command commandToExecute, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(commandToExecute);

        if (commandToExecute.Name == DriverCommand.NewSession)
        {
            return await this.StartSessionAsync(commandToExecute, cancellationToken).ConfigureAwait(false);
        }

        // Ending the session clears the field, which can happen while this command waits for its turn.
        BiDiCommandRunner? currentRunner = this.runner;
        if (currentRunner is null)
        {
            return await this.httpExecutor.ExecuteAsync(commandToExecute, cancellationToken).ConfigureAwait(false);
        }

        // ************************************************************************************************************
        // CLASSIC HTTP FALLBACK: ending the session over HTTP lets the browser driver clean up after itself. It can go
        // once sessions can be started, and so ended, over BiDi alone. It does not wait for other commands to finish.
        // ************************************************************************************************************
        if (commandToExecute.Name == DriverCommand.Quit)
        {
            this.session?.IsEnding = true;
            Response response = await this.httpExecutor.ExecuteAsync(commandToExecute, cancellationToken).ConfigureAwait(false);
            await this.DisconnectAsync().ConfigureAwait(false);
            return response;
        }

        if (NetworkHandlerScope.IsActive)
        {
            return await currentRunner.ExecuteInHandlerAsync(commandToExecute, cancellationToken).ConfigureAwait(false);
        }

        // Commands that overlap would race on the current frame, navigation and prompt.
        await this.commandLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Response response = await currentRunner.ExecuteAsync(commandToExecute, cancellationToken).ConfigureAwait(false);
            if (commandToExecute.Name == DriverCommand.Close && response.Status == WebDriverResult.Success && this.session is { } closed && closed.State.GetWindowIds().Count == 0)
            {
                await this.EndAfterLastWindowAsync(closed, commandToExecute.SessionId).ConfigureAwait(false);
            }

            return response;
        }
        finally
        {
            this.commandLock.Release();
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (!this.isDisposed)
        {
            this.isDisposed = true;
            Task.Run(this.DisconnectAsync).GetAwaiter().GetResult();
            this.httpExecutor.Dispose();
        }
    }

    // ****************************************************************************************************************
    // CLASSIC HTTP FALLBACK: New Session goes over HTTP because that is how Selenium learns the address of the BiDi
    // connection. It can go once browsers can be started, and sessions created, over BiDi alone.
    // ****************************************************************************************************************
    private async Task<Response> StartSessionAsync(Command command, CancellationToken cancellationToken)
    {
        BiDiSessionRequest? request = BiDiSessionRequest.TryCreate(command.Parameters);
        if (request is null)
        {
            return await this.httpExecutor.ExecuteAsync(command, cancellationToken).ConfigureAwait(false);
        }

        Response response = await this.httpExecutor.ExecuteAsync(new Command(command.SessionId, command.Name, request.Parameters), cancellationToken).ConfigureAwait(false);
        if (response.Status != WebDriverResult.Success || response.Value is not Dictionary<string, object?> capabilities || response.SessionId is null)
        {
            return response;
        }

        if (!capabilities.TryGetValue(CapabilityType.WebSocketUrl, out object? address) || address is not string webSocketUrl)
        {
            // That session was told to leave prompts open for the client to handle, which would be wrong without BiDi.
            _logger.Warn("The server did not provide a WebDriver BiDi connection, so the session will use classic HTTP.");
            await this.EndSessionAsync(response.SessionId).ConfigureAwait(false);
            return await this.httpExecutor.ExecuteAsync(command, cancellationToken).ConfigureAwait(false);
        }

        capabilities[CapabilityType.UnhandledPromptBehavior] = request.PromptBehavior;
        BiDiSession newSession = new(capabilities, request.PromptBehavior, this.commandTimeout);
        try
        {
            await newSession.ConnectAsync(webSocketUrl, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await newSession.DisposeAsync().ConfigureAwait(false);
            await this.EndSessionAsync(response.SessionId).ConfigureAwait(false);
            if (ex is WebDriverBiDiException)
            {
                throw new WebDriverException($"The session was created, but its WebDriver BiDi connection at {webSocketUrl} could not be used: {ex.Message}", ex);
            }

            throw;
        }

        this.session = newSession;
        this.runner = new BiDiCommandRunner(newSession, this.httpExecutor, this.registeredCommands);
        return response;
    }

    // ****************************************************************************************************************
    // CLASSIC HTTP FALLBACK: classic WebDriver ends the session when its last window closes. The window closes over
    // BiDi, and the session then ends over HTTP, so that the browser driver cleans up after itself, as for Quit. Later
    // commands go to the browser driver, which answers "invalid session id". It can go once sessions can be ended over
    // BiDi alone.
    // ****************************************************************************************************************
    private async Task EndAfterLastWindowAsync(BiDiSession closed, SessionId? sessionId)
    {
        closed.IsEnding = true;
        if (sessionId is not null)
        {
            await this.EndSessionAsync(sessionId.ToString()).ConfigureAwait(false);
        }

        await this.DisconnectAsync().ConfigureAwait(false);
    }

    private async Task EndSessionAsync(string sessionId)
    {
        try
        {
            await this.httpExecutor.ExecuteAsync(new Command(new SessionId(sessionId), DriverCommand.Quit, null)).ConfigureAwait(false);
        }
        catch (WebDriverException ex)
        {
            _logger.Warn($"A session that could not be used was not ended: {ex.Message}");
        }
    }

    private async Task DisconnectAsync()
    {
        if (this.session is { } connected)
        {
            this.session = null;
            this.runner = null;
            connected.IsEnding = true;
            await connected.DisposeAsync().ConfigureAwait(false);
        }
    }
}
