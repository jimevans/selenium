// <copyright file="TimeoutCommands.cs" company="Selenium Committers">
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
/// The commands that read and change the timeouts of the session.
/// </summary>
internal sealed class TimeoutCommands : ICommandGroup
{
    private readonly BiDiSession session;

    public TimeoutCommands(BiDiSession session)
    {
        this.session = session;
    }

    /// <inheritdoc/>
    public void AddHandlers(Dictionary<string, CommandHandler> handlers)
    {
        handlers[DriverCommand.GetTimeouts] = this.GetTimeoutsAsync;
        handlers[DriverCommand.SetTimeouts] = this.SetTimeoutsAsync;
    }

    private Task<object?> GetTimeoutsAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return Task.FromResult<object?>(this.session.Timeouts.ToDictionary());
    }

    private Task<object?> SetTimeoutsAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        this.session.Timeouts.Update(parameters);
        return Task.FromResult<object?>(null);
    }
}
