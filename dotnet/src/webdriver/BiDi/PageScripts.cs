// <copyright file="PageScripts.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Internal;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The JavaScript that is sent to the browser. Most of it is in the preload script, whose functions are listed in
/// <see cref="PageFunctions"/>.
/// </summary>
internal static class PageScripts
{
    /// <summary>
    /// The sandbox of the preload script. The page cannot see what is in it. In turn, code in the sandbox cannot see
    /// properties that the page has set on elements.
    /// </summary>
    public const string Sandbox = "selenium";

    /// <summary>
    /// Runs in every new document, before the page's own scripts.
    /// </summary>
    public const string Preload = ResourceUtilities.BiDiPreloadScript;

    /// <summary>
    /// The error that <see cref="CallPreloaded"/> reports if <see cref="Preload"/> has not been run in the document.
    /// </summary>
    public const string MissingPreloadError = "missing preload script";

    /// <summary>
    /// Calls a function of the preload script. Its arguments are the name of the function, the arguments of the
    /// function as JSON text, and the nodes that the text refers to.
    /// </summary>
    public const string CallPreloaded = $$"""
        (...values) => globalThis.__selenium ? __selenium.call(...values) : ['{{MissingPreloadError}}', false, '']
        """;

    /// <summary>
    /// Stops the page from loading.
    /// </summary>
    public const string StopLoading = "() => window.stop()";

    /// <summary>
    /// Gets a property of an element. It runs in the page, because the page can have set the property.
    /// </summary>
    public const string GetProperty = "function(element, name) { return element[name]; }";

    /// <summary>
    /// Gets the title of the page. It runs in the page, as classic drivers do, because the page can have defined how
    /// its title is read.
    /// </summary>
    public const string GetTitle = "function() { return document.title; }";

    /// <summary>
    /// The names of the page-call functions that run a script, so they can be left out of its stack trace.
    /// </summary>
    public static readonly HashSet<string> ScriptCallerNames = ["callInPage", "callWithCallback"];

    /// <summary>
    /// Creates a script that calls a function in the page itself.
    /// </summary>
    /// <param name="function">A JavaScript function expression. Nothing used to call it is in scope for it.</param>
    /// <param name="usesCallback"><see langword="true"/> to add a callback argument and wait for it.</param>
    /// <returns>A function declaration that takes the arguments as JSON text, followed by the nodes it refers to.</returns>
    public static string CallInPage(string function, bool usesCallback)
    {
        return $$"""
            function() { return ({{ResourceUtilities.BiDiPageCall}})({{function}}, arguments, {{(usesCallback ? "true" : "false")}}); }
            """;
    }
}
