// <copyright file="ScriptHandler.cs" company="Selenium Committers">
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
/// Identifies a handler that was added to an <see cref="IScript"/>, so that it can be removed. Disposing it removes
/// it.
/// </summary>
public sealed class ScriptHandler : IAsyncDisposable
{
    private readonly Func<Task> remove;
    private int isRemoved;

    internal ScriptHandler(string kind, Func<Task> remove)
    {
        this.Kind = kind;
        this.remove = remove;
    }

    /// <summary>
    /// Gets the kind of handler, which its remover must match.
    /// </summary>
    internal string Kind { get; }

    /// <summary>
    /// Removes the handler, if it has not been removed already.
    /// </summary>
    /// <returns>A task that completes when it has been removed.</returns>
    public async ValueTask DisposeAsync()
    {
        if (!this.IsRemoved)
        {
            await this.RemoveAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Gets a value indicating whether the handler has been removed.
    /// </summary>
    internal bool IsRemoved => Volatile.Read(ref this.isRemoved) == 1;

    /// <summary>
    /// Removes the handler.
    /// </summary>
    /// <returns>A task that completes when it has been removed, whose result is whether this call removed it.</returns>
    internal async Task<bool> RemoveAsync()
    {
        if (Interlocked.Exchange(ref this.isRemoved, 1) == 1)
        {
            return false;
        }

        await this.remove().ConfigureAwait(false);
        return true;
    }
}
