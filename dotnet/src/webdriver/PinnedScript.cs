// <copyright file="PinnedScript.cs" company="Selenium Committers">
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

using System.Diagnostics.CodeAnalysis;
using OpenQA.Selenium.BiDi;

namespace OpenQA.Selenium;

/// <summary>
/// A script that pages keep, from <see cref="IScript.PinAsync(string, PinOptions?, CancellationToken)"/>, so that it can
/// be run without sending its source again.
/// </summary>
public sealed class PinnedScript
{
    internal PinnedScript(string source, string handle, string preloadId, string? sandbox, string? windowHandle)
    {
        this.Source = source;
        this.Handle = handle;
        this.PreloadId = preloadId;
        this.Sandbox = sandbox;
        this.WindowHandle = windowHandle;
    }

    /// <summary>
    /// Gets the ID that identifies the script on each page.
    /// </summary>
    public string Handle { get; }

    /// <summary>
    /// Gets the source of the script, a function expression.
    /// </summary>
    [StringSyntax(StringSyntaxConstants.JavaScript)]
    public string Source { get; }

    /// <summary>
    /// Gets the sandbox the script is kept in, or <see langword="null"/> if the page itself keeps it.
    /// </summary>
    public string? Sandbox { get; }

    /// <summary>
    /// Gets the handle of the only window whose pages keep the script, or <see langword="null"/> for every window.
    /// </summary>
    public string? WindowHandle { get; }

    /// <summary>
    /// Gets the ID of the preload script that keeps it on new pages.
    /// </summary>
    internal string PreloadId { get; }

    /// <summary>
    /// Creates the body of a function that calls the script with its arguments, for classic Execute Script.
    /// </summary>
    /// <returns>A function body.</returns>
    internal string MakeExecutionScript()
    {
        return PageScripts.CallPinnedScript(this.Handle);
    }
}
