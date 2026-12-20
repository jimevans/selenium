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

using System.Text.Json;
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
    /// Creates a function that runs a script at the top level of the page, so that its variables and functions are global.
    /// This works even if the page does not allow <c>eval</c>, because the page's policy does not apply to preload scripts.
    /// </summary>
    /// <param name="script">The script.</param>
    /// <returns>A function declaration.</returns>
    public static string RunAtTopLevel(string script)
    {
        return $$"""
            () => { (0, eval)({{Quote(script)}}) }
            """;
    }

    /// <summary>
    /// Creates a function that gives the page a function that sends text to a channel.
    /// </summary>
    /// <param name="name">The name that the page calls it by.</param>
    /// <returns>A function declaration that takes the channel.</returns>
    public static string CreateBinding(string name)
    {
        return $$"""
            (send) => { globalThis[{{Quote(name)}}] = (payload) => { send(String(payload)) } }
            """;
    }

    /// <summary>
    /// Creates a function that reports changes of attributes. It runs in the sandbox, so that the page cannot tell.
    /// </summary>
    /// <param name="id">The ID of the observer.</param>
    /// <returns>A function declaration that takes the channel.</returns>
    public static string ObserveAttributes(string id)
    {
        return $$"""
            (send) => { globalThis.__selenium?.observeAttributes(send, {{Quote(id)}}) }
            """;
    }

    /// <summary>
    /// Creates a function that stops what <see cref="ObserveAttributes"/> began.
    /// </summary>
    /// <param name="id">The ID of the observer.</param>
    /// <returns>A function declaration.</returns>
    public static string StopObservingAttributes(string id)
    {
        return $$"""
            () => { globalThis.__selenium?.stopObservingAttributes({{Quote(id)}}) }
            """;
    }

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

    private static string Quote(string text)
    {
        return $"\"{JsonEncodedText.Encode(text)}\"";
    }
}
