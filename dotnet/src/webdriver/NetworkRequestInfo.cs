// <copyright file="NetworkRequestInfo.cs" company="Selenium Committers">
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
/// A request as the browser made it, before any handler changed it.
/// </summary>
public sealed class NetworkRequestInfo
{
    private readonly NetworkHeaders headers;

    internal NetworkRequestInfo(string id, string url, string method, NetworkHeaders headers, string? windowHandle, string? userContext)
    {
        this.Id = id;
        this.Url = url;
        this.Method = method;
        this.headers = headers;
        this.WindowHandle = windowHandle;
        this.UserContext = userContext;
    }

    /// <summary>
    /// Gets the ID of the request. Requests that a redirect leads to have the same one.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the address.
    /// </summary>
    public string Url { get; }

    /// <summary>
    /// Gets the HTTP method.
    /// </summary>
    public string Method { get; }

    /// <summary>
    /// Gets a copy of the headers.
    /// </summary>
    public NetworkHeaders Headers => new(this.headers);

    /// <summary>
    /// Gets the handle of the window that made the request, or <see langword="null"/> if it was something else, such as
    /// a service worker.
    /// </summary>
    public string? WindowHandle { get; }

    /// <summary>
    /// Gets the ID of the user context that the request belongs to, if the browser says.
    /// </summary>
    public string? UserContext { get; }
}
