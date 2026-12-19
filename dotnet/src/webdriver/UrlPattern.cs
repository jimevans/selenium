// <copyright file="UrlPattern.cs" company="Selenium Committers">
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

using System.Text.RegularExpressions;

namespace OpenQA.Selenium;

/// <summary>
/// Describes the addresses that a network handler is run for. The browser does the matching.
/// </summary>
/// <remarks>
/// A pattern is either a whole address or some of its components. A component that is not set matches anything. There
/// are no wildcards; for finer choices, use a condition inside the handler.
/// </remarks>
public sealed class UrlPattern
{
    private static readonly Regex schemeExpression = new("^[A-Za-z][A-Za-z0-9+.-]*:", RegexOptions.CultureInvariant);
    private static readonly Regex protocolExpression = new("^[A-Za-z0-9+.-]+\\z", RegexOptions.CultureInvariant);
    private static readonly Regex hostNameExpression = new("^(\\[[^\\]/?#]+\\]|[^:/?#]+)\\z", RegexOptions.CultureInvariant);
    private static readonly Regex portExpression = new("^[0-9]+\\z", RegexOptions.CultureInvariant);
    private static readonly Regex pathNameExpression = new("^[^?#]*\\z", RegexOptions.CultureInvariant);
    private static readonly Regex searchExpression = new("^[^#]*\\z", RegexOptions.CultureInvariant);

    private readonly string? protocol;
    private readonly string? hostName;
    private readonly string? port;
    private readonly string? pathName;
    private readonly string? search;

    /// <summary>
    /// Initializes a new instance of the <see cref="UrlPattern"/> class that matches by component.
    /// </summary>
    public UrlPattern()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UrlPattern"/> class that matches one address.
    /// </summary>
    /// <param name="url">The address.</param>
    /// <exception cref="ArgumentNullException">If <paramref name="url"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">If <paramref name="url"/> is not an absolute address.</exception>
    public UrlPattern(string url)
    {
        ArgumentNullException.ThrowIfNull(url);
        if (!schemeExpression.IsMatch(url))
        {
            throw new ArgumentException($"'{url}' is not an absolute URL", nameof(url));
        }

        this.Url = url;
    }

    /// <summary>
    /// Gets the whole address, or <see langword="null"/> if this matches by component.
    /// </summary>
    public string? Url { get; }

    /// <summary>
    /// Gets the protocol, such as "https".
    /// </summary>
    /// <exception cref="ArgumentException">If the value is empty, or has characters that a protocol cannot have.</exception>
    public string? Protocol
    {
        get => this.protocol;
        init => this.protocol = Check(value, protocolExpression, nameof(this.Protocol));
    }

    /// <summary>
    /// Gets the host name.
    /// </summary>
    /// <exception cref="ArgumentException">If the value is empty, or has characters that a host name cannot have.</exception>
    public string? HostName
    {
        get => this.hostName;
        init => this.hostName = Check(value, hostNameExpression, nameof(this.HostName));
    }

    /// <summary>
    /// Gets the port.
    /// </summary>
    /// <exception cref="ArgumentException">If the value is not a number.</exception>
    public string? Port
    {
        get => this.port;
        init => this.port = Check(value, portExpression, nameof(this.Port));
    }

    /// <summary>
    /// Gets the path.
    /// </summary>
    /// <exception cref="ArgumentException">If the value has a query string or fragment.</exception>
    public string? PathName
    {
        get => this.pathName;
        init => this.pathName = Check(value, pathNameExpression, nameof(this.PathName));
    }

    /// <summary>
    /// Gets the query string.
    /// </summary>
    /// <exception cref="ArgumentException">If the value has a fragment.</exception>
    public string? Search
    {
        get => this.search;
        init => this.search = Check(value, searchExpression, nameof(this.Search));
    }

    /// <summary>
    /// Creates a pattern that matches one address.
    /// </summary>
    /// <param name="url">The address.</param>
    public static implicit operator UrlPattern(string url)
    {
        return new UrlPattern(url);
    }

    /// <summary>
    /// Creates a pattern that matches one address.
    /// </summary>
    /// <param name="url">The address.</param>
    public static implicit operator UrlPattern(Uri url)
    {
        ArgumentNullException.ThrowIfNull(url);
        return new UrlPattern(url.IsAbsoluteUri ? url.AbsoluteUri : url.OriginalString);
    }

    private static string? Check(string? value, Regex expression, string component)
    {
        if (value is not null && !expression.IsMatch(value))
        {
            throw new ArgumentException($"'{value}' is not valid as the {component} of a URL pattern", component);
        }

        return value;
    }
}
