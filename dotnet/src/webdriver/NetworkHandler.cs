// <copyright file="NetworkHandler.cs" company="Selenium Committers">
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
/// Identifies a handler that was added to an <see cref="INetwork"/>, so that it can be removed. Disposing it removes
/// it.
/// </summary>
public sealed class NetworkHandler : IAsyncDisposable
{
    private int isDisposed;

    internal NetworkHandler()
    {
    }

    /// <summary>
    /// Gets or sets what removes the handler.
    /// </summary>
    internal Func<Task>? Remover { get; set; }

    /// <summary>
    /// Removes the handler, if it has not been removed already. Events it is already handling are not affected.
    /// </summary>
    /// <returns>A task that completes when it has been removed.</returns>
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref this.isDisposed, 1) == 1 || this.Remover is not { } remove)
        {
            return;
        }

        try
        {
            await remove().ConfigureAwait(false);
        }
        catch (ArgumentException)
        {
            // It was removed already.
        }
    }
}
