// <copyright file="WebExtensionCommands.cs" company="Selenium Committers">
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

using WebDriverBiDi.WebExtension;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The commands that install and uninstall browser extensions. Classic WebDriver has no equivalent.
/// </summary>
internal sealed class WebExtensionCommands : ICommandGroup
{
    /// <summary>
    /// The command that installs an extension.
    /// </summary>
    public const string InstallCommand = "installWebExtension";

    /// <summary>
    /// The command that uninstalls an extension.
    /// </summary>
    public const string UninstallCommand = "uninstallWebExtension";

    /// <summary>
    /// The parameter for a directory that the browser can read.
    /// </summary>
    public const string PathParameter = "path";

    /// <summary>
    /// The parameter for the content of an archive, encoded as base64.
    /// </summary>
    public const string ArchiveParameter = "archive";

    /// <summary>
    /// The parameter for whether Firefox keeps the extension after the session.
    /// </summary>
    public const string PermanentParameter = "moz:permanent";

    /// <summary>
    /// The parameter for whether Firefox runs the extension in private windows.
    /// </summary>
    public const string PrivateBrowsingParameter = "moz:allowPrivateBrowsing";

    private readonly BiDiSession session;

    public WebExtensionCommands(BiDiSession session)
    {
        this.session = session;
    }

    /// <inheritdoc/>
    public void AddHandlers(Dictionary<string, CommandHandler> handlers)
    {
        handlers[InstallCommand] = this.InstallAsync;
        handlers[UninstallCommand] = this.UninstallAsync;
    }

    private async Task<object?> InstallAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        ExtensionData data = parameters.TryGetValue(PathParameter, out object? path)
            ? new ExtensionPath((string)path!)
            : new ExtensionBase64Encoded((string)parameters[ArchiveParameter]!);
        InstallCommandParameters command = new(data);
        foreach (string name in new[] { PermanentParameter, PrivateBrowsingParameter })
        {
            if (parameters.TryGetValue(name, out object? value) && value is bool)
            {
                command.AdditionalData[name] = value;
            }
        }

        return (await this.session.Connection.WebExtension.InstallAsync(command, null, cancellationToken).ConfigureAwait(false)).ExtensionId;
    }

    private async Task<object?> UninstallAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        await this.session.Connection.WebExtension.UninstallAsync(new UninstallCommandParameters((string)parameters["id"]!), null, cancellationToken).ConfigureAwait(false);
        return null;
    }
}
