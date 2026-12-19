// <copyright file="InterceptedRequest.cs" company="Selenium Committers">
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

using System.Text;
using OpenQA.Selenium.BiDi;

namespace OpenQA.Selenium;

/// <summary>
/// A request that is waiting for handlers to run. It starts as the browser made it, with the changes of any handlers
/// that have already run.
/// </summary>
public sealed class InterceptedRequest
{
    private readonly NetworkSettlement settlement = new();
    private string url;
    private string method;
    private byte[]? replacedBody;

    internal InterceptedRequest(NetworkRequestInfo original)
    {
        this.Original = original;
        this.url = original.Url;
        this.method = original.Method;
        this.Headers = original.Headers;
    }

    /// <summary>
    /// Gets the request as the browser made it.
    /// </summary>
    public NetworkRequestInfo Original { get; }

    /// <summary>
    /// Gets or sets the address. The page does not see a change to it.
    /// </summary>
    public string Url
    {
        get => this.url;
        set => this.url = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Gets or sets the HTTP method.
    /// </summary>
    public string Method
    {
        get => this.method;
        set => this.method = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Gets the headers, which can be changed.
    /// </summary>
    public NetworkHeaders Headers { get; }

    /// <summary>
    /// Gets or sets the body. It can only be read if the handler was added with
    /// <see cref="RequestHandlerOptions.CollectBody"/>, or another handler has set it. Otherwise, and if the request has
    /// none, it is <see langword="null"/>.
    /// </summary>
    public byte[]? Body
    {
        get => this.replacedBody ?? this.CollectedBody;
        set => this.replacedBody = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Gets the body that the browser was going to send, even if a handler has replaced it. It is <see langword="null"/>
    /// if the request has none, or the handler was added without <see cref="RequestHandlerOptions.CollectBody"/>.
    /// </summary>
    public byte[]? OriginalBody => this.CollectedBody is null ? null : [.. this.CollectedBody];

    /// <summary>
    /// Gets or sets the body as UTF-8 text. See <see cref="Body"/>.
    /// </summary>
    public string? BodyText
    {
        get => this.Body is null ? null : Encoding.UTF8.GetString(this.Body);
        set => this.Body = value is null ? null : Encoding.UTF8.GetBytes(value);
    }

    internal NetworkSettlement Settlement => this.settlement;

    internal byte[]? CollectedBody { get; set; }

    internal byte[]? ReplacedBody => this.replacedBody;

    internal MockResponse? Response { get; private set; }

    /// <summary>
    /// Fails the request with a network error. No other handler is run.
    /// </summary>
    /// <exception cref="InvalidOperationException">If the request has already been settled.</exception>
    public void Fail()
    {
        this.settlement.Settle(NetworkDisposition.Fail);
    }

    /// <summary>
    /// Answers the request without sending it. No other handler is run.
    /// </summary>
    /// <param name="response">The response to give.</param>
    /// <exception cref="InvalidOperationException">If the request has already been settled.</exception>
    public void Respond(MockResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        this.settlement.Settle(NetworkDisposition.Respond);
        this.Response = response;
    }

    /// <summary>
    /// Sends the request now, with the changes made so far. No other handler is run, which can undo what a shared
    /// handler is there for. A request is sent without this if no handler settles it.
    /// </summary>
    /// <exception cref="InvalidOperationException">If the request has already been settled.</exception>
    public void Submit()
    {
        this.settlement.Settle(NetworkDisposition.Submit);
    }
}
