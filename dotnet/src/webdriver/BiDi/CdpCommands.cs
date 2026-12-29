// <copyright file="CdpCommands.cs" company="Selenium Committers">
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

using System.Collections.Concurrent;
using System.Text.Json;
using OpenQA.Selenium.Internal;
using WebDriverBiDi;
using WebDriverBiDi.Chromium.Cdp;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The command that runs a Chrome DevTools Protocol (CDP) command, which only Chromium-based browsers have.
/// </summary>
internal sealed class CdpCommands : ICommandGroup
{
    /// <summary>
    /// The command, under the name the drivers of Chromium-based browsers register it with.
    /// </summary>
    public const string ExecuteCommand = "executeCdpCommand";

    private readonly BiDiSession session;
    private readonly PageWaiter waiter;
    private readonly CdpModule cdp;

    // The CDP session of each window that has needed one. What a CDP command sets lasts as long as its session.
    private readonly ConcurrentDictionary<string, string> cdpSessions = new();

    public CdpCommands(BiDiSession session, PageWaiter waiter)
    {
        this.session = session;
        this.waiter = waiter;
        this.cdp = session.Connection.GetModule<CdpModule>(CdpModule.CdpModuleName);
    }

    /// <inheritdoc/>
    public void AddHandlers(Dictionary<string, CommandHandler> handlers)
    {
        handlers[ExecuteCommand] = this.ExecuteAsync;
    }

    private async Task<object?> ExecuteAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        // As in chromedriver, commands go to the window, even if a frame in it is current.
        this.session.EnsureWindow();
        if (parameters["params"] is not Dictionary<string, object?> cdpParameters)
        {
            throw new BiDiCommandException(WebDriverError.InvalidArgument, "invalid argument: params not passed");
        }

        string cdpSession = await this.GetCdpSessionAsync(this.session.CurrentWindow, cancellationToken).ConfigureAwait(false);
        SendCommandCommandParameters command = new((string)parameters["cmd"]!) { SessionId = cdpSession };

        // Writing the parameters as classic commands do accepts every type that those accept.
        string json = new Command(null, ExecuteCommand, cdpParameters).ParametersAsJsonString;
        foreach (KeyValuePair<string, object?> parameter in new Command(ExecuteCommand, json).Parameters)
        {
            command.CdpParameters[parameter.Key] = WriteValue(parameter.Value);
        }

        try
        {
            Task<SendCommandCommandResult> call = this.cdp.SendCommandAsync(command, null, cancellationToken);
            if (!await this.waiter.FinishesBeforePromptAsync(call, this.session.CommandTimeout, WebDriverError.Timeout, cancellationToken).ConfigureAwait(false))
            {
                // The command opened a prompt, which is left for the user. Chromedriver returns nothing then too.
                return null;
            }

            return ReadResult((await call.ConfigureAwait(false)).ResultJson);
        }
        catch (WebDriverBiDiErrorResponseException ex)
        {
            throw Translate(ex.ProtocolErrorMessage);
        }
    }

    /// <summary>
    /// Gets a CDP session with a window that nothing else uses. The one that the browser offers over BiDi is the one its
    /// own BiDi code depends on: disabling a domain there, such as Network, stops events that this session needs.
    /// </summary>
    private async Task<string> GetCdpSessionAsync(string window, CancellationToken cancellationToken)
    {
        if (this.cdpSessions.TryGetValue(window, out string? known))
        {
            return known;
        }

        GetSessionCommandResult shared = await this.cdp.GetSessionAsync(new GetSessionCommandParameters(window), null, cancellationToken).ConfigureAwait(false);
        SendCommandCommandParameters query = new("Target.getTargetInfo") { SessionId = shared.SessionId };
        SendCommandCommandResult target = await this.cdp.SendCommandAsync(query, null, cancellationToken).ConfigureAwait(false);

        // Without a session of its own, the command goes to the browser, which is what can attach to a window.
        SendCommandCommandParameters attachment = new("Target.attachToTarget");
        attachment.CdpParameters["targetId"] = ((IReadOnlyDictionary<string, object?>)target.Result["targetInfo"]!)["targetId"];
        attachment.CdpParameters["flatten"] = true;
        SendCommandCommandResult attached = await this.cdp.SendCommandAsync(attachment, null, cancellationToken).ConfigureAwait(false);
        return this.cdpSessions.GetOrAdd(window, (string)attached.Result["sessionId"]!);
    }

    /// <summary>
    /// Copies a value into types that the library can write in a native application, where arrays are not among them.
    /// </summary>
    private static object? WriteValue(object? value)
    {
        return value switch
        {
            Dictionary<string, object?> properties => properties.ToDictionary(property => property.Key, property => WriteValue(property.Value)),
            object?[] items => items.Select(WriteValue).ToList(),
            _ => value,
        };
    }

    /// <summary>
    /// Reads a result in the same way as the responses to classic commands, so that it has the same types.
    /// </summary>
    private static object? ReadResult(ReadOnlyMemory<byte> json)
    {
        // The library has already limited the depth. The usual limit of 64 is too low for a whole document, which
        // DOM.getDocument returns with two levels of JSON for each level of elements.
        Utf8JsonReader reader = new(json.Span, new JsonReaderOptions { MaxDepth = int.MaxValue });
        reader.Read();
        return new ResponseValueJsonConverter().Read(ref reader, typeof(object), ResponseJsonSerializerContext.Default.Options);
    }

    /// <summary>
    /// Finds the classic error for a CDP error. Chromedriver goes by the error's code, which BiDi leaves out, so its
    /// message is the only clue.
    /// </summary>
    private static BiDiCommandException Translate(string? message)
    {
        string text = message ?? string.Empty;
        string error = WebDriverError.UnknownError;
        if (text.EndsWith("' wasn't found", StringComparison.Ordinal))
        {
            error = WebDriverError.UnknownCommand;
        }
        else if (text.StartsWith("Invalid ", StringComparison.Ordinal) || text == "Cannot navigate to invalid URL")
        {
            error = WebDriverError.InvalidArgument;
        }
        else if (text.StartsWith("No target with given id", StringComparison.Ordinal))
        {
            error = WebDriverError.NoSuchWindow;
        }

        return new BiDiCommandException(error, $"{error}: {text}");
    }
}
