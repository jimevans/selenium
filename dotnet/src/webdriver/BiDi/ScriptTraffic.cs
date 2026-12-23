// <copyright file="ScriptTraffic.cs" company="Selenium Committers">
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

using System.Collections.Concurrent;
using OpenQA.Selenium.Internal.Logging;
using WebDriverBiDi.Log;
using WebDriverBiDi.Script;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The events that scripts in pages give rise to, for the handlers of <see cref="IScript"/>.
/// </summary>
/// <remarks>
/// Handlers run one at a time, in the order the events arrived, and never on the thread that receives events. An
/// exception a handler throws is logged, not thrown: record 17776 has a passive monitor never fail the session.
/// </remarks>
internal sealed class ScriptTraffic
{
    private const string EntryAdded = "log.entryAdded";
    private const string Message = "script.message";

    private static readonly ILogger _logger = Log.GetLogger<ScriptTraffic>();

    private readonly BiDiSession session;
    private readonly EventQueue events = new(ReportError);
    private readonly ObservableEventSource<EntryAddedEventArgs> entries = new();
    private readonly ConcurrentDictionary<string, Func<MessageEventArgs, Task>> channels = new();

    public ScriptTraffic(BiDiSession session)
    {
        this.session = session;
        this.Installer = new PageInstaller(session);
        this.events.Start();
        session.Connection.Log.OnEntryAdded.AddObserver(this.ReportEntry);
        session.Connection.Script.OnMessage.AddObserver(this.ReportMessage);
    }

    /// <summary>
    /// Gets what puts functions into pages.
    /// </summary>
    public PageInstaller Installer { get; }

    /// <summary>
    /// Gets the state of the session.
    /// </summary>
    public BrowserState State => this.session.State;

    /// <summary>
    /// Gets the event raised for each log entry, after <see cref="PrepareForEntriesAsync"/>.
    /// </summary>
    public ObservableEvent<EntryAddedEventArgs> Entries => this.entries.Event;

    /// <summary>
    /// Makes sure the session receives log entries.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when it does.</returns>
    public Task PrepareForEntriesAsync(CancellationToken cancellationToken)
    {
        return this.session.Subscriptions.EnsureAsync(EntryAdded, cancellationToken);
    }

    /// <summary>
    /// Creates a channel that pages can send messages to, after <see cref="PrepareForMessagesAsync"/>.
    /// </summary>
    /// <param name="handler">What to do with each message.</param>
    /// <returns>The ID of the channel.</returns>
    public string AddChannel(Func<MessageEventArgs, Task> handler)
    {
        string channel = "selenium-" + Guid.NewGuid().ToString("N");
        this.channels[channel] = handler;
        return channel;
    }

    /// <summary>
    /// Ignores a channel from now on. Pages that are open can still send to it.
    /// </summary>
    /// <param name="channel">The ID of the channel.</param>
    public void RemoveChannel(string channel)
    {
        this.channels.TryRemove(channel, out _);
    }

    /// <summary>
    /// Makes sure the session receives the messages that pages send to channels.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when it does.</returns>
    public Task PrepareForMessagesAsync(CancellationToken cancellationToken)
    {
        return this.session.Subscriptions.EnsureAsync(Message, cancellationToken);
    }

    /// <summary>
    /// Finds the window that a browsing context is in.
    /// </summary>
    /// <param name="context">The browsing context, if known.</param>
    /// <returns>The handle of its window, or <see langword="null"/> if it is not in a window, as in a worker.</returns>
    public string? FindWindow(string? context)
    {
        return context is not null && this.session.State.Exists(context) ? this.session.State.GetWindowId(context) : null;
    }

    /// <summary>
    /// Checks that a source is a function expression that compiles, without calling it.
    /// </summary>
    /// <param name="source">The source.</param>
    /// <param name="sandbox">The sandbox to check it in.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when it has been checked.</returns>
    /// <exception cref="ArgumentException">If the source is not a function expression.</exception>
    /// <exception cref="JavaScriptException">If the source does not compile.</exception>
    public async Task CheckFunctionAsync(string source, string? sandbox, CancellationToken cancellationToken)
    {
        if (!this.session.State.Exists(this.session.CurrentContext))
        {
            // With no page to check it in, the browser reports it when a page runs it.
            return;
        }

        CallFunctionCommandParameters command = new(PageScripts.GetTypeOf(source), false, new ContextTarget(this.session.CurrentContext) { Sandbox = sandbox ?? PageScripts.Sandbox });
        EvaluateResult result = await this.session.Connection.Script.CallFunctionAsync(command, null, cancellationToken).ConfigureAwait(false);
        if (result is EvaluateResultException failure)
        {
            throw new JavaScriptException($"javascript error: the script does not compile: {failure.ExceptionDetails.Text}");
        }

        if (result is not EvaluateResultSuccess { Result: StringRemoteValue { Value: "function" } })
        {
            throw new ArgumentException("The script must be a JavaScript function expression, such as \"(a, b) => a + b\".", nameof(source));
        }
    }

    private static void ReportError(Exception error)
    {
        _logger.Warn($"A script handler failed: {error}");
    }

    private void ReportEntry(EntryAddedEventArgs entry)
    {
        if (this.entries.Event.HasObservers)
        {
            this.events.Add(EntryAdded, () => this.entries.NotifyAsync(entry));
        }
    }

    private void ReportMessage(MessageEventArgs message)
    {
        if (this.channels.ContainsKey(message.ChannelId))
        {
            // A channel removed while the message waited its turn is not reported to.
            this.events.Add(Message, () => this.channels.TryGetValue(message.ChannelId, out Func<MessageEventArgs, Task>? handler) ? handler(message) : Task.CompletedTask);
        }
    }
}
