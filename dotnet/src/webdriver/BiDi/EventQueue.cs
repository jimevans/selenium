// <copyright file="EventQueue.cs" company="Selenium Committers">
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

using System.Diagnostics;
using OpenQA.Selenium.Internal.Telemetry;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Runs the user's event handlers one at a time, in the order the events arrived. They must not run on the thread that
/// delivers events, because the commands that they send depend on it.
/// </summary>
internal sealed class EventQueue
{
    private readonly Action<Exception> reportError;
    private readonly object queueLock = new();
    private Task queue = Task.CompletedTask;
    private bool isActive;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventQueue"/> class, which ignores events until it is started.
    /// </summary>
    /// <param name="reportError">What to do with an exception from a handler.</param>
    public EventQueue(Action<Exception> reportError)
    {
        this.reportError = reportError;
    }

    /// <summary>
    /// Starts accepting events.
    /// </summary>
    public void Start()
    {
        lock (this.queueLock)
        {
            this.isActive = true;
        }
    }

    /// <summary>
    /// Stops accepting events.
    /// </summary>
    /// <returns>A task that completes when the events already accepted have been handled.</returns>
    public Task StopAsync()
    {
        lock (this.queueLock)
        {
            this.isActive = false;
            return this.queue;
        }
    }

    /// <summary>
    /// Adds an event, if events are being accepted.
    /// </summary>
    /// <param name="name">The name of the event, for tracing.</param>
    /// <param name="handle">Runs the handlers, which can be asynchronous.</param>
    public void Add(string name, Func<Task> handle)
    {
        lock (this.queueLock)
        {
            if (this.isActive)
            {
                this.queue = this.queue.ContinueWith(_ => this.RunAsync(name, handle), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default).Unwrap();
            }
        }
    }

    private async Task RunAsync(string name, Func<Task> handle)
    {
        // Each event is traced on its own, not as part of whatever was being traced when the session connected. A change
        // made in an asynchronous method does not reach its caller, so nothing else loses the current activity.
        Activity.Current = null;
        using Activity? activity = SeleniumActivitySource.Instance.StartActivity(name, ActivityKind.Consumer);
        try
        {
            await handle().ConfigureAwait(false);
            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        catch (Exception ex)
        {
            // Only the type: the message can carry content from the page or the user.
            activity?.SetStatus(ActivityStatusCode.Error, ex.GetType().Name);
            this.reportError(ex);
        }
    }
}
