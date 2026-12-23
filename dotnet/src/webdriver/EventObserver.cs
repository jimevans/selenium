// <copyright file="EventObserver.cs" company="Selenium Committers">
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
/// An observer registered with an <see cref="ObservableEvent{TEventArgs}"/>. Disposing it removes it.
/// </summary>
public sealed class EventObserver : IDisposable, IAsyncDisposable
{
    private readonly Action remove;
    private int isRemoved;

    internal EventObserver(Action remove)
    {
        this.remove = remove;
    }

    /// <summary>
    /// Removes the observer, so that it is not notified of later events. An event already being raised can still
    /// notify it. Removing it again does nothing.
    /// </summary>
    public void Unobserve()
    {
        if (Interlocked.Exchange(ref this.isRemoved, 1) == 0)
        {
            this.remove();
        }
    }

    /// <summary>
    /// Removes the observer. See <see cref="Unobserve"/>.
    /// </summary>
    public void Dispose()
    {
        this.Unobserve();
    }

    /// <summary>
    /// Removes the observer. See <see cref="Unobserve"/>.
    /// </summary>
    /// <returns>A task that has already completed, because removing an observer does not wait for anything.</returns>
    public ValueTask DisposeAsync()
    {
        this.Unobserve();
        return default;
    }
}
