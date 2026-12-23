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
    /// Creates a function that keeps a pinned script on the page, and calls it if it declares no parameters and is to
    /// run on load. Rest and defaulted parameters do not count, because a function's length leaves them out.
    /// </summary>
    /// <param name="source">The pinned script, a function expression.</param>
    /// <param name="id">The ID of the pinned script.</param>
    /// <param name="runOnLoad">Whether a script that declares no parameters is called on each load.</param>
    /// <returns>A function declaration.</returns>
    public static string PinScript(string source, string id, bool runOnLoad)
    {
        return $$"""
            () => {
              const pinned = (globalThis.__seleniumPinned ??= {})
              const script = ({{source}}
              )
              pinned[{{Quote(id)}}] = script
              if ({{(runOnLoad ? "true" : "false")}} && script.length === 0) { script() }
            }
            """;
    }

    /// <summary>
    /// Creates the body of a function that calls a pinned script with its arguments, for classic Execute Script.
    /// </summary>
    /// <param name="id">The ID of the pinned script.</param>
    /// <returns>A function body.</returns>
    public static string CallPinnedScript(string id)
    {
        return $$"""
            const script = (globalThis.__seleniumPinned || {})[{{Quote(id)}}]
            if (typeof script !== 'function') { throw new Error('The pinned script has not run in this document') }
            return script.apply(null, arguments)
            """;
    }

    /// <summary>
    /// Creates a function that tells what a source evaluates to, without calling it, to check that it is a function
    /// expression that compiles.
    /// </summary>
    /// <param name="source">The source.</param>
    /// <returns>A function declaration.</returns>
    public static string GetTypeOf(string source)
    {
        return $$"""
            () => typeof ({{source}}
            )
            """;
    }

    /// <summary>
    /// Creates a function that reports changes to the document, one message for each, to the channel it is given. A
    /// message is the kind of change, then the element and the details of that kind; only elements are reported, so a
    /// change to text reports the element that holds it.
    /// </summary>
    /// <param name="id">The ID of the observer, which keeps it from being added to a document twice.</param>
    /// <param name="attributes">Whether to report changes of attributes.</param>
    /// <param name="childList">Whether to report elements added and removed.</param>
    /// <param name="characterData">Whether to report changes of text.</param>
    /// <returns>A function declaration that takes the channel.</returns>
    public static string ObserveMutations(string id, bool attributes, bool childList, bool characterData)
    {
        return $$"""
            (emit) => {
              const observers = (globalThis.__seleniumMutationObservers ??= new Map())
              if (observers.has({{Quote(id)}})) { return }
              const elements = (nodes) => Array.from(nodes).filter((node) => node.nodeType === Node.ELEMENT_NODE)
              const observer = new MutationObserver((records) => {
                for (const record of records) {
                  if (record.type === 'attributes') {
                    emit(['attributes', record.target, record.attributeName, record.oldValue, record.target.getAttribute(record.attributeName)])
                  } else if (record.type === 'characterData') {
                    if (record.target.parentElement) {
                      emit(['characterData', record.target.parentElement, record.oldValue, record.target.data])
                    }
                  } else {
                    const added = elements(record.addedNodes)
                    const removed = elements(record.removedNodes)
                    if (added.length > 0 || removed.length > 0) { emit(['childList', record.target, added, removed]) }
                  }
                }
              })
              observer.observe(document, {
                subtree: true,
                attributes: {{Flag(attributes)}},
                attributeOldValue: {{Flag(attributes)}},
                childList: {{Flag(childList)}},
                characterData: {{Flag(characterData)}},
                characterDataOldValue: {{Flag(characterData)}},
              })
              observers.set({{Quote(id)}}, observer)
            }
            """;
    }

    /// <summary>
    /// Creates a function that stops an observer that <see cref="ObserveMutations"/> began.
    /// </summary>
    /// <param name="id">The ID of the observer.</param>
    /// <returns>A function declaration.</returns>
    public static string StopObservingMutations(string id)
    {
        return $$"""
            () => {
              globalThis.__seleniumMutationObservers?.get({{Quote(id)}})?.disconnect()
              globalThis.__seleniumMutationObservers?.delete({{Quote(id)}})
            }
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

    private static string Flag(bool value)
    {
        return value ? "true" : "false";
    }
}
