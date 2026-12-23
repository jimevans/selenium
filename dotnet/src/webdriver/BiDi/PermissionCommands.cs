// <copyright file="PermissionCommands.cs" company="Selenium Committers">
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
using WebDriverBiDi.BrowsingContext;
using WebDriverBiDi.Permissions;
using BiDiPermissionState = WebDriverBiDi.Permissions.PermissionState;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The command that sets a permission. In classic WebDriver it comes from the Permissions specification, and
/// only Chrome's driver registers it.
/// </summary>
internal sealed class PermissionCommands : ICommandGroup
{
    /// <summary>
    /// The command that sets a permission, under the name Chrome's driver registers it with.
    /// </summary>
    public const string SetCommand = "setPermission";

    /// <summary>
    /// The parameter for the origin the permission applies to. Classic WebDriver has no such parameter.
    /// </summary>
    public const string OriginParameter = "origin";

    private readonly BiDiSession session;

    public PermissionCommands(BiDiSession session)
    {
        this.session = session;
    }

    /// <inheritdoc/>
    public void AddHandlers(Dictionary<string, CommandHandler> handlers)
    {
        handlers[SetCommand] = this.SetAsync;
    }

    private static BiDiPermissionState ReadState(object? state)
    {
        return state switch
        {
            "granted" => BiDiPermissionState.Granted,
            "denied" => BiDiPermissionState.Denied,
            "prompt" => BiDiPermissionState.Prompt,
            _ => throw new BiDiCommandException(WebDriverError.InvalidArgument, $"invalid argument: '{state}' is not a permission state"),
        };
    }

    private async Task<object?> SetAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        if (parameters["descriptor"] is not IDictionary descriptor || descriptor["name"] is not string name)
        {
            throw new BiDiCommandException(WebDriverError.InvalidArgument, "invalid argument: the permission has no name");
        }

        string origin = parameters.TryGetValue(OriginParameter, out object? given) && given is string text
            ? text
            : await this.GetPageOriginAsync(cancellationToken).ConfigureAwait(false);
        SetPermissionCommandParameters command = new(new PermissionDescriptor(name), ReadState(parameters["state"]), origin);
        await this.session.Connection.Permissions.SetPermissionAsync(command, null, cancellationToken).ConfigureAwait(false);
        return null;
    }

    // Classic WebDriver sets a permission for the current page, which BiDi needs named.
    private async Task<string> GetPageOriginAsync(CancellationToken cancellationToken)
    {
        this.session.EnsureContext();
        GetTreeCommandParameters command = new() { RootBrowsingContextId = this.session.CurrentContext, MaxDepth = 0 };
        GetTreeCommandResult tree = await this.session.Connection.BrowsingContext.GetTreeAsync(command, null, cancellationToken).ConfigureAwait(false);
        Uri page = new(tree.ContextTree[0].Url);
        string origin = page.IsAbsoluteUri ? page.GetLeftPart(UriPartial.Authority) : string.Empty;
        if (origin.Length == 0)
        {
            throw new BiDiCommandException(WebDriverError.InvalidArgument, $"invalid argument: the current page, {page}, has no origin to set a permission for");
        }

        return origin;
    }
}
