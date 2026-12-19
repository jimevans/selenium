// <copyright file="MockResponse.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium;

/// <summary>
/// A response to give instead of sending a request.
/// </summary>
public sealed class MockResponse
{
    private int statusCode = 200;

    /// <summary>
    /// Gets or sets the status code. The default is 200.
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
    public string? ReasonPhrase { get; set; }

    /// <summary>
    /// Gets the headers. The length of the body is added to them.
    /// </summary>
    public NetworkHeaders Headers { get; } = [];

    /// <summary>
    /// Gets or sets the body.
    /// </summary>
    public byte[]? Body { get; set; }

    /// <summary>
    /// Gets or sets the body as UTF-8 text.
    /// </summary>
    public string? BodyText
    {
        get => this.Body is null ? null : Encoding.UTF8.GetString(this.Body);
        set => this.Body = value is null ? null : Encoding.UTF8.GetBytes(value);
    }
}
