// <copyright file="ScriptRunner.cs" company="Selenium Committers">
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

using WebDriverBiDi;
using WebDriverBiDi.Script;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Runs scripts in the page, both the user's and Selenium's own.
/// </summary>
internal sealed class ScriptRunner
{
    private readonly BiDiSession session;
    private readonly PageWaiter waiter;

    public ScriptRunner(BiDiSession session, PageWaiter waiter)
    {
        this.session = session;
        this.waiter = waiter;
    }

    /// <summary>
    /// Calls a function of the preload script that only asks the page for something, and waits for its result.
    /// </summary>
    /// <param name="function">The name of the function, from <see cref="PageFunctions"/>.</param>
    /// <param name="arguments">Its arguments, in classic shapes.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <param name="context">The window or frame to run it in. The default is the current one.</param>
    /// <returns>The result, in classic shapes.</returns>
    /// <exception cref="PromptInterruptionException">If a prompt opened first.</exception>
    public async Task<object?> CallAsync(string function, object?[] arguments, CancellationToken cancellationToken, string? context = null)
    {
        ScriptOutcome? outcome = await this.CallPreloadedAsync(function, arguments, context, cancellationToken).ConfigureAwait(false);
        return outcome is null ? throw new PromptInterruptionException() : outcome.Value;
    }

    /// <summary>
    /// Calls a function of the preload script that can make the page open a prompt, which is then left for the user.
    /// </summary>
    /// <param name="function">The name of the function, from <see cref="PageFunctions"/>.</param>
    /// <param name="arguments">Its arguments, in classic shapes.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <param name="context">The window or frame to run it in. The default is the current one.</param>
    /// <returns>The result, in classic shapes, or <see langword="null"/> if a prompt opened.</returns>
    public async Task<object?> ActAsync(string function, object?[] arguments, CancellationToken cancellationToken, string? context = null)
    {
        ScriptOutcome? outcome = await this.CallPreloadedAsync(function, arguments, context, cancellationToken).ConfigureAwait(false);
        return outcome?.Value;
    }

    /// <summary>
    /// Runs one of Selenium's own functions in the page itself, where it can see what the page has set.
    /// </summary>
    /// <param name="function">A function from <see cref="PageScripts"/>.</param>
    /// <param name="arguments">Its arguments, in classic shapes.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <param name="context">The window or frame to run it in. The default is the current one.</param>
    /// <returns>The result, in classic shapes.</returns>
    /// <exception cref="PromptInterruptionException">If a prompt opened first.</exception>
    public async Task<object?> CallInPageAsync(string function, object?[] arguments, CancellationToken cancellationToken, string? context = null)
    {
        context = this.ChooseContext(context);
        CallFunctionCommandParameters command = this.CreateCommand(PageScripts.CallInPage(function, false), new ContextTarget(context), context, arguments);
        return this.ReadOutcome(context, await this.waiter.GetAnswerAsync(this.SendAsync(command, cancellationToken), cancellationToken).ConfigureAwait(false)).Value;
    }

    /// <summary>
    /// Runs a script from the user in the current window or frame.
    /// </summary>
    /// <param name="script">The body of a function.</param>
    /// <param name="arguments">Its arguments, in classic shapes.</param>
    /// <param name="usesCallback">Whether the script ends by calling its last argument.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <param name="context">The window or frame to run it in, or <see langword="null"/> for the current one.</param>
    /// <param name="sandbox">The sandbox to run it in, or <see langword="null"/> for the page itself.</param>
    /// <returns>What came of it, or <see langword="null"/> if the script opened a prompt.</returns>
    public async Task<ScriptOutcome?> RunUserScriptAsync(string script, object?[] arguments, bool usesCallback, CancellationToken cancellationToken, string? context = null, string? sandbox = null)
    {
        context = this.ChooseContext(context);

        // The script goes to the realm of the current document, not to the window. Firefox can run a script sent to a
        // window again in the window's next document: it does after a navigation away from the first blank page.
        Target target = sandbox is null
            ? await this.GetPageTargetAsync(context, cancellationToken).ConfigureAwait(false)
            : new ContextTarget(context) { Sandbox = sandbox };

        // The line break keeps a comment at the end of the script from hiding the brace.
        string declaration = PageScripts.CallInPage($"function() {{ {script}\n}}", usesCallback);
        try
        {
            Task<EvaluateResult> call = this.SendAsync(this.CreateCommand(declaration, target, context, arguments), cancellationToken);
            if (!await this.waiter.FinishesBeforePromptAsync(call, this.session.Timeouts.Script, WebDriverError.ScriptTimeout, cancellationToken, this.session.State.GetWindowId(context)).ConfigureAwait(false))
            {
                return null;
            }

            return this.ReadOutcome(context, await call.ConfigureAwait(false));
        }
        catch (WebDriverBiDiErrorResponseException ex) when (this.IsDocumentGone(ex, context))
        {
            throw new BiDiCommandException(WebDriverError.JavaScriptError, "javascript error: document unloaded while waiting for result");
        }
        catch (WebDriverBiDiErrorResponseException ex) when (ReadErrorWithoutStack(ex) is { } scriptError)
        {
            // WORKAROUND: once a preload script runs in a page itself, Firefox cannot describe an exception that a
            // later script throws there, and fails the command instead. The script did throw, so it is reported as a
            // JavaScript error, without the stack trace that Firefox lost. Remove this once Firefox reports such
            // exceptions; it is not reported to Mozilla yet.
            throw new BiDiCommandException(WebDriverError.JavaScriptError, $"javascript error: {scriptError}");
        }
    }

    /// <summary>
    /// Reads the exception that Firefox could not describe, from the error it fails a command with instead.
    /// </summary>
    /// <param name="error">The error.</param>
    /// <returns>The exception as text, or <see langword="null"/> if the error is not that one.</returns>
    private static string? ReadErrorWithoutStack(WebDriverBiDiErrorResponseException error)
    {
        const string Prefix = "Error: Missing stack, unable to build exceptionDetails for exception: ";
        string? message = error.ProtocolErrorMessage;
        return error.ErrorCode == ErrorCode.UnknownError && message is not null && message.StartsWith(Prefix, StringComparison.Ordinal)
            ? message.Substring(Prefix.Length)
            : null;
    }

    private async Task<ScriptOutcome?> CallPreloadedAsync(string function, object?[] arguments, string? context, CancellationToken cancellationToken)
    {
        context = this.ChooseContext(context);
        ContextTarget target = new(context) { Sandbox = PageScripts.Sandbox };
        try
        {
            return await CallAsync().ConfigureAwait(false);
        }
        catch (BiDiCommandException ex) when (ex.Error == PageScripts.MissingPreloadError)
        {
            // The browser can have a document that it did not run the preload script in.
            CallFunctionCommandParameters preload = new(PageScripts.Preload, false, target);
            if (!await this.waiter.FinishesBeforePromptAsync(this.SendAsync(preload, cancellationToken), this.session.CommandTimeout, WebDriverError.Timeout, cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            return await CallAsync().ConfigureAwait(false);
        }

        async Task<ScriptOutcome?> CallAsync()
        {
            CallFunctionCommandParameters command = this.CreateCommand(PageScripts.CallPreloaded, target, context, arguments);
            command.Arguments.Insert(0, LocalValue.String(function));
            Task<EvaluateResult> call = this.SendAsync(command, cancellationToken);
            if (!await this.waiter.FinishesBeforePromptAsync(call, this.session.CommandTimeout, WebDriverError.Timeout, cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            return this.ReadOutcome(context, await call.ConfigureAwait(false));
        }
    }

    private string ChooseContext(string? context)
    {
        if (context is null)
        {
            this.session.EnsureContext();
        }

        return context ?? this.session.CurrentContext;
    }

    /// <summary>
    /// Finds the realm of a context's current document, asking the browser if no event has announced it, as for a
    /// window that was open before the session began following events.
    /// </summary>
    private async Task<Target> GetPageTargetAsync(string context, CancellationToken cancellationToken)
    {
        string? realm = this.session.State.GetPageRealm(context);
        if (realm is null)
        {
            GetRealmsCommandParameters query = new() { BrowsingContextId = context, RealmType = RealmType.Window };
            GetRealmsCommandResult found = await this.waiter.GetAnswerAsync(this.session.Connection.Script.GetRealmsAsync(query, null, cancellationToken), cancellationToken).ConfigureAwait(false);
            foreach (RealmInfo info in found.Realms)
            {
                if (info.TryAs(out WindowRealmInfo? window) && window.Sandbox is null && window.BrowsingContextId == context)
                {
                    realm = info.RealmId;
                    this.session.State.PageRealmCreated(context, realm);
                }
            }
        }

        return realm is null ? new ContextTarget(context) : new RealmTarget(realm);
    }

    /// <summary>
    /// Tells whether an error means that the document a script was running in has gone, while its window remains.
    /// </summary>
    private bool IsDocumentGone(WebDriverBiDiErrorResponseException error, string context)
    {
        // Firefox reports the realm as missing. Chrome has only "unknown error" for it, so its message is the only clue.
        bool isGone = error.ErrorCode == ErrorCode.NoSuchFrame
            || (error.ErrorCode == ErrorCode.UnknownError && error.ProtocolErrorMessage?.IndexOf("navigated", StringComparison.Ordinal) >= 0);
        return isGone && this.session.State.Exists(context);
    }

    private CallFunctionCommandParameters CreateCommand(string declaration, Target target, string context, object?[] arguments)
    {
        List<SharedReference> nodes = [];
        string json = ScriptValues.WriteArguments(arguments, nodes);
        this.EnsureNodesAreHere(context, nodes);
        CallFunctionCommandParameters command = new(declaration, true, target)
        {
            SerializationOptions = new() { MaxDomDepth = 0 },
            UserActivation = true,
        };
        command.Arguments.Add(LocalValue.String(json));
        command.Arguments.AddRange(nodes);
        return command;
    }

    private Task<EvaluateResult> SendAsync(CallFunctionCommandParameters command, CancellationToken cancellationToken)
    {
        // Every caller has a limit of its own.
        return this.session.Connection.Script.CallFunctionAsync(command, System.Threading.Timeout.InfiniteTimeSpan, cancellationToken);
    }

    private void EnsureNodesAreHere(string context, List<SharedReference> nodes)
    {
        if (nodes.Any(node => this.session.State.IsElementElsewhere(context, node.SharedId)))
        {
            throw new BiDiCommandException(WebDriverError.NoSuchElement, "no such element: the element belongs to a different window or frame");
        }
    }

    private ScriptOutcome ReadOutcome(string context, EvaluateResult result)
    {
        if (result is EvaluateResultException exception)
        {
            throw new BiDiCommandException(WebDriverError.JavaScriptError, $"javascript error: {exception.ExceptionDetails.Text}", ReadScriptFrames(exception.ExceptionDetails));
        }

        if (result is not EvaluateResultSuccess { Result: CollectionRemoteValue { Value: { } values } })
        {
            throw new BiDiCommandException(WebDriverError.JavaScriptError, "javascript error: the result could not be read");
        }

        string status = values[0].As<StringRemoteValue>().Value;
        bool? hasNavigated = (values[1] as BooleanRemoteValue)?.Value;
        string content = values[2].As<StringRemoteValue>().Value;
        if (status != "ok")
        {
            throw new BiDiCommandException(status, content);
        }

        foreach (NodeRemoteValue node in values.OfType<NodeRemoteValue>())
        {
            this.session.State.ElementFound(context, node.SharedId ?? string.Empty);
        }

        return new ScriptOutcome(ScriptValues.ReadResult(content, values), hasNavigated);
    }

    /// <summary>
    /// Reads the stack frames of a script that failed, leaving out the frames of the code that called it.
    /// </summary>
    private static List<Dictionary<string, object?>> ReadScriptFrames(ExceptionDetails details)
    {
        List<Dictionary<string, object?>> frames = [];
        foreach (StackFrame frame in details.StackTrace.CallFrames)
        {
            if (PageScripts.ScriptCallerNames.Contains(frame.FunctionName))
            {
                break;
            }

            // BiDi counts lines and columns from 0; stack traces count them from 1.
            frames.Add(new Dictionary<string, object?>
            {
                ["methodName"] = frame.FunctionName,
                ["fileName"] = frame.Url,
                ["lineNumber"] = frame.LineNumber + 1,
                ["columnNumber"] = frame.ColumnNumber + 1,
            });
        }

        return frames;
    }
}
