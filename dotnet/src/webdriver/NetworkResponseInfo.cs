// <copyright file="NetworkResponseInfo.cs" company="Selenium Committers">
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
/// A response as the server sent it, before any handler changed it.
/// </summary>
public sealed class NetworkResponseInfo
{
    private readonly NetworkHeaders headers;

    internal NetworkResponseInfo(string url, int statusCode, string reasonPhrase, NetworkHeaders headers)
    {
        this.Url = url;
        this.StatusCode = statusCode;
        this.ReasonPhrase = reasonPhrase;
        this.headers = headers;
    }

    /// <summary>
    /// Gets the address.
    /// </summary>
    public string Url { get; }

    /// <summary>
    /// Gets the status code.
    /// </summary>
    public int StatusCode { get; }

    /// <summary>
    /// Gets the reason phrase, which some protocols do not have.
    /// </summary>
    public string ReasonPhrase { get; }

    /// <summary>
    /// Gets a copy of the headers.
    /// </summary>
    public NetworkHeaders Headers => new(this.headers);
}
