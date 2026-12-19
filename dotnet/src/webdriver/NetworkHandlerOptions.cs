// <copyright file="NetworkHandlerOptions.cs" company="Selenium Committers">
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
/// Chooses what a network handler is run for. By default that is everything in the session, in every window.
/// </summary>
public class NetworkHandlerOptions
{
    /// <summary>
    /// Gets the addresses to handle. Any of them can match. If there are none, every address matches.
    /// </summary>
    public IList<UrlPattern> UrlPatterns { get; } = [];

    /// <summary>
    /// Gets or sets the handle of the only window to handle. It cannot be combined with <see cref="UserContext"/>.
    /// </summary>
    public string? WindowHandle { get; set; }

    /// <summary>
    /// Gets or sets the ID of the only user context to handle, with all its windows. It cannot be combined with
    /// <see cref="WindowHandle"/>.
    /// </summary>
    public string? UserContext { get; set; }
}
