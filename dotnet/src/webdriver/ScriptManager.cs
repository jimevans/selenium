// <copyright file="ScriptManager.cs" company="Selenium Committers">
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
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using OpenQA.Selenium.BiDi;
using WebDriverBiDi;
using WebDriverBiDi.Log;
using WebDriverBiDi.Script;

namespace OpenQA.Selenium;

/// <summary>
/// The script API of a driver.
/// </summary>
internal sealed class ScriptManager : IScript
{
    private const string ConsoleKind = "console messages";
    private const string ErrorKind = "JavaScript errors";
    private const string MutationKind = "DOM mutations";
    private const string EventKind = "events that a script defines";

    private readonly WebDriver driver;
    private readonly ConcurrentDictionary<string, PinnedScript> pinnedScripts = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="ScriptManager"/> class.
    /// </summary>
    /// <param name="driver">The driver.</param>
    public ScriptManager(WebDriver driver)
    {
        this.driver = driver;
    }

    /// <inheritdoc/>
    public Task<object?> ExecuteAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, params object?[] arguments)
    {
        return this.ExecuteAsync(script, null, arguments, CancellationToken.None);
    }

    /// <inheritdoc/>
    public Task<object?> ExecuteAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, ScriptOptions? options, object?[] arguments, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(script);

        // The line break keeps a comment at the end of the script from hiding the parenthesis.
        string body = options?.Body == true ? script : $"return ({script}\n).apply(null, arguments)";
        return this.RunAsync(body, options?.WindowHandle, options?.Sandbox, arguments, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<object?> ExecuteAsync(PinnedScript script, params object?[] arguments)
    {
        return this.ExecuteAsync(script, null, arguments, CancellationToken.None);
    }

    /// <inheritdoc/>
    public Task<object?> ExecuteAsync(PinnedScript script, ScriptOptions? options, object?[] arguments, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(script);
        if (options is { Body: true } || options?.Sandbox is not null)
        {
            throw new ArgumentException("A pinned script is a function, and runs in the sandbox it was pinned in, so the options cannot set a body or a sandbox.", nameof(options));
        }

        return this.RunAsync(script.MakeExecutionScript(), options?.WindowHandle, script.Sandbox, arguments, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<PinnedScript> PinAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, PinOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(script);
        options ??= new PinOptions();
        ScriptTraffic traffic = this.GetTraffic();
        CheckWindow(traffic, options.WindowHandle);
        string handle = Guid.NewGuid().ToString("N");
        PinnedScript? pinned = null;
        await TranslateErrorsAsync(async () =>
        {
            await traffic.CheckFunctionAsync(script, options.Sandbox, cancellationToken).ConfigureAwait(false);
            string id = await traffic.Installer.AddPreloadScriptAsync(PageScripts.PinScript(script, handle, options.RunOnLoad), null, options.Sandbox, cancellationToken, options.WindowHandle).ConfigureAwait(false);
            pinned = new PinnedScript(script, handle, id, options.Sandbox, options.WindowHandle);
        }).ConfigureAwait(false);
        this.pinnedScripts[handle] = pinned!;
        return pinned!;
    }

    /// <inheritdoc/>
    public async Task UnpinAsync(PinnedScript script, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(script);
        if (!this.pinnedScripts.TryRemove(script.Handle, out PinnedScript? pinned))
        {
            throw new ArgumentException("The script was not pinned in this session, or was already unpinned.", nameof(script));
        }

        ScriptTraffic traffic = this.GetTraffic();
        await TranslateErrorsAsync(() => traffic.Installer.RemovePreloadScriptAsync(pinned.PreloadId, cancellationToken)).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task<ScriptHandler> AddConsoleMessageHandlerAsync(Action<ConsoleMessage> handler, ScriptHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddConsoleMessageHandlerAsync(message => RunSynchronously(handler, message), options, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<ScriptHandler> AddConsoleMessageHandlerAsync(Func<ConsoleMessage, Task> handler, ScriptHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddEntryHandlerAsync(ConsoleKind, "console", (entry, window) => handler(this.CreateConsoleMessage(entry, window)), options, cancellationToken);
    }

    /// <inheritdoc/>
    public Task RemoveConsoleMessageHandlerAsync(ScriptHandler handler, CancellationToken cancellationToken = default)
    {
        return RemoveAsync(handler, ConsoleKind, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<ScriptHandler> AddJavaScriptErrorHandlerAsync(Action<JavaScriptError> handler, ScriptHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddJavaScriptErrorHandlerAsync(error => RunSynchronously(handler, error), options, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<ScriptHandler> AddJavaScriptErrorHandlerAsync(Func<JavaScriptError, Task> handler, ScriptHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddEntryHandlerAsync(ErrorKind, "javascript", (entry, window) => handler(CreateJavaScriptError(entry, window)), options, cancellationToken);
    }

    /// <inheritdoc/>
    public Task RemoveJavaScriptErrorHandlerAsync(ScriptHandler handler, CancellationToken cancellationToken = default)
    {
        return RemoveAsync(handler, ErrorKind, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<ScriptHandler> AddDomMutationHandlerAsync(Action<DomMutation> handler, DomMutationHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddDomMutationHandlerAsync(mutation => RunSynchronously(handler, mutation), options, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<ScriptHandler> AddDomMutationHandlerAsync(Func<DomMutation, Task> handler, DomMutationHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        DomMutationTypes types = options?.Types ?? DomMutationTypes.None;
        if (types == DomMutationTypes.None)
        {
            types = DomMutationTypes.Attributes | DomMutationTypes.ChildList | DomMutationTypes.CharacterData;
        }

        // The observer is a built-in event handler: a script kept on pages, and a payload shaped from what it emits.
        string observer = Guid.NewGuid().ToString("N");
        string declaration = PageScripts.ObserveMutations(
            observer,
            types.HasFlag(DomMutationTypes.Attributes),
            types.HasFlag(DomMutationTypes.ChildList),
            types.HasFlag(DomMutationTypes.CharacterData));
        return this.AddChannelHandlerAsync(
            MutationKind,
            declaration,
            PageScripts.Sandbox,
            options?.WindowHandle,
            false,
            PageScripts.StopObservingMutations(observer),
            (message, window) => this.CreateDomMutation(message, window) is { } mutation ? handler(mutation) : Task.CompletedTask,
            cancellationToken);
    }

    /// <inheritdoc/>
    public Task RemoveDomMutationHandlerAsync(ScriptHandler handler, CancellationToken cancellationToken = default)
    {
        return RemoveAsync(handler, MutationKind, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<ScriptHandler> AddEventHandlerAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, Action<ScriptEvent> handler, ScriptEventHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddEventHandlerAsync(script, scriptEvent => RunSynchronously(handler, scriptEvent), options, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<ScriptHandler> AddEventHandlerAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, Func<ScriptEvent, Task> handler, ScriptEventHandlerOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentNullException.ThrowIfNull(handler);

        // The script itself takes the channel, which reaches it as a function that emits a value.
        return this.AddChannelHandlerAsync(
            EventKind,
            script,
            options?.Sandbox,
            options?.WindowHandle,
            options?.LoadedDocumentsOnly ?? false,
            null,
            (message, window) => handler(new ScriptEvent(this.ReadValue(message.Data, message.Source.BrowsingContextId), window)),
            cancellationToken);
    }

    /// <inheritdoc/>
    public Task RemoveEventHandlerAsync(ScriptHandler handler, CancellationToken cancellationToken = default)
    {
        return RemoveAsync(handler, EventKind, cancellationToken);
    }

    private static Task RunSynchronously<TEvent>(Action<TEvent> handler, TEvent scriptEvent)
    {
        handler(scriptEvent);
        return Task.CompletedTask;
    }

    private static void CheckWindow(ScriptTraffic traffic, string? window)
    {
        if (window is not null && !traffic.State.IsWindow(window))
        {
            throw new NoSuchWindowException($"There is no window with the handle '{window}'.");
        }
    }

    private static async Task RemoveAsync(ScriptHandler handler, string kind, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(handler);
        cancellationToken.ThrowIfCancellationRequested();
        if (handler.Kind != kind || !await handler.RemoveAsync().ConfigureAwait(false))
        {
            throw new ArgumentException($"There is no such handler for {kind}.", nameof(handler));
        }
    }

    private static JavaScriptError CreateJavaScriptError(EntryAddedEventArgs entry, string? window)
    {
        StringBuilder stack = new();
        foreach (StackFrame frame in entry.StackTrace?.CallFrames ?? [])
        {
            string name = string.IsNullOrEmpty(frame.FunctionName) ? "<anonymous>" : frame.FunctionName;
            stack.AppendLine(string.Format(CultureInfo.InvariantCulture, "    at {0} ({1}:{2}:{3})", name, frame.Url, frame.LineNumber + 1, frame.ColumnNumber + 1));
        }

        return new JavaScriptError(entry.Text ?? string.Empty, stack.ToString().TrimEnd(), window, ToTimestamp(entry.Timestamp));
    }

    private static DateTimeOffset ToTimestamp(DateTime timestamp)
    {
        return new DateTimeOffset(DateTime.SpecifyKind(timestamp, DateTimeKind.Utc));
    }

    private static async Task TranslateErrorsAsync(Func<Task> operation)
    {
        try
        {
            await operation().ConfigureAwait(false);
        }
        catch (WebDriverBiDiErrorResponseException ex) when (ex.ErrorCode == ErrorCode.NoSuchFrame)
        {
            throw new NoSuchWindowException("The window the script is for has closed.", ex);
        }
        catch (WebDriverBiDiErrorResponseException ex) when (ex.ErrorCode == ErrorCode.InvalidArgument)
        {
            throw new WebDriverArgumentException(ex.ProtocolErrorMessage, ex);
        }
        catch (WebDriverBiDiException ex)
        {
            throw new WebDriverException($"The browser could not change the scripts that it runs in pages: {ex.Message}", ex);
        }
    }

    private async Task<object?> RunAsync(string body, string? window, string? sandbox, object?[]? arguments, CancellationToken cancellationToken)
    {
        this.GetTraffic();
        Dictionary<string, object?> parameters = new()
        {
            ["script"] = body,
            ["args"] = WebDriver.ConvertArgumentsToJavaScriptObjects(arguments ?? []),
            [ScriptCommands.WindowParameter] = window,
            [ScriptCommands.SandboxParameter] = sandbox,
        };
        Response response = await this.driver.ExecuteAsync(ScriptCommands.ExecuteCommand, parameters, cancellationToken).ConfigureAwait(false);
        return this.driver.ParseJavaScriptReturnValue(response.Value);
    }

    private async Task<ScriptHandler> AddEntryHandlerAsync(string kind, string entryType, Func<EntryAddedEventArgs, string?, Task> handler, ScriptHandlerOptions? options, CancellationToken cancellationToken)
    {
        ScriptTraffic traffic = this.GetTraffic();
        string? only = options?.WindowHandle;
        CheckWindow(traffic, only);
        await TranslateErrorsAsync(() => traffic.PrepareForEntriesAsync(cancellationToken)).ConfigureAwait(false);
        EventObserver observer = traffic.Entries.AddObserver(entry =>
        {
            string? window = traffic.FindWindow(entry.Source.BrowsingContextId);
            bool isWanted = entry.Type == entryType && (only is null || window == only);
            return isWanted ? handler(entry, window) : Task.CompletedTask;
        });
        return new ScriptHandler(kind, () =>
        {
            observer.Unobserve();
            return Task.CompletedTask;
        });
    }

    private async Task<ScriptHandler> AddChannelHandlerAsync(
        string kind,
        string declaration,
        string? sandbox,
        string? only,
        bool isForLoadedDocumentsOnly,
        string? stopDeclaration,
        Func<MessageEventArgs, string?, Task> handler,
        CancellationToken cancellationToken)
    {
        ScriptTraffic traffic = this.GetTraffic();
        CheckWindow(traffic, only);
        await TranslateErrorsAsync(() => traffic.PrepareForMessagesAsync(cancellationToken)).ConfigureAwait(false);
        string channel = traffic.AddChannel(message =>
        {
            string? window = traffic.FindWindow(message.Source.BrowsingContextId);
            return only is null || window == only ? handler(message, window) : Task.CompletedTask;
        });

        string? preloadId = null;
        try
        {
            await TranslateErrorsAsync(async () =>
            {
                if (isForLoadedDocumentsOnly)
                {
                    await traffic.Installer.RunInOpenPagesAsync(declaration, channel, sandbox, cancellationToken, only).ConfigureAwait(false);
                }
                else
                {
                    preloadId = await traffic.Installer.InstallAsync(declaration, channel, sandbox, cancellationToken, only).ConfigureAwait(false);
                }
            }).ConfigureAwait(false);
        }
        catch
        {
            traffic.RemoveChannel(channel);
            throw;
        }

        return new ScriptHandler(kind, async () =>
        {
            traffic.RemoveChannel(channel);
            if (preloadId is not null)
            {
                await TranslateErrorsAsync(() => traffic.Installer.RemovePreloadScriptAsync(preloadId, CancellationToken.None)).ConfigureAwait(false);
            }

            if (stopDeclaration is not null)
            {
                await TranslateErrorsAsync(() => traffic.Installer.RunInOpenPagesAsync(stopDeclaration, null, sandbox, CancellationToken.None, only)).ConfigureAwait(false);
            }
        });
    }

    private ConsoleMessage CreateConsoleMessage(EntryAddedEventArgs entry, string? window)
    {
        ConsoleMessageLevel level = entry.Level switch
        {
            WebDriverBiDi.Log.LogLevel.Debug => ConsoleMessageLevel.Debug,
            WebDriverBiDi.Log.LogLevel.Warn => ConsoleMessageLevel.Warning,
            WebDriverBiDi.Log.LogLevel.Error => ConsoleMessageLevel.Error,
            _ => ConsoleMessageLevel.Info,
        };
        ConsoleEntryAddedEventArgs? message = entry as ConsoleEntryAddedEventArgs;
        List<object?> arguments = (message?.Arguments ?? []).Select(argument => this.ReadValue(argument, entry.Source.BrowsingContextId)).ToList();
        return new ConsoleMessage(level, entry.Text ?? string.Empty, message?.Method ?? "log", arguments, window, ToTimestamp(entry.Timestamp));
    }

    private DomMutation? CreateDomMutation(MessageEventArgs message, string? window)
    {
        if (this.ReadValue(message.Data, message.Source.BrowsingContextId) is not IReadOnlyList<object?> change
            || change.Count < 2
            || change[1] is not IWebElement target)
        {
            return null;
        }

        switch (change[0])
        {
            case "attributes" when change.Count == 5:
                return new DomMutation(DomMutationKind.Attribute, target, window) { AttributeName = change[2] as string, OldValue = change[3] as string, NewValue = change[4] as string };
            case "characterData" when change.Count == 4:
                return new DomMutation(DomMutationKind.CharacterData, target, window) { OldData = change[2] as string, NewData = change[3] as string };
            case "childList" when change.Count == 4:
                return new DomMutation(DomMutationKind.ChildList, target, window) { AddedElements = ReadElements(change[2]), RemovedElements = ReadElements(change[3]) };
            default:
                return null;
        }
    }

    private static IReadOnlyList<IWebElement> ReadElements(object? value)
    {
        return value is IEnumerable<object?> items ? items.OfType<IWebElement>().ToList() : [];
    }

    private object? ReadValue(RemoteValue value, string? context)
    {
        ScriptTraffic traffic = this.GetTraffic();
        return this.driver.ParseJavaScriptReturnValue(ScriptValues.FromRemoteValue(value, context, traffic.State));
    }

    private ScriptTraffic GetTraffic()
    {
        return (this.driver.CommandExecutor as BiDiCommandExecutor)?.Script ?? throw new WebDriverException("The script API needs a session that uses WebDriver BiDi.");
    }
}
