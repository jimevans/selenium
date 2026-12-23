// <copyright file="EventRecorder.cs" company="Selenium Committers">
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

using System.Runtime.CompilerServices;

namespace OpenQA.Selenium;

/// <summary>
/// Keeps the events it is given, so that code can read them later rather than handle them as they arrive.
/// </summary>
/// <typeparam name="TEventArgs">The type of event it keeps.</typeparam>
/// <remarks>
/// <para>Register <see cref="Add"/> as the handler of an event, for example with
/// <see cref="ObservableEvent{TEventArgs}.AddObserver(Func{TEventArgs, Task})"/>. The recorder keeps every event until
/// it is read, without limit, so dispose of it, or of its registration, when it is no longer needed.</para>
/// <para><see cref="TakeAll"/>, <see cref="ReadAllAsync"/> and <see cref="WaitForAsync"/> each remove the events
/// they return, so they compete for events: an event that one of them returns, the others never see.</para>
/// <para>An event that refers to elements keeps those references, which become stale if their page changes before
/// the event is read.</para>
/// <para>A recorder cannot keep network events that a handler can settle, such as <see cref="InterceptedRequest"/>:
/// by the time the event is read, the browser has already continued it, so it can no longer be settled. Record the
/// events of the network API's monitoring handlers instead.</para>
/// </remarks>
public sealed class EventRecorder<TEventArgs> : IDisposable, IAsyncDisposable
{
    private static readonly Type[] SettleableEvents = [typeof(InterceptedRequest), typeof(InterceptedResponse), typeof(AuthenticationChallenge)];

    private readonly object recorderLock = new();
    private readonly List<TEventArgs> events = [];
    private TaskCompletionSource<bool> eventAdded = NewSignal();
    private bool isStopped;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventRecorder{TEventArgs}"/> class.
    /// </summary>
    /// <exception cref="NotSupportedException">If <typeparamref name="TEventArgs"/> is a network event that a handler
    /// can settle.</exception>
    public EventRecorder()
    {
        if (Array.Exists(SettleableEvents, type => typeof(TEventArgs) == type))
        {
            throw new NotSupportedException($"A recorder cannot keep {typeof(TEventArgs).Name} events, which can no longer be settled once the browser has continued them. Record the events of the network API's monitoring handlers instead.");
        }
    }

    /// <summary>
    /// Keeps an event. This is the handler to register with an event.
    /// </summary>
    /// <param name="eventArgs">The event.</param>
    /// <returns>A task that has already completed: keeping an event does not wait for anything.</returns>
    /// <exception cref="NotSupportedException">If the event is a network event that a handler can settle.</exception>
    /// <remarks>An event given after the recorder is disposed is ignored.</remarks>
    public Task Add(TEventArgs eventArgs)
    {
        if (eventArgs is not null && Array.IndexOf(SettleableEvents, eventArgs.GetType()) >= 0)
        {
            throw new NotSupportedException($"A recorder cannot keep {eventArgs.GetType().Name} events, which can no longer be settled once the browser has continued them.");
        }

        TaskCompletionSource<bool> added;
        lock (this.recorderLock)
        {
            if (this.isStopped)
            {
                return Task.CompletedTask;
            }

            this.events.Add(eventArgs);
            added = this.eventAdded;
            this.eventAdded = NewSignal();
        }

        added.TrySetResult(true);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Removes and returns the events kept so far.
    /// </summary>
    /// <returns>The events, in the order they were given.</returns>
    public IReadOnlyList<TEventArgs> TakeAll()
    {
        lock (this.recorderLock)
        {
            List<TEventArgs> taken = [.. this.events];
            this.events.Clear();
            return taken;
        }
    }

    /// <summary>
    /// Removes and returns each event as it is kept, starting with those already kept, until the recorder is
    /// disposed.
    /// </summary>
    /// <param name="cancellationToken">A token that stops reading.</param>
    /// <returns>The events, in the order they were given.</returns>
    public async IAsyncEnumerable<TEventArgs> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        while (true)
        {
            bool hasEvent = false;
            bool isFinished = false;
            TEventArgs next = default!;
            Task added = Task.CompletedTask;
            lock (this.recorderLock)
            {
                if (this.events.Count > 0)
                {
                    hasEvent = true;
                    next = this.events[0];
                    this.events.RemoveAt(0);
                }
                else if (this.isStopped)
                {
                    isFinished = true;
                }
                else
                {
                    added = this.eventAdded.Task;
                }
            }

            if (hasEvent)
            {
                yield return next;
            }
            else if (isFinished)
            {
                yield break;
            }
            else
            {
                await WaitAsync(added, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Waits for an event that matches a condition, and removes and returns it. Events kept earlier that do not match
    /// are left for other readers.
    /// </summary>
    /// <param name="condition">The condition the event must meet. It must be quick, and must not use the recorder,
    /// because no event can be kept while it runs.</param>
    /// <param name="timeout">How long to wait.</param>
    /// <param name="cancellationToken">A token that stops waiting.</param>
    /// <returns>A task whose result is the event.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="condition"/> is <see langword="null"/>.</exception>
    /// <exception cref="WebDriverTimeoutException">If no such event is kept within <paramref name="timeout"/>.</exception>
    /// <exception cref="ObjectDisposedException">If the recorder is disposed before such an event is kept.</exception>
    public async Task<TEventArgs> WaitForAsync(Func<TEventArgs, bool> condition, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(condition);
        using CancellationTokenSource timeoutSource = new(timeout);
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);
        while (true)
        {
            Task added;
            lock (this.recorderLock)
            {
                // The condition runs under the lock, so that no other reader can take the event it matches meanwhile.
                for (int index = 0; index < this.events.Count; index++)
                {
                    if (condition(this.events[index]))
                    {
                        TEventArgs found = this.events[index];
                        this.events.RemoveAt(index);
                        return found;
                    }
                }

                if (this.isStopped)
                {
                    throw new ObjectDisposedException(this.GetType().Name, "The recorder was disposed before an event met the condition.");
                }

                added = this.eventAdded.Task;
            }

            try
            {
                await WaitAsync(added, linked.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (timeoutSource.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                throw new WebDriverTimeoutException($"No event met the condition within {timeout.TotalSeconds} seconds.");
            }
        }
    }

    /// <summary>
    /// Stops keeping events. Events already kept can still be taken, and reading ends once they have been.
    /// </summary>
    public void Dispose()
    {
        TaskCompletionSource<bool> added;
        lock (this.recorderLock)
        {
            this.isStopped = true;
            added = this.eventAdded;
        }

        added.TrySetResult(false);
    }

    /// <summary>
    /// Stops keeping events. See <see cref="Dispose"/>.
    /// </summary>
    /// <returns>A task that has already completed.</returns>
    public ValueTask DisposeAsync()
    {
        this.Dispose();
        return default;
    }

    private static TaskCompletionSource<bool> NewSignal()
    {
        return new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private static async Task WaitAsync(Task task, CancellationToken cancellationToken)
    {
        TaskCompletionSource<bool> cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using (cancellationToken.Register(() => cancelled.TrySetResult(true)))
        {
            await Task.WhenAny(task, cancelled.Task).ConfigureAwait(false);
        }

        cancellationToken.ThrowIfCancellationRequested();
    }
}
