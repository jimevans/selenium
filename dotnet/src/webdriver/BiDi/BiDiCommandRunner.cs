// <copyright file="BiDiCommandRunner.cs" company="Selenium Committers">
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

using System.Diagnostics;
using OpenQA.Selenium.Internal.Logging;
using OpenQA.Selenium.Internal.Telemetry;
using WebDriverBiDi;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Runs the commands of one session, each from start to finish.
/// </summary>
internal sealed class BiDiCommandRunner
{
    private static readonly ILogger _logger = Log.GetLogger<BiDiCommandRunner>();

    /// <summary>
    /// Commands that the classic specification runs without first dealing with an open prompt.
    /// </summary>
    private static readonly HashSet<string> commandsThatIgnorePrompts =
    [
        DriverCommand.Status,
        DriverCommand.GetTimeouts,
        DriverCommand.SetTimeouts,
        DriverCommand.GetCurrentWindowHandle,
        DriverCommand.GetWindowHandles,
        DriverCommand.SwitchToWindow,
        DriverCommand.GetAlertText,
        DriverCommand.SetAlertValue,
        DriverCommand.AcceptAlert,
        DriverCommand.DismissAlert,
    ];

    /// <summary>
    /// Commands that return nothing if a prompt opens while they read something. Classic drivers do the same, and leave
    /// the prompt for the next command to find.
    /// </summary>
    private static readonly HashSet<string> commandsThatPromptsCutShort =
    [
        DriverCommand.GetTitle,
        DriverCommand.GetPageSource,
        DriverCommand.GetElementText,
        DriverCommand.GetElementTagName,
        DriverCommand.GetElementAttribute,
        DriverCommand.GetElementProperty,
        DriverCommand.GetElementValueOfCssProperty,
        DriverCommand.IsElementDisplayed,
    ];

    private readonly BiDiSession session;
    private readonly PageWaiter waiter;
    private readonly HandlerErrors alertErrors;
    private readonly PromptCommands prompts;
    private readonly HttpFallback fallback;
    private readonly Dictionary<string, CommandHandler> handlers = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="BiDiCommandRunner"/> class.
    /// </summary>
    /// <param name="session">The session, which must be connected.</param>
    /// <param name="httpExecutor">The executor that sends commands over HTTP.</param>
    /// <param name="registeredCommands">The names of the commands that were registered with an HTTP end point.</param>
    public BiDiCommandRunner(BiDiSession session, ICommandExecutor httpExecutor, HashSet<string> registeredCommands)
    {
        this.Network = new NetworkTraffic(session);
        this.Script = new ScriptTraffic(session);
        this.session = session;
        this.waiter = new PageWaiter(session);
        this.alertErrors = session.Alerts.Errors;
        ScriptRunner scripts = new(session, this.waiter);
        NavigationSettler settler = new(session, this.waiter, scripts);
        FrameLocator frames = new(session, scripts);
        this.prompts = new PromptCommands(session, this.waiter, settler);
        this.fallback = new HttpFallback(httpExecutor, registeredCommands, this.handlers.Keys, session, frames);

        ICommandGroup[] groups =
        [
            new NavigationCommands(session, this.waiter, scripts),
            new WindowCommands(session, scripts),
            this.prompts,
            new TimeoutCommands(session),
            new ScriptCommands(session, scripts, settler),
            new ElementCommands(session, this.waiter, scripts),
            new InputCommands(session, this.waiter, scripts, settler, frames),
            new CookieCommands(session),
            new CaptureCommands(session, this.waiter, scripts, frames),
            new WebExtensionCommands(session),
            new PermissionCommands(session),
        ];
        foreach (ICommandGroup group in groups)
        {
            group.AddHandlers(this.handlers);
        }

        if (!session.IsFirefox)
        {
            new CdpCommands(session, this.waiter).AddHandlers(this.handlers);
        }
    }

    /// <summary>
    /// Gets everything that deals with network traffic.
    /// </summary>
    public NetworkTraffic Network { get; }

    /// <summary>
    /// Gets everything that deals with the events of scripts in pages.
    /// </summary>
    public ScriptTraffic Script { get; }

    /// <summary>
    /// Tells whether the classic specification runs a command without first dealing with an open prompt.
    /// </summary>
    /// <param name="commandName">The name of the command.</param>
    /// <returns><see langword="true"/> if it does.</returns>
    public static bool IgnoresPrompts(string commandName)
    {
        return commandsThatIgnorePrompts.Contains(commandName);
    }

    /// <summary>
    /// Runs a command, over BiDi if possible.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>The response, which describes an error if there was one.</returns>
    /// <exception cref="WebDriverException">If the connection failed, or a network or alert handler threw an exception.</exception>
    /// <exception cref="NotImplementedException">If neither protocol has the command.</exception>
    public async Task<Response> ExecuteAsync(Command command, CancellationToken cancellationToken)
    {
        this.ThrowHandlerErrors();
        Response response;
        try
        {
            response = await this.ExecuteAsync(command, false, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception) when (this.Network.Errors.HasAny || this.alertErrors.HasAny)
        {
            // If a handler has failed a request, or failed while the command waited for it, that explains whatever
            // went wrong with the command.
            this.ThrowHandlerErrors();
            throw;
        }

        this.ThrowHandlerErrors();
        return response;
    }

    /// <summary>
    /// Runs a command sent by a network handler, which must not wait for a page or for another command.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>The response, which describes an error if there was one.</returns>
    public Task<Response> ExecuteInHandlerAsync(Command command, CancellationToken cancellationToken)
    {
        return this.ExecuteAsync(command, true, cancellationToken);
    }

    private async Task<Response> ExecuteAsync(Command command, bool isInHandler, CancellationToken cancellationToken)
    {
        using Activity? activity = SeleniumActivitySource.Instance.StartActivity(command.Name, ActivityKind.Client);
        try
        {
            Response response = await this.ExecuteCoreAsync(command, isInHandler, cancellationToken).ConfigureAwait(false);
            activity?.SetStatus(response.Status == WebDriverResult.Success ? ActivityStatusCode.Ok : ActivityStatusCode.Error, response.Status.ToString());
            return response;
        }
        catch (Exception ex)
        {
            // Only the type: the message can carry content from the page or the user.
            activity?.SetStatus(ActivityStatusCode.Error, ex.GetType().Name);
            throw;
        }
    }

    private async Task<Response> ExecuteCoreAsync(Command command, bool isInHandler, CancellationToken cancellationToken)
    {
        if (_logger.IsEnabled(LogEventLevel.Debug))
        {
            _logger.Debug($"Executing command over BiDi: [{command.SessionId}]: {command.Name}");
        }

        Response response;
        try
        {
            if (!isInHandler)
            {
                await this.PrepareAsync(command.Name, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                this.prompts.ThrowIfHandledPromptBlocks(command.Name);
            }

            if (!this.fallback.Handles(command) && this.handlers.TryGetValue(command.Name, out CommandHandler? handler))
            {
                object? value = await this.RunHandlerAsync(handler, command, cancellationToken).ConfigureAwait(false);
                if (command.Name == DriverCommand.CancelActions)
                {
                    await this.fallback.ReleaseHttpInputAsync(command, cancellationToken).ConfigureAwait(false);
                }

                if (value is string text)
                {
                    value = text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
                }

                response = new Response(command.SessionId?.ToString(), value, WebDriverResult.Success);
            }
            else if (this.fallback.Handles(command))
            {
                response = await this.ExecuteOverHttpAsync(command, isInHandler, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                throw new NotImplementedException($"The command '{command.Name}' is not supported in a WebDriver BiDi session.");
            }
        }
        catch (BiDiCommandException ex)
        {
            response = CreateErrorResponse(ex);
        }
        catch (WebDriverBiDiErrorResponseException ex)
        {
            response = CreateErrorResponse(Translate(ex));
        }
        catch (WebDriverBiDiTimeoutException ex)
        {
            throw new WebDriverException($"The browser did not answer the '{command.Name}' command in time: {ex.Message}", ex);
        }
        catch (WebDriverBiDiException ex)
        {
            throw new WebDriverException($"The '{command.Name}' command failed because of a problem with the BiDi connection: {ex.Message}", ex);
        }

        if (_logger.IsEnabled(LogEventLevel.Debug))
        {
            _logger.Debug($"Response: {response}");
        }

        return response;
    }

    /// <summary>
    /// Sends a command over HTTP. A prompt can open after the check that comes before every command, and the browser
    /// driver then meets it first, under "ignore", as the session was told. In that case the prompt is dealt with as if
    /// it had been found before the command, and if it is closed, the command is sent once more, as classic drivers do.
    /// </summary>
    private async Task<Response> ExecuteOverHttpAsync(Command command, bool isInHandler, CancellationToken cancellationToken)
    {
        Response response = await this.fallback.ExecuteAsync(command, cancellationToken).ConfigureAwait(false);
        if (isInHandler || IgnoresPrompts(command.Name) || !await this.IsBlockedByPromptAsync(response, cancellationToken).ConfigureAwait(false))
        {
            return response;
        }

        _logger.Debug($"A prompt opened before the browser driver could run {command.Name}");
        await this.prompts.HandleUnexpectedPromptAsync(cancellationToken).ConfigureAwait(false);
        return await this.fallback.ExecuteAsync(command, cancellationToken).ConfigureAwait(false);
    }

    private async Task<bool> IsBlockedByPromptAsync(Response response, CancellationToken cancellationToken)
    {
        // Chromedriver reports an open beforeunload prompt as an invalid argument.
        bool isPromptError = response.Status == WebDriverResult.UnexpectedAlertOpen
            || (response.Value is Dictionary<string, object?> error && error.TryGetValue("message", out object? message) && message is string text && text.Contains("Unexpected dialog type"));
        if (!isPromptError)
        {
            return false;
        }

        // The event that announces the prompt can come after the browser driver's answer.
        return await this.waiter.WaitForStateAsync(() => this.session.State.GetPrompt(this.session.CurrentWindow) is not null, PageWaiter.AnnouncementTimeout, cancellationToken).ConfigureAwait(false);
    }

    private void ThrowHandlerErrors()
    {
        this.Network.Errors.ThrowIfAny();
        this.alertErrors.ThrowIfAny();
    }

    private async Task<object?> RunHandlerAsync(CommandHandler handler, Command command, CancellationToken cancellationToken)
    {
        while (true)
        {
            try
            {
                return await handler(command.Parameters, cancellationToken).ConfigureAwait(false);
            }
            catch (PromptInterruptionException) when (commandsThatPromptsCutShort.Contains(command.Name))
            {
                return null;
            }
            catch (PromptInterruptionException)
            {
                // The page can open a prompt at any time, such as from a timer. Nothing has been done yet that the
                // user asked for, so treat the prompt as if it had been found before the command began. Classic drivers
                // do not agree on what to do here, and some report success without a result.
                await this.prompts.HandleUnexpectedPromptAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static Response CreateErrorResponse(BiDiCommandException error)
    {
        Dictionary<string, object?> value = new()
        {
            ["error"] = error.Error,
            ["message"] = error.Message,
            ["stacktrace"] = string.Empty,
        };

        if (error.ScriptFrames is not null)
        {
            // ErrorResponse reads a list of frames here, as the wire protocol before W3C sent them.
            value["stacktrace"] = error.ScriptFrames.ToArray<object?>();
        }

        if (error.PromptText is not null)
        {
            value["data"] = new Dictionary<string, object?> { ["text"] = error.PromptText };
        }

        return new Response(null, value, WebDriverError.ResultFromError(error.Error));
    }

    private static BiDiCommandException Translate(WebDriverBiDiErrorResponseException error)
    {
        string code = error.ProtocolErrorType switch
        {
            "no such node" => WebDriverError.StaleElementReference,

            // Classic calls a window or frame that has gone "no such window". "No such frame" is for a failed switch.
            "no such frame" => WebDriverError.NoSuchWindow,
            "unable to set file input" => WebDriverError.InvalidArgument,
            "no such client window" => WebDriverError.NoSuchWindow,
            string other => other,
        };

        return new BiDiCommandException(code, error.ProtocolErrorMessage);
    }

    /// <summary>
    /// Deals with whatever the last command, or the page itself, has left unfinished.
    /// </summary>
    private async Task PrepareAsync(string commandName, CancellationToken cancellationToken)
    {
        if (commandsThatIgnorePrompts.Contains(commandName))
        {
            return;
        }

        await this.prompts.HandleUnexpectedPromptAsync(cancellationToken).ConfigureAwait(false);
        if (!HttpFallback.IsIndependentOfPage(commandName) && !this.fallback.UsesChromeContext)
        {
            while (await this.prompts.SettleAfterHandlerAsync(cancellationToken).ConfigureAwait(false))
            {
                await this.prompts.HandleUnexpectedPromptAsync(cancellationToken).ConfigureAwait(false);
            }

            await this.waiter.WaitForPageAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
