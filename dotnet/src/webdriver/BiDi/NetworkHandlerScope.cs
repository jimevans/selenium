// <copyright file="NetworkHandlerScope.cs" company="Selenium Committers">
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
/// Tells whether code is running inside a network handler.
/// </summary>
/// <remarks>
/// The browser holds a request until its handlers have run. A command that a handler sends must therefore not wait for
/// the command in progress, which may itself be waiting for that request.
/// </remarks>
internal static class NetworkHandlerScope
{
    private static readonly AsyncLocal<bool> isActive = new();

    /// <summary>
    /// Gets a value indicating whether the calling code is running inside a network handler.
    /// </summary>
    public static bool IsActive => isActive.Value;

    /// <summary>
    /// Runs a handler.
    /// </summary>
    /// <typeparam name="TEvent">The type of event that the handler takes.</typeparam>
    /// <param name="handler">The handler.</param>
    /// <param name="networkEvent">The event.</param>
    /// <returns>A task that completes when the handler has finished.</returns>
    public static async Task RunAsync<TEvent>(Func<TEvent, Task> handler, TEvent networkEvent)
    {
        // A change made in an asynchronous method is not seen by its caller, so it does not have to be undone.
        isActive.Value = true;
        await handler(networkEvent).ConfigureAwait(false);
    }
}
