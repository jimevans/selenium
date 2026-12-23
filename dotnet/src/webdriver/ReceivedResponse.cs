// <copyright file="ReceivedResponse.cs" company="Selenium Committers">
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
/// A response the browser has received, as reported to a handler added with
/// <see cref="INetwork.AddResponseReceivedHandlerAsync(Func{ReceivedResponse, Task}, NetworkMonitorOptions?, CancellationToken)"/>.
/// </summary>
public sealed class ReceivedResponse
{
    internal ReceivedResponse(NetworkRequestInfo request, NetworkResponseInfo response)
    {
        this.Request = request;
        this.Response = response;
    }

    /// <summary>
    /// Gets the address of the response.
    /// </summary>
    public string Url => this.Response.Url;

    /// <summary>
    /// Gets the request the response is for.
    /// </summary>
    public NetworkRequestInfo Request { get; }

    /// <summary>
    /// Gets the response. Its body is not available.
    /// </summary>
    public NetworkResponseInfo Response { get; }
}
