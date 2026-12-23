// <copyright file="NetworkObserver.cs" company="Selenium Committers">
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
using WebDriverBiDi.Network;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Runs the monitoring handlers, which watch network traffic without pausing it.
/// </summary>
/// <remarks>
/// An exception a monitoring handler throws is logged, not thrown: like the script handlers of record 17776, they only
/// watch, and must not fail the session.
/// </remarks>
internal sealed class NetworkObserver
{
    private static readonly ILogger _logger = Log.GetLogger<NetworkObserver>();

    private readonly BiDiSession session;
    private readonly EventQueue events = new(ReportError);
    private readonly Monitors<NetworkRequestInfo> requestsSent = new(request => request);
    private readonly Monitors<ReceivedResponse> responsesReceived = new(response => response.Request);

    public NetworkObserver(BiDiSession session)
    {
        this.session = session;
        this.events.Start();
        session.Connection.Network.OnBeforeRequestSent.AddObserver(this.ReportRequest);
        session.Connection.Network.OnResponseCompleted.AddObserver(this.ReportResponse);
    }

    /// <summary>
    /// Adds a handler for requests the browser sends.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">Which traffic to watch.</param>
    /// <returns>The handle of the handler.</returns>
    public NetworkHandler AddRequestSentHandler(Func<NetworkRequestInfo, Task> handler, NetworkMonitorOptions options)
    {
        return this.requestsSent.Add(handler, options);
    }

    /// <summary>
    /// Removes a handler for requests the browser sends.
    /// </summary>
    /// <param name="handler">The handle of the handler.</param>
    /// <returns><see langword="true"/> if it was a handler for requests sent that had not been removed.</returns>
    public bool RemoveRequestSentHandler(NetworkHandler handler)
    {
        return this.requestsSent.Remove(handler);
    }

    /// <summary>
    /// Removes every handler for requests the browser sends.
    /// </summary>
    public void ClearRequestSentHandlers()
    {
        this.requestsSent.Clear();
    }

    /// <summary>
    /// Adds a handler for responses the browser receives.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="options">Which traffic to watch.</param>
    /// <returns>The handle of the handler.</returns>
    public NetworkHandler AddResponseReceivedHandler(Func<ReceivedResponse, Task> handler, NetworkMonitorOptions options)
    {
        return this.responsesReceived.Add(handler, options);
    }

    /// <summary>
    /// Removes a handler for responses the browser receives.
    /// </summary>
    /// <param name="handler">The handle of the handler.</param>
    /// <returns><see langword="true"/> if it was a handler for responses received that had not been removed.</returns>
    public bool RemoveResponseReceivedHandler(NetworkHandler handler)
    {
        return this.responsesReceived.Remove(handler);
    }

    /// <summary>
    /// Removes every handler for responses the browser receives.
    /// </summary>
    public void ClearResponseReceivedHandlers()
    {
        this.responsesReceived.Clear();
    }

    private static void ReportError(Exception error)
    {
        _logger.Warn($"A network monitoring handler failed: {error}");
    }

    private void ReportRequest(BeforeRequestSentEventArgs networkEvent)
    {
        if (this.requestsSent.HasHandlers)
        {
            this.events.Add("network.beforeRequestSent", () => this.requestsSent.NotifyAsync(NetworkConverter.ReadRequest(networkEvent, this.session.State)));
        }
    }

    private void ReportResponse(ResponseCompletedEventArgs networkEvent)
    {
        if (this.responsesReceived.HasHandlers)
        {
            this.events.Add("network.responseCompleted", () => this.responsesReceived.NotifyAsync(new ReceivedResponse(
                NetworkConverter.ReadRequest(networkEvent, this.session.State),
                NetworkConverter.ReadResponse(networkEvent.Response))));
        }
    }

    /// <summary>
    /// The monitoring handlers of one kind of event, each limited to the window or user context it was added for.
    /// </summary>
    private sealed class Monitors<TEvent>
    {
        private readonly ObservableEventSource<TEvent> source = new();
        private readonly ConcurrentDictionary<NetworkHandler, EventObserver> observers = new();
        private readonly Func<TEvent, NetworkRequestInfo> findRequest;

        public Monitors(Func<TEvent, NetworkRequestInfo> findRequest)
        {
            this.findRequest = findRequest;
        }

        public bool HasHandlers => this.source.Event.HasObservers;

        public NetworkHandler Add(Func<TEvent, Task> handler, NetworkMonitorOptions options)
        {
            string? window = options.WindowHandle;
            string? userContext = options.UserContext;
            NetworkHandler handle = new();
            this.observers[handle] = this.source.Event.AddObserver(networkEvent =>
            {
                NetworkRequestInfo request = this.findRequest(networkEvent);
                bool isInScope = (window is null || request.WindowHandle == window) && (userContext is null || request.UserContext == userContext);
                return isInScope ? handler(networkEvent) : Task.CompletedTask;
            });
            return handle;
        }

        public bool Remove(NetworkHandler handle)
        {
            if (!this.observers.TryRemove(handle, out EventObserver? observer))
            {
                return false;
            }

            observer.Unobserve();
            return true;
        }

        public void Clear()
        {
            foreach (NetworkHandler handle in this.observers.Keys)
            {
                this.Remove(handle);
            }
        }

        public Task NotifyAsync(TEvent networkEvent)
        {
            return this.source.NotifyAsync(networkEvent);
        }
    }
}
