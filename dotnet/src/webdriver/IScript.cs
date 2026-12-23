// <copyright file="IScript.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium;

/// <summary>
/// Runs scripts in pages, and reports what pages do, as decision record 17776 defines. It needs a session that uses
/// WebDriver BiDi.
/// </summary>
/// <remarks>
/// <para>Every script it takes is a JavaScript function expression, such as <c>"(a, b) => a + b"</c>: its arguments
/// are the function's parameters, and its result is the return value.</para>
/// <para>Handlers only watch. They run one at a time, in the order events arrive, and an exception one throws is
/// logged, not thrown, so that watching cannot fail the session. A handler watches every window, including those
/// opened later, unless its options name one.</para>
/// </remarks>
public interface IScript
{
    /// <summary>
    /// Runs a script in the current window or frame, and returns its result, waiting for a promise it returns.
    /// </summary>
    /// <param name="script">The script, a function expression.</param>
    /// <param name="arguments">The arguments of the script. An <see cref="IWebElement"/> reaches the script as its element.</param>
    /// <returns>A task whose result is what the script returned, converted as by
    /// <see cref="IJavaScriptExecutor.ExecuteScriptAsync(string, object?[])"/>: an element becomes an <see cref="IWebElement"/>.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="script"/> is <see langword="null"/>.</exception>
    /// <exception cref="JavaScriptException">If the script throws.</exception>
    /// <exception cref="WebDriverTimeoutException">If the script takes longer than the session's script timeout.</exception>
    Task<object?> ExecuteAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, params object?[] arguments);

    /// <summary>
    /// Runs a script, and returns its result, waiting for a promise it returns.
    /// </summary>
    /// <param name="script">The script, a function expression, or a function body if the options say so.</param>
    /// <param name="options">Where and how to run it, or <see langword="null"/> for the current window or frame.</param>
    /// <param name="arguments">The arguments of the script.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result is what the script returned.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="script"/> is <see langword="null"/>.</exception>
    /// <exception cref="JavaScriptException">If the script throws.</exception>
    /// <exception cref="WebDriverTimeoutException">If the script takes longer than the session's script timeout.</exception>
    /// <exception cref="NoSuchWindowException">If the options name a window that does not exist.</exception>
    Task<object?> ExecuteAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, ScriptOptions? options, object?[] arguments, CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs a pinned script in the current window or frame, and returns its result.
    /// </summary>
    /// <param name="script">The pinned script.</param>
    /// <param name="arguments">The arguments of the script.</param>
    /// <returns>A task whose result is what the script returned.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="script"/> is <see langword="null"/>.</exception>
    /// <exception cref="JavaScriptException">If the page has not kept the script, as a page loaded before it was
    /// pinned has not, or if the script throws.</exception>
    Task<object?> ExecuteAsync(PinnedScript script, params object?[] arguments);

    /// <summary>
    /// Runs a pinned script, and returns its result.
    /// </summary>
    /// <param name="script">The pinned script.</param>
    /// <param name="options">Which window to run it in, or <see langword="null"/> for the current window or frame. It
    /// cannot set <see cref="ScriptOptions.Body"/> or <see cref="ScriptOptions.Sandbox"/>.</param>
    /// <param name="arguments">The arguments of the script.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result is what the script returned.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="script"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">If <paramref name="options"/> set a body or a sandbox.</exception>
    /// <exception cref="JavaScriptException">If the page has not kept the script, or if the script throws.</exception>
    Task<object?> ExecuteAsync(PinnedScript script, ScriptOptions? options, object?[] arguments, CancellationToken cancellationToken = default);

    /// <summary>
    /// Has every page that loads from now on keep a script, before the page's own scripts run. A script that declares
    /// parameters is kept to be run with <see cref="ExecuteAsync(PinnedScript, object?[])"/>; one that declares none is
    /// also called on each load, unless the options say otherwise. The page already loaded does not keep it.
    /// </summary>
    /// <param name="script">The script, a function expression.</param>
    /// <param name="options">Where to keep it, or <see langword="null"/> for every window and the page itself.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result is the pinned script.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="script"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">If <paramref name="script"/> is not a function expression.</exception>
    /// <exception cref="JavaScriptException">If <paramref name="script"/> does not compile.</exception>
    Task<PinnedScript> PinAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, PinOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops pages that load from now on keeping a pinned script. Pages that already keep it still do.
    /// </summary>
    /// <param name="script">The pinned script.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentException">If <paramref name="script"/> was not pinned in this session, or was already unpinned.</exception>
    Task UnpinAsync(PinnedScript script, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a handler that is run for each message a page writes to its console.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">The options: which window to watch, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="handler"/> is <see langword="null"/>.</exception>
    /// <exception cref="NoSuchWindowException">If the options name a window that does not exist.</exception>
    Task<ScriptHandler> AddConsoleMessageHandlerAsync(Action<ConsoleMessage> handler, ScriptHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an asynchronous handler that is run for each message a page writes to its console.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">The options: which window to watch, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="handler"/> is <see langword="null"/>.</exception>
    /// <exception cref="NoSuchWindowException">If the options name a window that does not exist.</exception>
    Task<ScriptHandler> AddConsoleMessageHandlerAsync(Func<ConsoleMessage, Task> handler, ScriptHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a handler added for console messages.
    /// </summary>
    /// <param name="handler">The handler, as returned when it was added.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentException">If <paramref name="handler"/> was not added for console messages, or was already removed.</exception>
    Task RemoveConsoleMessageHandlerAsync(ScriptHandler handler, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a handler that is run for each exception a page's script throws and does not catch.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">The options: which window to watch, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="handler"/> is <see langword="null"/>.</exception>
    /// <exception cref="NoSuchWindowException">If the options name a window that does not exist.</exception>
    Task<ScriptHandler> AddJavaScriptErrorHandlerAsync(Action<JavaScriptError> handler, ScriptHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an asynchronous handler that is run for each exception a page's script throws and does not catch.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">The options: which window to watch, or <see langword="null"/> for all of them.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="handler"/> is <see langword="null"/>.</exception>
    /// <exception cref="NoSuchWindowException">If the options name a window that does not exist.</exception>
    Task<ScriptHandler> AddJavaScriptErrorHandlerAsync(Func<JavaScriptError, Task> handler, ScriptHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a handler added for JavaScript errors.
    /// </summary>
    /// <param name="handler">The handler, as returned when it was added.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentException">If <paramref name="handler"/> was not added for JavaScript errors, or was already removed.</exception>
    Task RemoveJavaScriptErrorHandlerAsync(ScriptHandler handler, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a handler that is run for each change to a document, from now on and in pages that load later.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">The options: which kinds of change to report and which window to watch, or <see langword="null"/> for every kind in every window.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="handler"/> is <see langword="null"/>.</exception>
    /// <exception cref="NoSuchWindowException">If the options name a window that does not exist.</exception>
    Task<ScriptHandler> AddDomMutationHandlerAsync(Action<DomMutation> handler, DomMutationHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an asynchronous handler that is run for each change to a document, from now on and in pages that load later.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">The options: which kinds of change to report and which window to watch, or <see langword="null"/> for every kind in every window.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="handler"/> is <see langword="null"/>.</exception>
    /// <exception cref="NoSuchWindowException">If the options name a window that does not exist.</exception>
    Task<ScriptHandler> AddDomMutationHandlerAsync(Func<DomMutation, Task> handler, DomMutationHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a handler added for DOM mutations.
    /// </summary>
    /// <param name="handler">The handler, as returned when it was added.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentException">If <paramref name="handler"/> was not added for DOM mutations, or was already removed.</exception>
    Task RemoveDomMutationHandlerAsync(ScriptHandler handler, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a handler for events that a script defines. The script, a function expression, is called with a
    /// function that emits a value; it runs now in every page, and again in each page that loads later, unless the
    /// options say otherwise.
    /// </summary>
    /// <param name="script">The script, such as <c>"(emit) => document.addEventListener('click', (e) => emit(e.target))"</c>.</param>
    /// <param name="handler">The handler, which is run for each value emitted.</param>
    /// <param name="options">Where the script runs, or <see langword="null"/> for every window and the page itself.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="script"/> or <paramref name="handler"/> is <see langword="null"/>.</exception>
    /// <exception cref="JavaScriptException">If the script fails in a page that is open.</exception>
    /// <exception cref="NoSuchWindowException">If the options name a window that does not exist.</exception>
    Task<ScriptHandler> AddEventHandlerAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, Action<ScriptEvent> handler, ScriptEventHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an asynchronous handler for events that a script defines. The script, a function expression, is called with a
    /// function that emits a value; it runs now in every page, and again in each page that loads later, unless the
    /// options say otherwise.
    /// </summary>
    /// <param name="script">The script, such as <c>"(emit) => document.addEventListener('click', (e) => emit(e.target))"</c>.</param>
    /// <param name="handler">The handler, which is run for each value emitted.</param>
    /// <param name="options">Where the script runs, or <see langword="null"/> for every window and the page itself.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the handler, so that it can be removed.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="script"/> or <paramref name="handler"/> is <see langword="null"/>.</exception>
    /// <exception cref="JavaScriptException">If the script fails in a page that is open.</exception>
    /// <exception cref="NoSuchWindowException">If the options name a window that does not exist.</exception>
    Task<ScriptHandler> AddEventHandlerAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, Func<ScriptEvent, Task> handler, ScriptEventHandlerOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a handler added for events that a script defines. Pages that load from now on do not run its script;
    /// what it started in pages already open goes on, but is no longer reported.
    /// </summary>
    /// <param name="handler">The handler, as returned when it was added.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentException">If <paramref name="handler"/> was not added for events that a script defines, or was already removed.</exception>
    Task RemoveEventHandlerAsync(ScriptHandler handler, CancellationToken cancellationToken = default);
}
