// <copyright file="FakeRemoteEnd.cs" company="Selenium Committers">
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
using System.IO;
using System.Linq;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace OpenQA.Selenium.Tests.BiDi;

/// <summary>
/// Stands in for a browser and its driver, so that tests can see what is sent to them and choose what comes back.
/// </summary>
/// <remarks>
/// It accepts sessions over HTTP and BiDi commands over a WebSocket, both on this computer. A command that a test has
/// not set an answer for succeeds. Tests that need real browser behavior belong with the browser tests.
/// </remarks>
public sealed class FakeRemoteEnd : IAsyncDisposable
{
    /// <summary>
    /// The ID of the only window.
    /// </summary>
    public const string Window = "window-1";

    private readonly ConcurrentQueue<HttpCall> httpCalls = new();
    private readonly ConcurrentQueue<BiDiCall> biDiCalls = new();
    private readonly ConcurrentDictionary<string, Func<JsonObject, Task<JsonNode>>> answers = new();
    private readonly SemaphoreSlim sendLock = new(1, 1);
    private WebApplication app;
    private WebSocket socket;
    private int sessionCount;

    private FakeRemoteEnd()
    {
        this.Answer("session.subscribe", new JsonObject { ["subscription"] = "1" });
        this.Answer("script.addPreloadScript", new JsonObject { ["script"] = "1" });
        this.Answer("browsingContext.getTree", new JsonObject { ["contexts"] = new JsonArray(CreateContext()) });
        this.Answer("browsingContext.navigate", new JsonObject { ["navigation"] = "1", ["url"] = "about:blank" });
        this.Answer("script.getRealms", new JsonObject { ["realms"] = new JsonArray(new JsonObject { ["realm"] = "realm-1", ["origin"] = "null", ["type"] = "window", ["context"] = Window }) });
        this.AnswerScripts(null);
    }

    /// <summary>
    /// Gets the address for classic commands.
    /// </summary>
    public Uri Address { get; private set; }

    /// <summary>
    /// Gets or sets a value indicating whether new sessions have a BiDi connection.
    /// </summary>
    public bool OffersBiDi { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the BiDi connection can be opened.
    /// </summary>
    public bool AcceptsConnections { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether ending a session drops its BiDi connection, as real browsers do.
    /// </summary>
    public bool ClosesConnectionOnQuit { get; set; }

    /// <summary>
    /// Gets or sets the browser that new sessions report.
    /// </summary>
    public string BrowserName { get; set; } = "chrome";

    /// <summary>
    /// Gets the values that classic commands return, by the end of their path. Others return null.
    /// </summary>
    public ConcurrentDictionary<string, JsonNode> HttpValues { get; } = new();

    /// <summary>
    /// Gets the answers to HTTP requests whose path ends with a key, for answers that change or that send events
    /// first. They take precedence over <see cref="HttpValues"/>.
    /// </summary>
    public ConcurrentDictionary<string, Func<Task<JsonNode>>> HttpAnswers { get; } = new();

    /// <summary>
    /// Gets or sets the page load strategy that new sessions report.
    /// </summary>
    public string PageLoadStrategy { get; set; } = "normal";

    /// <summary>
    /// Gets the classic commands received so far.
    /// </summary>
    public IReadOnlyList<HttpCall> HttpCalls => this.httpCalls.ToArray();

    /// <summary>
    /// Gets the BiDi commands received so far.
    /// </summary>
    public IReadOnlyList<BiDiCall> BiDiCalls => this.biDiCalls.ToArray();

    /// <summary>
    /// Gets the New Session commands received so far.
    /// </summary>
    public IReadOnlyList<HttpCall> NewSessions => this.httpCalls.Where(call => call.Method == "POST" && call.Path == "/session").ToArray();

    /// <summary>
    /// Starts a remote end.
    /// </summary>
    public static async Task<FakeRemoteEnd> StartAsync()
    {
        FakeRemoteEnd remoteEnd = new();
        WebApplicationBuilder builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        remoteEnd.app = builder.Build();
        remoteEnd.app.UseWebSockets();
        remoteEnd.app.Run(remoteEnd.HandleRequestAsync);
        await remoteEnd.app.StartAsync();
        remoteEnd.Address = new Uri(remoteEnd.app.Urls.First());
        return remoteEnd;
    }

    /// <summary>
    /// Creates the answer to a script.
    /// </summary>
    /// <param name="json">What the script returns, as JSON, or a message if it fails.</param>
    /// <param name="status">The error that the script reports, or "ok".</param>
    public static JsonObject CreateScriptResult(string json, string status = "ok")
    {
        return new JsonObject
        {
            ["type"] = "success",
            ["realm"] = "realm-1",
            ["result"] = new JsonObject
            {
                ["type"] = "array",
                ["value"] = new JsonArray(
                    new JsonObject { ["type"] = "string", ["value"] = status },
                    new JsonObject { ["type"] = "boolean", ["value"] = false },
                    new JsonObject { ["type"] = "string", ["value"] = json }),
            },
        };
    }

    /// <summary>
    /// Sets the answer to a BiDi command.
    /// </summary>
    public void Answer(string method, JsonObject result)
    {
        this.Answer(method, _ => Task.FromResult<JsonNode>(result.DeepClone()));
    }

    /// <summary>
    /// Sets how to answer a BiDi command. Commands received while an answer is pending are still handled.
    /// </summary>
    public void Answer(string method, Func<JsonObject, Task<JsonNode>> answer)
    {
        this.answers[method] = answer;
    }

    /// <summary>
    /// Sets what every script returns.
    /// </summary>
    public void AnswerScripts(JsonNode value)
    {
        string json = value?.ToJsonString() ?? "null";
        this.Answer("script.callFunction", _ => Task.FromResult<JsonNode>(CreateScriptResult(json)));
    }

    /// <summary>
    /// Sends a BiDi event.
    /// </summary>
    public Task SendEventAsync(string method, JsonObject parameters)
    {
        return this.SendAsync(new JsonObject { ["type"] = "event", ["method"] = method, ["params"] = parameters });
    }

    /// <summary>
    /// Sends an event about a navigation in the window.
    /// </summary>
    public Task SendNavigationEventAsync(string name, string navigationId, string url = "about:blank")
    {
        return this.SendEventAsync("browsingContext." + name, new JsonObject { ["context"] = Window, ["navigation"] = navigationId, ["timestamp"] = 1, ["url"] = url });
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        this.socket?.Abort();
        await this.app.DisposeAsync();
    }

    private static JsonObject CreateContext()
    {
        return new JsonObject
        {
            ["context"] = Window,
            ["url"] = "about:blank",
            ["userContext"] = "default",
            ["clientWindow"] = "client-1",
            ["originalOpener"] = null,
            ["children"] = new JsonArray(),
            ["parent"] = null,
        };
    }

    private async Task HandleRequestAsync(HttpContext context)
    {
        if (context.WebSockets.IsWebSocketRequest)
        {
            if (!this.AcceptsConnections)
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return;
            }

            this.socket = await context.WebSockets.AcceptWebSocketAsync();
            await this.ReceiveAsync(context.RequestAborted);
            return;
        }

        using StreamReader reader = new(context.Request.Body);
        string body = await reader.ReadToEndAsync();
        this.httpCalls.Enqueue(new HttpCall(context.Request.Method, context.Request.Path, body.Length > 0 ? JsonNode.Parse(body) : null, context.Request.Headers.ToDictionary(header => header.Key, header => header.Value.ToString(), StringComparer.OrdinalIgnoreCase)));

        JsonNode value = null;
        if (context.Request.Method == "POST" && context.Request.Path == "/session")
        {
            JsonObject capabilities = new() { ["browserName"] = this.BrowserName, ["unhandledPromptBehavior"] = "ignore", ["pageLoadStrategy"] = this.PageLoadStrategy };
            if (this.OffersBiDi)
            {
                capabilities["webSocketUrl"] = $"ws://{context.Request.Host}/bidi";
            }

            value = new JsonObject { ["sessionId"] = $"session-{Interlocked.Increment(ref this.sessionCount)}", ["capabilities"] = capabilities };
        }

        foreach (KeyValuePair<string, JsonNode> entry in this.HttpValues)
        {
            if (context.Request.Path.Value.EndsWith(entry.Key, StringComparison.Ordinal))
            {
                value = entry.Value?.DeepClone();
            }
        }

        foreach (KeyValuePair<string, Func<Task<JsonNode>>> entry in this.HttpAnswers)
        {
            if (context.Request.Path.Value.EndsWith(entry.Key, StringComparison.Ordinal))
            {
                value = await entry.Value();
            }
        }

        if (context.Request.Method == "DELETE" && this.ClosesConnectionOnQuit)
        {
            this.socket?.Abort();
        }

        // A value that describes an error gets the status that the W3C specification gives it.
        if (value is JsonObject answer && answer["error"] is JsonValue error)
        {
            context.Response.StatusCode = (string)error == "invalid session id" ? 404 : 500;
        }

        context.Response.ContentType = "application/json; charset=utf-8";
        await context.Response.WriteAsync(new JsonObject { ["value"] = value }.ToJsonString());
    }

    private async Task ReceiveAsync(CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[64 * 1024];
        while (this.socket.State == WebSocketState.Open)
        {
            using MemoryStream message = new();
            WebSocketReceiveResult received;
            do
            {
                try
                {
                    received = await this.socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                }
                catch (Exception ex) when (ex is WebSocketException or OperationCanceledException)
                {
                    return;
                }

                message.Write(buffer, 0, received.Count);
            }
            while (!received.EndOfMessage);

            if (received.MessageType == WebSocketMessageType.Close)
            {
                await this.socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, null, cancellationToken);
                return;
            }

            JsonObject command = (JsonObject)JsonNode.Parse(Encoding.UTF8.GetString(message.ToArray()));
            BiDiCall call = new((string)command["method"], (JsonObject)command["params"]);
            this.biDiCalls.Enqueue(call);
            _ = this.AnswerAsync((long)command["id"], call);
        }
    }

    private async Task AnswerAsync(long id, BiDiCall call)
    {
        JsonObject response = new() { ["id"] = id };
        try
        {
            JsonNode result = this.answers.TryGetValue(call.Method, out Func<JsonObject, Task<JsonNode>> answer) ? await answer(call.Parameters) : new JsonObject();
            response["type"] = "success";
            response["result"] = result;
        }
        catch (BiDiErrorException ex)
        {
            response["type"] = "error";
            response["error"] = ex.Code;
            response["message"] = ex.Message;
        }

        await this.SendAsync(response);
    }

    private async Task SendAsync(JsonObject message)
    {
        await this.sendLock.WaitAsync();
        try
        {
            await this.socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(message.ToJsonString())), WebSocketMessageType.Text, true, CancellationToken.None);
        }
        finally
        {
            this.sendLock.Release();
        }
    }
}
