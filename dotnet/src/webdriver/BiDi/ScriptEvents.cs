// <copyright file="ScriptEvents.cs" company="Selenium Committers">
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
using System.Globalization;
using OpenQA.Selenium.Internal.Logging;
using WebDriverBiDi;
using WebDriverBiDi.Log;
using WebDriverBiDi.Script;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Reports what scripts in pages do, for one <see cref="JavaScriptEngine"/>.
/// </summary>
internal sealed class ScriptEvents : IDisposable
{
    private const string EntryAdded = "log.entryAdded";
    private const string Message = "script.message";

    private static readonly ILogger _logger = Log.GetLogger<ScriptEvents>();

    /// <summary>
    /// The names that differ from those of Chrome DevTools Protocol, which came first.
    /// </summary>
    private static readonly Dictionary<string, string> consoleMethods = new()
    {
        ["warn"] = "warning",
        ["group"] = "startGroup",
        ["groupCollapsed"] = "startGroupCollapsed",
        ["groupEnd"] = "endGroup",
    };

    private readonly BiDiSession session;
    private readonly EventQueue events = new(ReportError);
    private readonly ConcurrentDictionary<string, string> bindings = new();
    private readonly ObservableEventSource<JavaScriptCallbackExecutedEventArgs> callbackExecuted = new();
    private readonly ObservableEventSource<JavaScriptExceptionThrownEventArgs> exceptionThrown = new();
    private readonly ObservableEventSource<JavaScriptConsoleApiCalledEventArgs> consoleApiCalled = new();
    private readonly ObservableEventSource<DomMutationData> attributeChanged = new();
    private readonly EventObserver<EntryAddedEventArgs> entryObserver;
    private readonly EventObserver<MessageEventArgs> messageObserver;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScriptEvents"/> class.
    /// </summary>
    /// <param name="session">The session.</param>
    public ScriptEvents(BiDiSession session)
    {
        this.session = session;
        this.entryObserver = session.Connection.Log.OnEntryAdded.AddObserver(this.ReportEntry);
        this.messageObserver = session.Connection.Script.OnMessage.AddObserver(this.ReportMessage);
    }

    /// <summary>
    /// Gets the event raised when a page calls a binding.
    /// </summary>
    public ObservableEvent<JavaScriptCallbackExecutedEventArgs> CallbackExecuted => this.callbackExecuted.Event;

    /// <summary>
    /// Gets the event raised when a page does not catch an exception.
    /// </summary>
    public ObservableEvent<JavaScriptExceptionThrownEventArgs> ExceptionThrown => this.exceptionThrown.Event;

    /// <summary>
    /// Gets the event raised for each argument when a page calls a method of the console.
    /// </summary>
    public ObservableEvent<JavaScriptConsoleApiCalledEventArgs> ConsoleApiCalled => this.consoleApiCalled.Event;

    /// <summary>
    /// Gets the event raised when an attribute changes. The data does not have the element itself, only its ID.
    /// </summary>
    public ObservableEvent<DomMutationData> AttributeChanged => this.attributeChanged.Event;

    /// <summary>
    /// Gets the channel for changes of attributes.
    /// </summary>
    public string AttributeChannel { get; } = CreateId();

    /// <summary>
    /// Starts raising events.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the session receives what the events are based on.</returns>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // Browsers send the messages they already have as soon as they are asked.
        this.events.Start();
        await this.session.Subscriptions.EnsureAsync(EntryAdded, cancellationToken).ConfigureAwait(false);
        await this.session.Subscriptions.EnsureAsync(Message, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Stops raising events.
    /// </summary>
    /// <returns>A task that completes when those already received have been raised.</returns>
    public Task StopAsync()
    {
        return this.events.StopAsync();
    }

    /// <summary>
    /// Creates a channel for a binding.
    /// </summary>
    /// <param name="bindingName">The name of the binding.</param>
    /// <returns>The channel.</returns>
    public string AddBinding(string bindingName)
    {
        string channel = CreateId();
        this.bindings[channel] = bindingName;
        return channel;
    }

    /// <summary>
    /// Ignores a binding from now on. Pages that are open can still call it.
    /// </summary>
    /// <param name="channel">The channel of the binding.</param>
    public void RemoveBinding(string channel)
    {
        this.bindings.TryRemove(channel, out _);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _ = this.events.StopAsync();
        this.entryObserver.Unobserve();
        this.messageObserver.Unobserve();
    }

    private static string CreateId()
    {
        return "selenium-" + Guid.NewGuid().ToString("N");
    }

    private static void ReportError(Exception error)
    {
        _logger.Warn($"A handler of a JavaScript event failed: {error}");
    }

    private static string? ReadText(RemoteValue value)
    {
        return value switch
        {
            StringRemoteValue text => text.Value,
            BooleanRemoteValue boolean => boolean.Value.ToString(),
            NumberRemoteValue { Value: double number } when !double.IsNaN(number) && !double.IsInfinity(number) => number.ToString(CultureInfo.InvariantCulture),
            _ => null,
        };
    }

    private void ReportEntry(EntryAddedEventArgs entry)
    {
        if (entry is ConsoleEntryAddedEventArgs message)
        {
            string type = consoleMethods.TryGetValue(message.Method, out string? name) ? name : message.Method;
            foreach (RemoteValue argument in message.Arguments)
            {
                this.events.Add(() => this.consoleApiCalled.NotifyAsync(new JavaScriptConsoleApiCalledEventArgs(ReadText(argument), entry.Timestamp, type)));
            }
        }
        else if (entry.Type == "javascript" && entry.Level == WebDriverBiDi.Log.LogLevel.Error)
        {
            this.events.Add(() => this.exceptionThrown.NotifyAsync(new JavaScriptExceptionThrownEventArgs(entry.Text ?? string.Empty)));
        }
    }

    private void ReportMessage(MessageEventArgs message)
    {
        if (this.bindings.TryGetValue(message.ChannelId, out string? bindingName))
        {
            this.events.Add(() => this.callbackExecuted.NotifyAsync(new JavaScriptCallbackExecutedEventArgs(ReadText(message.Data) ?? string.Empty, bindingName)));
        }
        else if (message.ChannelId == this.AttributeChannel
            && message.Data is CollectionRemoteValue { Value: { Count: 4 } change }
            && change[0] is NodeRemoteValue { SharedId: { } id })
        {
            if (message.Source.BrowsingContextId is { } context)
            {
                this.session.State.ElementFound(context, id);
            }

            DomMutationData data = new() { TargetId = id, AttributeName = ReadText(change[1])!, AttributeValue = ReadText(change[2])!, AttributeOriginalValue = ReadText(change[3])! };
            this.events.Add(() => this.attributeChanged.NotifyAsync(data));
        }
    }
}
