// <copyright file="FirefoxWebExtensionOptions.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.Firefox;

/// <summary>
/// Options for installing a browser extension in Firefox.
/// </summary>
public sealed class FirefoxWebExtensionOptions : WebExtensionOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether the extension stays installed after the session ends. Firefox only
    /// allows that for a signed archive. If this is not set, a WebDriver BiDi session installs the extension
    /// temporarily and a classic session installs it permanently.
    /// </summary>
    public bool? IsPermanent { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the extension runs in private windows.
    /// </summary>
    public bool? AllowsPrivateBrowsing { get; set; }
}
