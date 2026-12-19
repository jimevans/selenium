// <copyright file="NetworkHeaders.cs" company="Selenium Committers">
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

using System.Collections;

namespace OpenQA.Selenium;

/// <summary>
/// The headers of a request or response. Names are compared without regard to case, and can appear more than once.
/// </summary>
public sealed class NetworkHeaders : IEnumerable<KeyValuePair<string, string>>
{
    private readonly List<KeyValuePair<string, string>> headers = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="NetworkHeaders"/> class with no headers.
    /// </summary>
    public NetworkHeaders()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="NetworkHeaders"/> class with copies of other headers.
    /// </summary>
    /// <param name="headers">The headers to copy.</param>
    public NetworkHeaders(IEnumerable<KeyValuePair<string, string>> headers)
    {
        this.headers.AddRange(headers);
    }

    /// <summary>
    /// Gets or sets the value of a header. Several values are joined with commas. Setting one replaces them all, and
    /// setting <see langword="null"/> removes the header.
    /// </summary>
    /// <param name="name">The name of the header.</param>
    /// <returns>The value, or <see langword="null"/> if there is no such header.</returns>
    public string? this[string name]
    {
        get
        {
            IReadOnlyList<string> values = this.GetValues(name);
            return values.Count > 0 ? string.Join(", ", values) : null;
        }

        set
        {
            this.Remove(name);
            if (value is not null)
            {
                this.Add(name, value);
            }
        }
    }

    /// <summary>
    /// Adds a header, keeping any others with the same name.
    /// </summary>
    /// <param name="name">The name of the header.</param>
    /// <param name="value">The value of the header.</param>
    public void Add(string name, string value)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(value);
        this.headers.Add(new KeyValuePair<string, string>(name, value));
    }

    /// <summary>
    /// Removes every header with a name.
    /// </summary>
    /// <param name="name">The name of the headers.</param>
    /// <returns><see langword="true"/> if there were any.</returns>
    public bool Remove(string name)
    {
        return this.headers.RemoveAll(header => string.Equals(header.Key, name, StringComparison.OrdinalIgnoreCase)) > 0;
    }

    /// <summary>
    /// Gets a value indicating whether there is a header with a name.
    /// </summary>
    /// <param name="name">The name of the header.</param>
    /// <returns><see langword="true"/> if there is.</returns>
    public bool Contains(string name)
    {
        return this.GetValues(name).Count > 0;
    }

    /// <summary>
    /// Gets the value of each header with a name.
    /// </summary>
    /// <param name="name">The name of the headers.</param>
    /// <returns>The values, in order.</returns>
    public IReadOnlyList<string> GetValues(string name)
    {
        return this.headers.Where(header => string.Equals(header.Key, name, StringComparison.OrdinalIgnoreCase)).Select(header => header.Value).ToList();
    }

    /// <inheritdoc/>
    public IEnumerator<KeyValuePair<string, string>> GetEnumerator()
    {
        return this.headers.GetEnumerator();
    }

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator()
    {
        return this.GetEnumerator();
    }
}
