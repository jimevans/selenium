// <copyright file="ScriptOptions.cs" company="Selenium Committers">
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
/// Chooses how <see cref="IScript.ExecuteAsync(string, ScriptOptions?, object?[], CancellationToken)"/> runs a script.
/// </summary>
public class ScriptOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether the script is the body of a function, as for
    /// <see cref="IJavaScriptExecutor.ExecuteScriptAsync(string, object?[])"/>, rather than a function expression. A
    /// pinned script cannot be run with it.
    /// </summary>
    public bool Body { get; set; }

    /// <summary>
    /// Gets or sets the handle of the window to run the script in, at its top level. By default the script runs in
    /// the current window or frame.
    /// </summary>
    public string? WindowHandle { get; set; }

    /// <summary>
    /// Gets or sets the name of the sandbox to run the script in. A sandbox shares the page's document but has
    /// globals of its own; naming one creates it. By default the script runs in the page itself. A pinned script runs
    /// in the sandbox it was pinned in, so this cannot be set for one.
    /// </summary>
    public string? Sandbox { get; set; }
}
