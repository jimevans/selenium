// <copyright file="NetworkSubscriptions.cs" company="Selenium Committers">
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

using WebDriverBiDi.Session;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Subscribes to network events when they are first needed, and stays subscribed for the rest of the session.
/// </summary>
internal sealed class NetworkSubscriptions
{
    private readonly BiDiSession session;
    private readonly SemaphoreSlim subscriptionLock = new(1, 1);
    private readonly HashSet<string> subscribed = [];

    public NetworkSubscriptions(BiDiSession session)
    {
        this.session = session;
    }

    /// <summary>
    /// Makes sure that the session receives an event.
    /// </summary>
    /// <param name="eventName">The name of the event.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the session receives the event.</returns>
    public async Task EnsureAsync(string eventName, CancellationToken cancellationToken)
    {
        await this.subscriptionLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!this.subscribed.Contains(eventName))
            {
                await this.session.Connection.Session.SubscribeAsync(new SubscribeCommandParameters(eventName), null, cancellationToken).ConfigureAwait(false);
                this.subscribed.Add(eventName);
            }
        }
        finally
        {
            this.subscriptionLock.Release();
        }
    }
}
