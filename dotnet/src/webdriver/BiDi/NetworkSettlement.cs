// <copyright file="NetworkSettlement.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Makes sure that an event is settled once at most, and not after its handlers have run.
/// </summary>
internal sealed class NetworkSettlement
{
    private readonly object settlementLock = new();
    private NetworkDisposition disposition = NetworkDisposition.None;
    private bool isClosed;

    /// <summary>
    /// Records what a handler decided.
    /// </summary>
    /// <param name="decision">The decision.</param>
    /// <exception cref="InvalidOperationException">If it is too late to decide.</exception>
    public void Settle(NetworkDisposition decision)
    {
        lock (this.settlementLock)
        {
            if (this.isClosed)
            {
                throw new InvalidOperationException("The handlers for this event have finished, so it can no longer be settled.");
            }

            if (this.disposition != NetworkDisposition.None)
            {
                throw new InvalidOperationException("This event has already been settled.");
            }

            this.disposition = decision;
        }
    }

    /// <summary>
    /// Gets the decision so far.
    /// </summary>
    /// <returns>The decision, or <see cref="NetworkDisposition.None"/>.</returns>
    public NetworkDisposition GetDecision()
    {
        lock (this.settlementLock)
        {
            return this.disposition;
        }
    }

    /// <summary>
    /// Stops accepting decisions.
    /// </summary>
    /// <returns>The final decision, or <see cref="NetworkDisposition.None"/>.</returns>
    public NetworkDisposition Close()
    {
        lock (this.settlementLock)
        {
            this.isClosed = true;
            return this.disposition;
        }
    }
}
