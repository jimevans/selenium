// <copyright file="PinOptions.cs" company="Selenium Committers">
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
/// Chooses how <see cref="IScript.PinAsync(string, PinOptions?, CancellationToken)"/> keeps a script on pages.
/// </summary>
public class PinOptions
{
    /// <summary>
    /// Gets or sets the handle of the only window whose pages keep the script. By default every window does,
    /// including those opened later.
    /// </summary>
    public string? WindowHandle { get; set; }

    /// <summary>
    /// Gets or sets the name of the sandbox to keep the script in. By default the page itself keeps it.
    /// </summary>
    public string? Sandbox { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a script that declares no parameters is called when each page loads.
    /// The default is <see langword="true"/>. A script that declares parameters is never called on load.
    /// </summary>
    public bool RunOnLoad { get; set; } = true;
}
