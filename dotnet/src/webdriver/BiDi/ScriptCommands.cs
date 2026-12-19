// <copyright file="ScriptCommands.cs" company="Selenium Committers">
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

using System.Collections;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The commands that run scripts from the user.
/// </summary>
internal sealed class ScriptCommands : ICommandGroup
{
    private readonly BiDiSession session;
    private readonly ScriptRunner scripts;
    private readonly NavigationSettler settler;

    public ScriptCommands(BiDiSession session, ScriptRunner scripts, NavigationSettler settler)
    {
        this.session = session;
        this.scripts = scripts;
        this.settler = settler;
    }

    /// <inheritdoc/>
    public void AddHandlers(Dictionary<string, CommandHandler> handlers)
    {
        handlers[DriverCommand.ExecuteScript] = this.ExecuteScriptAsync;
        handlers[DriverCommand.ExecuteAsyncScript] = this.ExecuteAsyncScriptAsync;
    }

    private Task<object?> ExecuteScriptAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.RunAsync(parameters, false, cancellationToken);
    }

    private Task<object?> ExecuteAsyncScriptAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.RunAsync(parameters, true, cancellationToken);
    }

    private async Task<object?> RunAsync(Dictionary<string, object?> parameters, bool usesCallback, CancellationToken cancellationToken)
    {
        this.session.EnsureContext();
        long activityBefore = this.session.State.GetActivityCount(this.session.CurrentContext);
        string script = parameters["script"]?.ToString() ?? string.Empty;
        object?[] arguments = ((IEnumerable)parameters["args"]!).Cast<object?>().ToArray();
        ScriptOutcome? outcome = await this.scripts.RunUserScriptAsync(script, arguments, usesCallback, cancellationToken).ConfigureAwait(false);
        if (outcome is { HasNavigated: true })
        {
            await this.settler.SettleAsync(activityBefore, true, cancellationToken).ConfigureAwait(false);
        }

        return outcome?.Value;
    }
}
