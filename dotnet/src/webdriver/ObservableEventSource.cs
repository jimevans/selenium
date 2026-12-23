// <copyright file="ObservableEventSource.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium;

/// <summary>
/// Raises an <see cref="ObservableEvent{TEventArgs}"/>. Whatever raises an event keeps the source, and hands out
/// only its <see cref="Event"/>, so that only it can raise the event.
/// </summary>
/// <typeparam name="TEventArgs">The type of data the event carries.</typeparam>
public sealed class ObservableEventSource<TEventArgs>
{
    /// <summary>
    /// Gets the event, which observers register with.
    /// </summary>
    public ObservableEvent<TEventArgs> Event { get; } = new();

    /// <summary>
    /// Notifies every observer of the event, one at a time, in the order they were added.
    /// </summary>
    /// <param name="eventArgs">The data of the event.</param>
    /// <param name="cancellationToken">A token that stops notifying the observers not yet notified.</param>
    /// <returns>A task that completes when every observer has been notified.</returns>
    /// <exception cref="Exception">The exception a handler threw, or an <see cref="AggregateException"/> if more
    /// than one threw. Every observer is notified even so.</exception>
    public Task NotifyAsync(TEventArgs eventArgs, CancellationToken cancellationToken = default)
    {
        return this.Event.NotifyAsync(eventArgs, cancellationToken);
    }
}
