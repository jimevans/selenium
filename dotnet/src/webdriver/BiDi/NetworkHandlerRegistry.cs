// <copyright file="NetworkHandlerRegistry.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Internal.Logging;
using WebDriverBiDi;
using WebDriverBiDi.Network;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Holds the network handlers of one kind, and finds those that an event is for.
/// </summary>
/// <typeparam name="TEvent">The type of event that the handlers take.</typeparam>
/// <remarks>
/// Each handler has an intercept of its own, so that the browser does all the matching: an event names the intercepts
/// that it matched.
/// </remarks>
internal sealed class NetworkHandlerRegistry<TEvent>
{
    /// <summary>
    /// The largest request body to keep, in bytes.
    /// </summary>
    private const ulong MaximumBodySize = 10_000_000;

    private static readonly ILogger _logger = Log.GetLogger(typeof(NetworkHandlerRegistry<TEvent>));

    private readonly BiDiSession session;
    private readonly InterceptPhase phase;
    private readonly object registryLock = new();
    private readonly List<NetworkRegistration<TEvent>> registrations = [];
    private readonly HashSet<string> retiredIntercepts = [];
    private long nextOrder;
    private int pendingAdditions;
    private TaskCompletionSource<bool> additionsFinished = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Initializes a new instance of the <see cref="NetworkHandlerRegistry{TEvent}"/> class.
    /// </summary>
    /// <param name="session">The session.</param>
    /// <param name="phase">When the browser pauses a request for these handlers.</param>
    public NetworkHandlerRegistry(BiDiSession session, InterceptPhase phase)
    {
        this.session = session;
        this.phase = phase;
    }

    /// <summary>
    /// Adds a handler. The session must already receive the events it is for.
    /// </summary>
    /// <param name="callback">The handler.</param>
    /// <param name="options">What the handler is for.</param>
    /// <param name="cancellationToken">A token that cancels adding it, until the browser has been asked to pause traffic.</param>
    /// <returns>What to remove the handler with.</returns>
    public async Task<NetworkHandler> AddAsync(Func<TEvent, Task> callback, NetworkHandlerOptions options, CancellationToken cancellationToken)
    {
        AddInterceptCommandParameters command = new(this.phase);
        command.UrlPatterns.AddRange(options.UrlPatterns.Select(NetworkConverter.CreateUrlPattern));
        if (options.WindowHandle is not null)
        {
            command.BrowsingContextIds.Add(options.WindowHandle);
        }

        long order;
        lock (this.registryLock)
        {
            order = this.nextOrder++;
            this.pendingAdditions++;
        }

        string? collector = null;
        try
        {
            if (options is RequestHandlerOptions { CollectBody: true })
            {
                AddDataCollectorCommandParameters collection = new(MaximumBodySize, DataType.Request);
                collector = (await this.session.Connection.Network.AddDataCollectorAsync(collection, null, cancellationToken).ConfigureAwait(false)).CollectorId;
            }

            // Giving up on this could leave traffic paused for a handler that does not exist.
            cancellationToken.ThrowIfCancellationRequested();
            string intercept = (await this.session.Connection.Network.AddInterceptAsync(command).ConfigureAwait(false)).InterceptId;
            NetworkRegistration<TEvent> registration = new(new NetworkHandler(), order, callback, intercept, collector, options.UserContext);
            lock (this.registryLock)
            {
                this.registrations.Add(registration);
            }

            return registration.Handle;
        }
        catch
        {
            await this.RemoveCollectorAsync(collector).ConfigureAwait(false);
            throw;
        }
        finally
        {
            this.FinishAddition();
        }
    }

    /// <summary>
    /// Removes a handler.
    /// </summary>
    /// <param name="handler">What identifies the handler.</param>
    /// <returns>A task whose result is <see langword="false"/> if there is no such handler.</returns>
    public async Task<bool> RemoveAsync(NetworkHandler handler)
    {
        NetworkRegistration<TEvent>? registration;
        lock (this.registryLock)
        {
            registration = this.registrations.Find(r => r.Handle == handler);
            if (registration is null)
            {
                return false;
            }

            this.Retire(registration);
        }

        await this.RemoveFromBrowserAsync(registration).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Removes every handler.
    /// </summary>
    /// <returns>A task that completes when they have been removed.</returns>
    public async Task ClearAsync()
    {
        List<NetworkRegistration<TEvent>> removed;
        lock (this.registryLock)
        {
            removed = [.. this.registrations];
            removed.ForEach(this.Retire);
        }

        foreach (NetworkRegistration<TEvent> registration in removed)
        {
            await this.RemoveFromBrowserAsync(registration).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Finds the handlers that a paused event is for.
    /// </summary>
    /// <param name="networkEvent">The event.</param>
    /// <returns>The handlers, with the last one added first, or <see langword="null"/> if nothing here paused the
    /// event, which must then be left to whoever did.</returns>
    public async Task<IReadOnlyList<NetworkRegistration<TEvent>>?> FindAsync(BaseNetworkEventArgs networkEvent)
    {
        IList<string> intercepts = networkEvent.InterceptIds ?? [];
        while (true)
        {
            Task additions;
            lock (this.registryLock)
            {
                bool isKnown = intercepts.All(id => this.retiredIntercepts.Contains(id) || this.registrations.Exists(r => r.InterceptId == id));
                if (isKnown || this.pendingAdditions == 0)
                {
                    return this.FindKnown(intercepts, networkEvent.UserContextId);
                }

                additions = this.additionsFinished.Task;
            }

            // The browser can pause a request for a handler before it has answered the command that added the handler.
            await additions.ConfigureAwait(false);
        }
    }

    private List<NetworkRegistration<TEvent>>? FindKnown(IList<string> intercepts, string? userContext)
    {
        List<NetworkRegistration<TEvent>> found = this.registrations.FindAll(r => intercepts.Contains(r.InterceptId));
        if (found.Count == 0 && !intercepts.Any(this.retiredIntercepts.Contains))
        {
            return null;
        }

        // BiDi can limit an intercept to windows but not to a user context, so traffic of others is paused too.
        return found.Where(r => r.UserContext is null || r.UserContext == userContext).OrderByDescending(r => r.Order).ToList();
    }

    private void FinishAddition()
    {
        TaskCompletionSource<bool>? finished = null;
        lock (this.registryLock)
        {
            this.pendingAdditions--;
            finished = this.additionsFinished;
            this.additionsFinished = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        finished.TrySetResult(true);
    }

    private void Retire(NetworkRegistration<TEvent> registration)
    {
        // Events that the browser paused before the intercept was removed still have to be let go.
        this.retiredIntercepts.Add(registration.InterceptId);
        this.registrations.Remove(registration);
    }

    private async Task RemoveFromBrowserAsync(NetworkRegistration<TEvent> registration)
    {
        await this.session.Connection.Network.RemoveInterceptAsync(new RemoveInterceptCommandParameters(registration.InterceptId)).ConfigureAwait(false);
        await this.RemoveCollectorAsync(registration.CollectorId).ConfigureAwait(false);
    }

    private async Task RemoveCollectorAsync(string? collectorId)
    {
        if (collectorId is null)
        {
            return;
        }

        try
        {
            await this.session.Connection.Network.RemoveDataCollectorAsync(new RemoveDataCollectorCommandParameters(collectorId)).ConfigureAwait(false);
        }
        catch (WebDriverBiDiException ex)
        {
            _logger.Debug($"A collector of request bodies was not removed: {ex.Message}");
        }
    }
}
