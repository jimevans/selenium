// <copyright file="InterceptedResponse.cs" company="Selenium Committers">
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
/// A response that is waiting for handlers to run. It starts as the server sent it, with the changes of any handlers
/// that have already run.
/// </summary>
public sealed class InterceptedResponse
{
    private readonly NetworkSettlement settlement = new();
    private byte[]? body;
    private int statusCode;

    internal InterceptedResponse(NetworkRequestInfo request, NetworkResponseInfo original)
    {
        this.Request = request;
        this.Original = original;
        this.StatusCode = original.StatusCode;
        this.ReasonPhrase = original.ReasonPhrase;
        this.Headers = original.Headers;
    }

    /// <summary>
    /// Gets the request that this is the response to.
    /// </summary>
    public NetworkRequestInfo Request { get; }

    /// <summary>
    /// Gets the response as the server sent it.
    /// </summary>
    public NetworkResponseInfo Original { get; }

    /// <summary>
    /// Gets the address.
    /// </summary>
    public string Url => this.Original.Url;

    /// <summary>
    /// Gets or sets the status code.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">If the value is negative.</exception>
    public int StatusCode
    {
        get => this.statusCode;
        set => this.statusCode = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value), value, "A status code cannot be negative.");
    }

    /// <summary>
    /// Gets or sets the reason phrase.
    /// </summary>
    public string ReasonPhrase { get; set; }

    /// <summary>
    /// Gets the headers, which can be changed.
    /// </summary>
    public NetworkHeaders Headers { get; }

    /// <summary>
    /// Gets or sets the body that replaces the one from the server, which cannot be read. It is <see langword="null"/>
    /// until a handler sets it.
    /// </summary>
    /// <remarks>
    /// Firefox 162 cannot replace the body of a response, so the request fails there. To give a different body, answer
    /// the request instead, with <see cref="InterceptedRequest.Respond"/>.
    /// </remarks>
    public byte[]? Body
    {
        get => this.body;
        set => this.body = value ?? throw new ArgumentNullException(nameof(value));
    }

    /// <summary>
    /// Gets or sets the body as UTF-8 text. See <see cref="Body"/>.
    /// </summary>
    public string? BodyText
    {
        get => this.Body is null ? null : Encoding.UTF8.GetString(this.Body);
        set => this.Body = value is null ? null : Encoding.UTF8.GetBytes(value);
    }

    internal NetworkSettlement Settlement => this.settlement;

    /// <summary>
    /// Fails the request with a network error, as if there had been no response. No other handler is run.
    /// </summary>
    /// <exception cref="InvalidOperationException">If the response has already been settled.</exception>
    public void Fail()
    {
        this.settlement.Settle(NetworkDisposition.Fail);
    }

    /// <summary>
    /// Passes the response on now, with the changes made so far. No other handler is run, which can undo what a shared
    /// handler is there for. A response is passed on without this if no handler settles it.
    /// </summary>
    /// <exception cref="InvalidOperationException">If the response has already been settled.</exception>
    public void Submit()
    {
        this.settlement.Settle(NetworkDisposition.Submit);
    }
}
