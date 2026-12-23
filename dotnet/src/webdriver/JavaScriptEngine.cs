// <copyright file="JavaScriptEngine.cs" company="Selenium Committers">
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
using System.Globalization;
using OpenQA.Selenium.BiDi;
using WebDriverBiDi;

namespace OpenQA.Selenium;

/// <summary>
/// Runs scripts in every page, and reports what scripts in pages do.
/// </summary>
/// <remarks>
/// <para>It needs a session that uses WebDriver BiDi, and applies to every window and frame of it.</para>
/// <para>Disposing it removes everything that it added.</para>
/// </remarks>
public class JavaScriptEngine : IJavaScriptEngine
{
    private readonly IWebDriver driver;
    private readonly SemaphoreSlim changeLock = new(1, 1);
    private readonly List<InitializationScript> initializationScripts = [];
    private readonly Dictionary<string, string> initializationScriptIds = [];
    private readonly Dictionary<string, PinnedScript> pinnedScripts = [];
    private readonly List<string> bindings = [];
    private readonly Dictionary<string, string> bindingIds = [];
    private readonly Dictionary<string, string> bindingChannels = [];
    private BiDiSession? session;
    private PageInstaller? installer;
    private ScriptEvents? scriptEvents;
    private string? attributeObserverId;
    private bool isDisposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="JavaScriptEngine"/> class.
    /// </summary>
    /// <param name="driver">The <see cref="IWebDriver"/> instance in which the JavaScript engine is executing.</param>
    public JavaScriptEngine(IWebDriver driver)
    {
        // Whether the session can be used is only checked when something needs it.
        this.driver = driver;
    }

    /// <inheritdoc/>
    public event EventHandler<JavaScriptCallbackExecutedEventArgs>? JavaScriptCallbackExecuted;

    /// <inheritdoc/>
    public event EventHandler<JavaScriptExceptionThrownEventArgs>? JavaScriptExceptionThrown;

    /// <inheritdoc/>
    public event EventHandler<JavaScriptConsoleApiCalledEventArgs>? JavaScriptConsoleApiCalled;

    /// <inheritdoc/>
    public event EventHandler<DomMutatedEventArgs>? DomMutated;

    /// <inheritdoc/>
    public IReadOnlyList<InitializationScript> InitializationScripts => [.. this.initializationScripts];

    /// <inheritdoc/>
    public IReadOnlyList<string> ScriptCallbackBindings => [.. this.bindings];

    /// <inheritdoc/>
    public async Task StartEventMonitoringAsync(CancellationToken cancellationToken = default)
    {
        await this.ChangeAsync(() => this.scriptEvents!.StartAsync(cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public Task StopEventMonitoringAsync()
    {
        return this.scriptEvents?.StopAsync() ?? Task.CompletedTask;
    }

    /// <inheritdoc/>
    public async Task EnableDomMutationMonitoringAsync(CancellationToken cancellationToken = default)
    {
        await this.ChangeAsync(EnableAsync, cancellationToken).ConfigureAwait(false);

        async Task EnableAsync()
        {
            string channel = this.scriptEvents!.AttributeChannel;
            this.attributeObserverId ??= await this.installer!.InstallAsync(PageScripts.ObserveAttributes(channel), channel, PageScripts.Sandbox, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public async Task DisableDomMutationMonitoringAsync(CancellationToken cancellationToken = default)
    {
        await this.ChangeAsync(() => this.StopObservingAttributesAsync(cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<InitializationScript> AddInitializationScriptAsync(string scriptName, [StringSyntax(StringSyntaxConstants.JavaScript)] string script, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scriptName);
        ArgumentNullException.ThrowIfNull(script);

        InitializationScript? added = null;
        await this.ChangeAsync(AddAsync, cancellationToken).ConfigureAwait(false);
        return added!;

        async Task AddAsync()
        {
            added = this.initializationScripts.Find(s => s.ScriptName == scriptName);
            if (added is null)
            {
                this.initializationScriptIds[scriptName] = await this.installer!.AddPreloadScriptAsync(PageScripts.RunAtTopLevel(script), null, null, cancellationToken).ConfigureAwait(false);
                added = new InitializationScript(scriptName, scriptName, script);
                this.initializationScripts.Add(added);
            }
        }
    }

    /// <inheritdoc/>
    public async Task RemoveInitializationScriptAsync(string scriptName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scriptName);
        await this.ChangeAsync(() => this.RemoveScriptAsync(scriptName, cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task ClearInitializationScriptsAsync(CancellationToken cancellationToken = default)
    {
        await this.ChangeAsync(() => this.RemoveAllScriptsAsync(cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<PinnedScript> PinScriptAsync([StringSyntax(StringSyntaxConstants.JavaScript)] string script, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(script);

        string handle = Guid.NewGuid().ToString("N");
        PinnedScript? pinned = null;
        await this.ChangeAsync(PinAsync, cancellationToken).ConfigureAwait(false);
        return pinned!;

        async Task PinAsync()
        {
            string id = await this.installer!.InstallAsync(PinnedScript.MakeCreationScript(handle, script), null, null, cancellationToken).ConfigureAwait(false);
            pinned = new PinnedScript(script, handle, id);
            this.pinnedScripts[handle] = pinned;
        }
    }

    /// <inheritdoc/>
    public async Task UnpinScriptAsync(PinnedScript script, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(script);
        await this.ChangeAsync(() => this.RemovePinAsync(script, cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task AddScriptCallbackBindingAsync(string bindingName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bindingName);
        await this.ChangeAsync(AddAsync, cancellationToken).ConfigureAwait(false);

        async Task AddAsync()
        {
            if (this.bindings.Contains(bindingName))
            {
                throw new ArgumentException(string.Format(CultureInfo.InvariantCulture, "A binding named {0} has already been added", bindingName), nameof(bindingName));
            }

            string channel = this.scriptEvents!.AddBinding(bindingName);
            try
            {
                this.bindingIds[bindingName] = await this.installer!.InstallAsync(PageScripts.CreateBinding(bindingName), channel, null, cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                this.scriptEvents.RemoveBinding(channel);
                throw;
            }

            this.bindingChannels[bindingName] = channel;
            this.bindings.Add(bindingName);
            await this.MoveScriptsAfterBindingsAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc/>
    public async Task RemoveScriptCallbackBindingAsync(string bindingName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bindingName);
        await this.ChangeAsync(() => this.RemoveBindingAsync(bindingName, cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task ClearScriptCallbackBindingsAsync(CancellationToken cancellationToken = default)
    {
        await this.ChangeAsync(() => this.RemoveAllBindingsAsync(cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task ClearAllAsync(CancellationToken cancellationToken = default)
    {
        await this.ChangeAsync(() => this.RemoveEverythingAsync(cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task ResetAsync(CancellationToken cancellationToken = default)
    {
        await this.StopEventMonitoringAsync().ConfigureAwait(false);
        await this.ClearAllAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    [Obsolete("Use StartEventMonitoringAsync instead.")]
    public Task StartEventMonitoring()
    {
        return this.StartEventMonitoringAsync();
    }

    /// <inheritdoc/>
    [Obsolete("Use StopEventMonitoringAsync instead.")]
    public void StopEventMonitoring()
    {
        _ = this.StopEventMonitoringAsync();
    }

    /// <inheritdoc/>
    [Obsolete("Use EnableDomMutationMonitoringAsync instead.")]
    public Task EnableDomMutationMonitoring()
    {
        return this.EnableDomMutationMonitoringAsync();
    }

    /// <inheritdoc/>
    [Obsolete("Use DisableDomMutationMonitoringAsync instead.")]
    public Task DisableDomMutationMonitoring()
    {
        return this.DisableDomMutationMonitoringAsync();
    }

    /// <inheritdoc/>
    [Obsolete("Use AddInitializationScriptAsync instead.")]
    public Task<InitializationScript> AddInitializationScript(string scriptName, [StringSyntax(StringSyntaxConstants.JavaScript)] string script)
    {
        return this.AddInitializationScriptAsync(scriptName, script);
    }

    /// <inheritdoc/>
    [Obsolete("Use RemoveInitializationScriptAsync instead.")]
    public Task RemoveInitializationScript(string scriptName)
    {
        return this.RemoveInitializationScriptAsync(scriptName);
    }

    /// <inheritdoc/>
    [Obsolete("Use ClearInitializationScriptsAsync instead.")]
    public Task ClearInitializationScripts()
    {
        return this.ClearInitializationScriptsAsync();
    }

    /// <inheritdoc/>
    [Obsolete("Use PinScriptAsync instead.")]
    public Task<PinnedScript> PinScript([StringSyntax(StringSyntaxConstants.JavaScript)] string script)
    {
        return this.PinScriptAsync(script);
    }

    /// <inheritdoc/>
    [Obsolete("Use UnpinScriptAsync instead.")]
    public Task UnpinScript(PinnedScript script)
    {
        return this.UnpinScriptAsync(script);
    }

    /// <inheritdoc/>
    [Obsolete("Use AddScriptCallbackBindingAsync instead.")]
    public Task AddScriptCallbackBinding(string bindingName)
    {
        return this.AddScriptCallbackBindingAsync(bindingName);
    }

    /// <inheritdoc/>
    [Obsolete("Use RemoveScriptCallbackBindingAsync instead.")]
    public Task RemoveScriptCallbackBinding(string bindingName)
    {
        return this.RemoveScriptCallbackBindingAsync(bindingName);
    }

    /// <inheritdoc/>
    [Obsolete("Use ClearScriptCallbackBindingsAsync instead.")]
    public Task ClearScriptCallbackBindings()
    {
        return this.ClearScriptCallbackBindingsAsync();
    }

    /// <inheritdoc/>
    [Obsolete("Use ClearAllAsync instead.")]
    public Task ClearAll()
    {
        return this.ClearAllAsync();
    }

    /// <inheritdoc/>
    [Obsolete("Use ResetAsync instead.")]
    public Task Reset()
    {
        return this.ResetAsync();
    }

    /// <summary>
    /// Releases all resources associated with this <see cref="JavaScriptEngine"/>.
    /// </summary>
    public void Dispose()
    {
        this.Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Asynchronously releases all resources associated with this <see cref="JavaScriptEngine"/>.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async ValueTask DisposeAsync()
    {
        await this.DisposeAsyncCore().ConfigureAwait(false);
        this.Dispose(false);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases all resources associated with this <see cref="JavaScriptEngine"/>.
    /// </summary>
    /// <param name="disposing"><see langword="true"/> if the Dispose method was explicitly called; otherwise, <see langword="false"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            Task.Run(() => this.DisposeAsyncCore().AsTask()).GetAwaiter().GetResult();
        }
    }

    /// <summary>
    /// Asynchronously releases all resources associated with this <see cref="JavaScriptEngine"/>.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (this.isDisposed)
        {
            return;
        }

        this.isDisposed = true;
        this.scriptEvents?.Dispose();
        if (this.session is null || this.session != this.FindSession())
        {
            // Nothing was added, or it went away with the session.
            return;
        }

        try
        {
            await this.ChangeAsync(() => this.RemoveEverythingAsync(CancellationToken.None), CancellationToken.None).ConfigureAwait(false);
        }
        catch (WebDriverException)
        {
            // The session is ending.
        }
    }

    private BiDiSession? FindSession()
    {
        return ((BiDiCommandExecutor.Unwrap(this.driver) as IHasCommandExecutor)?.CommandExecutor as BiDiCommandExecutor)?.Session;
    }

    /// <summary>
    /// Makes one change at a time, because the order in which scripts are added matters.
    /// </summary>
    private async Task ChangeAsync(Func<Task> change, CancellationToken cancellationToken)
    {
        await this.changeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            this.UseSession();
            await change().ConfigureAwait(false);
        }
        catch (BiDiCommandException ex)
        {
            throw new WebDriverException($"The browser did not run a script in time: {ex.Message}", ex);
        }
        catch (WebDriverBiDiException ex)
        {
            throw new WebDriverException($"The browser could not change the scripts that it runs in pages: {ex.Message}", ex);
        }
        finally
        {
            this.changeLock.Release();
        }
    }

    private void UseSession()
    {
        if (this.session is not null)
        {
            return;
        }

        this.session = this.FindSession() ?? throw new WebDriverException("JavaScriptEngine needs a session that uses WebDriver BiDi.");
        this.installer = new PageInstaller(this.session);
        this.scriptEvents = new ScriptEvents(this.session);
        this.scriptEvents.CallbackExecuted.AddObserver(e => this.JavaScriptCallbackExecuted?.Invoke(this, e));
        this.scriptEvents.ExceptionThrown.AddObserver(e => this.JavaScriptExceptionThrown?.Invoke(this, e));
        this.scriptEvents.ConsoleApiCalled.AddObserver(e => this.JavaScriptConsoleApiCalled?.Invoke(this, e));
        this.scriptEvents.AttributeChanged.AddObserver(this.OnAttributeChanged);
    }

    private void OnAttributeChanged(DomMutationData data)
    {
        data.Element = (BiDiCommandExecutor.Unwrap(this.driver) as WebDriver)?.CreateElement(data.TargetId);
        this.DomMutated?.Invoke(this, new DomMutatedEventArgs(data));
    }

    /// <summary>
    /// Adds the initialization scripts again. Browsers run scripts in the order they were added, and these may use a
    /// binding that has just been added.
    /// </summary>
    private async Task MoveScriptsAfterBindingsAsync(CancellationToken cancellationToken)
    {
        foreach (InitializationScript script in this.initializationScripts)
        {
            // In this order, a page that opens meanwhile runs the script twice rather than not at all.
            string earlierId = this.initializationScriptIds[script.ScriptName];
            this.initializationScriptIds[script.ScriptName] = await this.installer!.AddPreloadScriptAsync(PageScripts.RunAtTopLevel(script.ScriptSource), null, null, cancellationToken).ConfigureAwait(false);
            await this.installer.RemovePreloadScriptAsync(earlierId, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task StopObservingAttributesAsync(CancellationToken cancellationToken)
    {
        if (this.attributeObserverId is { } id)
        {
            await this.installer!.RemovePreloadScriptAsync(id, cancellationToken).ConfigureAwait(false);
            this.attributeObserverId = null;
            await this.installer.RunInOpenPagesAsync(PageScripts.StopObservingAttributes(this.scriptEvents!.AttributeChannel), null, PageScripts.Sandbox, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RemoveScriptAsync(string scriptName, CancellationToken cancellationToken)
    {
        if (this.initializationScriptIds.TryGetValue(scriptName, out string? id))
        {
            await this.installer!.RemovePreloadScriptAsync(id, cancellationToken).ConfigureAwait(false);
            this.initializationScriptIds.Remove(scriptName);
            this.initializationScripts.RemoveAll(script => script.ScriptName == scriptName);
        }
    }

    private async Task RemovePinAsync(PinnedScript script, CancellationToken cancellationToken)
    {
        if (this.pinnedScripts.ContainsKey(script.Handle))
        {
            await this.installer!.RemovePreloadScriptAsync(script.ScriptId, cancellationToken).ConfigureAwait(false);
            this.pinnedScripts.Remove(script.Handle);
            await this.installer.RunInOpenPagesAsync(script.MakeRemovalScript(), null, null, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RemoveBindingAsync(string bindingName, CancellationToken cancellationToken)
    {
        if (this.bindingIds.TryGetValue(bindingName, out string? id))
        {
            this.scriptEvents!.RemoveBinding(this.bindingChannels[bindingName]);
            await this.installer!.RemovePreloadScriptAsync(id, cancellationToken).ConfigureAwait(false);
            this.bindingIds.Remove(bindingName);
            this.bindingChannels.Remove(bindingName);
            this.bindings.Remove(bindingName);
        }
    }

    private async Task RemoveAllScriptsAsync(CancellationToken cancellationToken)
    {
        foreach (InitializationScript script in this.InitializationScripts)
        {
            await this.RemoveScriptAsync(script.ScriptName, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RemoveAllBindingsAsync(CancellationToken cancellationToken)
    {
        foreach (string bindingName in this.ScriptCallbackBindings)
        {
            await this.RemoveBindingAsync(bindingName, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RemoveEverythingAsync(CancellationToken cancellationToken)
    {
        foreach (PinnedScript script in this.pinnedScripts.Values.ToList())
        {
            await this.RemovePinAsync(script, cancellationToken).ConfigureAwait(false);
        }

        await this.RemoveAllScriptsAsync(cancellationToken).ConfigureAwait(false);
        await this.RemoveAllBindingsAsync(cancellationToken).ConfigureAwait(false);
        await this.StopObservingAttributesAsync(cancellationToken).ConfigureAwait(false);
    }
}
