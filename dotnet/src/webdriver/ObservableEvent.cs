// <copyright file="ObservableEvent.cs" company="Selenium Committers">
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

using System.Runtime.ExceptionServices;

namespace OpenQA.Selenium;

/// <summary>
/// An event that observers can register with. Unlike a .NET <see langword="event"/>, its handlers can be
/// asynchronous, and their exceptions are not lost.
/// </summary>
/// <typeparam name="TEventArgs">The type of data the event carries.</typeparam>
/// <remarks>
/// <para>Observers are notified one at a time, in the order they were added. Each handler that returns a task is
/// awaited before the next is called.</para>
/// <para>Whatever raises the event decides what happens to an exception a handler throws, and documents it. An
/// event raised during a call is generally thrown to the caller; one raised by the browser is generally logged.</para>
/// </remarks>
public sealed class ObservableEvent<TEventArgs>
{
    private readonly object observerLock = new();

    // Replaced as a whole whenever an observer is added or removed, so that notifying can read it without a lock.
    private Registration[] registrations = [];

    internal ObservableEvent()
    {
    }

    /// <summary>
    /// Gets a value indicating whether any observer is registered.
    /// </summary>
    internal bool HasObservers => Volatile.Read(ref this.registrations).Length > 0;

    /// <summary>
    /// Adds an observer whose handler runs asynchronously.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <returns>The observer. Disposing it, or calling <see cref="EventObserver.Unobserve"/>, removes it.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="handler"/> is <see langword="null"/>.</exception>
    public EventObserver AddObserver(Func<TEventArgs, Task> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        Registration registration = new(handler);
        registration.Observer = new EventObserver(() => this.Remove(registration));
        lock (this.observerLock)
        {
            Registration[] updated = new Registration[this.registrations.Length + 1];
            this.registrations.CopyTo(updated, 0);
            updated[updated.Length - 1] = registration;
            Volatile.Write(ref this.registrations, updated);
        }

        return registration.Observer;
    }

    /// <summary>
    /// Adds an observer whose handler runs synchronously.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <returns>The observer. Disposing it, or calling <see cref="EventObserver.Unobserve"/>, removes it.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="handler"/> is <see langword="null"/>.</exception>
    public EventObserver AddObserver(Action<TEventArgs> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return this.AddObserver(eventArgs =>
        {
            handler(eventArgs);
            return Task.CompletedTask;
        });
    }

    /// <summary>
    /// Notifies every observer, one at a time.
    /// </summary>
    /// <param name="eventArgs">The data of the event.</param>
    /// <param name="cancellationToken">A token that stops notifying the observers not yet notified.</param>
    /// <returns>A task that completes when every observer has been notified.</returns>
    /// <exception cref="Exception">The exception a handler threw, or an <see cref="AggregateException"/> if more
    /// than one threw. Every observer is notified even so.</exception>
    internal async Task NotifyAsync(TEventArgs eventArgs, CancellationToken cancellationToken)
    {
        List<Exception>? errors = null;
        foreach (Registration registration in Volatile.Read(ref this.registrations))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                Task handled = registration.Handler(eventArgs) ?? throw new InvalidOperationException("An event handler returned a null task.");
                await handled.ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                errors ??= [];
                errors.Add(ex);
            }
        }

        if (errors is null)
        {
            return;
        }

        if (errors.Count == 1)
        {
            // Keeps the stack trace of the handler that threw.
            ExceptionDispatchInfo.Capture(errors[0]).Throw();
        }

        throw new AggregateException("More than one event handler threw an exception.", errors);
    }

    private void Remove(Registration registration)
    {
        lock (this.observerLock)
        {
            int index = Array.IndexOf(this.registrations, registration);
            if (index < 0)
            {
                return;
            }

            Registration[] updated = new Registration[this.registrations.Length - 1];
            Array.Copy(this.registrations, 0, updated, 0, index);
            Array.Copy(this.registrations, index + 1, updated, index, updated.Length - index);
            Volatile.Write(ref this.registrations, updated);
        }
    }

    private sealed class Registration
    {
        public Registration(Func<TEventArgs, Task> handler)
        {
            this.Handler = handler;
        }

        public Func<TEventArgs, Task> Handler { get; }

        public EventObserver? Observer { get; set; }
    }
}
