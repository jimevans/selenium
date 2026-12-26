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
    /// <summary>
    /// The command behind <see cref="IScript.ExecuteAsync(string, object?[])"/>, which classic WebDriver does not have.
    /// It takes the classic parameters of Execute Script, and optionally the window and the sandbox to run in.
    /// </summary>
    public const string ExecuteCommand = "scriptExecute";

    /// <summary>
    /// The parameter for the window to run the script in.
    /// </summary>
    public const string WindowParameter = "window";

    /// <summary>
    /// The parameter for the sandbox to run the script in.
    /// </summary>
    public const string SandboxParameter = "sandbox";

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
        handlers[ExecuteCommand] = this.ExecuteAsync;
    }

    private Task<object?> ExecuteScriptAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.RunAsync(parameters, false, cancellationToken);
    }

    private Task<object?> ExecuteAsyncScriptAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return this.RunAsync(parameters, true, cancellationToken);
    }

    private Task<object?> ExecuteAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        string? window = parameters.TryGetValue(WindowParameter, out object? given) ? given as string : null;
        if (window is not null && !this.session.State.IsWindow(window))
        {
            throw new BiDiCommandException(WebDriverError.NoSuchWindow, $"no such window: there is no window with the handle '{window}'");
        }

        string? sandbox = parameters.TryGetValue(SandboxParameter, out object? named) ? named as string : null;
        return this.RunAsync(parameters, false, cancellationToken, window, sandbox);
    }

    private async Task<object?> RunAsync(Dictionary<string, object?> parameters, bool usesCallback, CancellationToken cancellationToken, string? window = null, string? sandbox = null)
    {
        if (window is null)
        {
            this.session.EnsureContext();
        }

        string context = window ?? this.session.CurrentContext;
        long activityBefore = this.session.State.GetActivityCount(context);
        string script = parameters["script"]?.ToString() ?? string.Empty;
        object?[] arguments = ((IEnumerable)parameters["args"]!).Cast<object?>().ToArray();
        ScriptOutcome? outcome = await this.scripts.RunUserScriptAsync(script, arguments, usesCallback, cancellationToken, context, sandbox).ConfigureAwait(false);
        // Only the current window's navigation is waited for, as after any other command.
        if (outcome is { HasNavigated: not false } && context == this.session.CurrentContext)
        {
            await this.settler.SettleAsync(activityBefore, outcome.HasNavigated, cancellationToken).ConfigureAwait(false);
        }

        return outcome?.Value;
    }
}
