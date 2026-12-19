// <copyright file="CredentialsHandler.cs" company="Selenium Committers">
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

using System.Collections.Concurrent;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Answers authentication challenges with the same credentials.
/// </summary>
internal sealed class CredentialsHandler
{
    /// <summary>
    /// How often to answer for one request. A proxy and a server can each ask once. Being asked again means that the
    /// credentials are wrong, and the browser would go on asking for ever.
    /// </summary>
    private const int MaximumAttempts = 2;

    private readonly ICredentials credentials;
    private readonly ConcurrentDictionary<string, int> attempts = new();

    public CredentialsHandler(ICredentials credentials)
    {
        this.credentials = credentials;
    }

    /// <summary>
    /// Handles a challenge.
    /// </summary>
    /// <param name="challenge">The challenge.</param>
    /// <returns>A task that has completed.</returns>
    public Task HandleAsync(AuthenticationChallenge challenge)
    {
        if (this.attempts.AddOrUpdate(challenge.Request.Id, 1, (_, count) => count + 1) <= MaximumAttempts)
        {
            challenge.Authenticate(this.credentials);
        }
        else
        {
            challenge.Cancel();
        }

        return Task.CompletedTask;
    }
}
