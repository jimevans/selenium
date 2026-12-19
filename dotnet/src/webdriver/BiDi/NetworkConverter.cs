// <copyright file="NetworkConverter.cs" company="Selenium Committers">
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

using WebDriverBiDi.Network;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Converts network data between the types of Selenium and those of BiDi.
/// </summary>
internal static class NetworkConverter
{
    private static readonly string[] bodyHeaders = ["Content-Encoding", "Content-Length", "Transfer-Encoding"];

    /// <summary>
    /// Reads the request that an event is about.
    /// </summary>
    /// <param name="networkEvent">The event.</param>
    /// <param name="state">What is known about windows and frames.</param>
    /// <returns>The request.</returns>
    public static NetworkRequestInfo ReadRequest(BaseNetworkEventArgs networkEvent, BrowserState state)
    {
        RequestData request = networkEvent.Request;
        string? window = networkEvent.BrowsingContextId is null ? null : state.GetWindowId(networkEvent.BrowsingContextId);
        return new NetworkRequestInfo(request.RequestId, request.Url, request.Method, ReadHeaders(request.Headers), window, networkEvent.UserContextId);
    }

    /// <summary>
    /// Reads a response.
    /// </summary>
    /// <param name="response">The response.</param>
    /// <returns>The response.</returns>
    public static NetworkResponseInfo ReadResponse(ResponseData response)
    {
        return new NetworkResponseInfo(response.Url, (int)response.Status, response.StatusText, ReadHeaders(response.Headers));
    }

    /// <summary>
    /// Creates the headers to send with a body that replaces another.
    /// </summary>
    /// <param name="headers">The headers.</param>
    /// <param name="body">The body.</param>
    /// <returns>The headers, with those that describe the body put right.</returns>
    public static List<Header> CreateHeadersForBody(NetworkHeaders headers, byte[] body)
    {
        NetworkHeaders corrected = new(headers);
        foreach (string name in bodyHeaders)
        {
            corrected.Remove(name);
        }

        corrected.Add("Content-Length", body.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return CreateHeaders(corrected);
    }

    /// <summary>
    /// Creates the headers to send if a handler has changed them.
    /// </summary>
    /// <param name="headers">The headers now.</param>
    /// <param name="original">The headers before any handler was run.</param>
    /// <returns>All of the headers, because BiDi replaces the whole list, or <see langword="null"/> if none has changed.</returns>
    public static List<Header>? CreateHeadersIfChanged(NetworkHeaders headers, NetworkHeaders original)
    {
        return headers.SequenceEqual(original) ? null : CreateHeaders(headers);
    }

    /// <summary>
    /// Converts a pattern.
    /// </summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The pattern, for BiDi.</returns>
    public static WebDriverBiDi.Network.UrlPattern CreateUrlPattern(UrlPattern pattern)
    {
        if (pattern.Url is not null)
        {
            return new UrlPatternString(pattern.Url);
        }

        return new UrlPatternPattern
        {
            Protocol = pattern.Protocol,
            HostName = pattern.HostName,
            Port = pattern.Port,
            PathName = pattern.PathName,
            Search = pattern.Search,
        };
    }

    private static List<Header> CreateHeaders(NetworkHeaders headers)
    {
        return headers.Select(header => new Header(header.Key, header.Value)).ToList();
    }

    private static NetworkHeaders ReadHeaders(IEnumerable<ReadOnlyHeader> headers)
    {
        NetworkHeaders result = [];
        foreach (ReadOnlyHeader header in headers)
        {
            BytesValue value = header.Value;
            result.Add(header.Name, value.Type == BytesValueType.String ? value.Value : System.Text.Encoding.UTF8.GetString(value.ValueAsByteArray));
        }

        return result;
    }
}
