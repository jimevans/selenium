// <copyright file="WebExtensionManager.cs" company="Selenium Committers">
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

using System.IO.Compression;
using OpenQA.Selenium.BiDi;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium;

/// <summary>
/// Installs and uninstalls browser extensions with whatever the session supports.
/// </summary>
internal sealed class WebExtensionManager
{
    private readonly WebDriver driver;

    /// <summary>
    /// Initializes a new instance of the <see cref="WebExtensionManager"/> class.
    /// </summary>
    /// <param name="driver">The driver of the session.</param>
    public WebExtensionManager(WebDriver driver)
    {
        this.driver = driver;
    }

    private bool IsFirefox => this.driver.Capabilities.GetCapability(CapabilityType.BrowserName) is "firefox";

    /// <summary>
    /// Installs an extension from an archive or directory.
    /// </summary>
    /// <param name="path">The path of the archive or directory.</param>
    /// <param name="options">The options of the browser, if any.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>The extension.</returns>
    public async Task<WebExtension> InstallAsync(string path, WebExtensionOptions? options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(path);
        bool isDirectory = Directory.Exists(path);
        if (!isDirectory && !File.Exists(path))
        {
            throw new ArgumentException($"There is no extension at '{path}'", nameof(path));
        }

        FirefoxWebExtensionOptions? firefoxOptions = this.CheckOptions(options);
        if (isDirectory && !this.IsFirefox && this.driver.UsesBiDi)
        {
            // Chrome only installs extensions from a directory that it can read itself.
            string directory = this.IsOnThisComputer() ? Path.GetFullPath(path) : await this.UploadDirectoryAsync(path, cancellationToken).ConfigureAwait(false);
            return await this.InstallOverBiDiAsync(WebExtensionCommands.PathParameter, directory, firefoxOptions, cancellationToken).ConfigureAwait(false);
        }

        // Firefox accepts a directory over BiDi, and reports success, but does not start the extension.
        byte[] archive = isDirectory ? CreateArchive(path, string.Empty) : File.ReadAllBytes(path);
        return await this.InstallArchiveAsync(Convert.ToBase64String(archive), firefoxOptions, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Installs an extension from the content of an archive.
    /// </summary>
    /// <param name="base64EncodedExtension">The archive, encoded as base64.</param>
    /// <param name="options">The options of the browser, if any.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>The extension.</returns>
    public async Task<WebExtension> InstallFromBase64Async(string base64EncodedExtension, WebExtensionOptions? options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(base64EncodedExtension);
        try
        {
            Convert.FromBase64String(base64EncodedExtension);
        }
        catch (FormatException ex)
        {
            throw new ArgumentException("The extension is not valid base64", nameof(base64EncodedExtension), ex);
        }

        return await this.InstallArchiveAsync(base64EncodedExtension, this.CheckOptions(options), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Uninstalls an extension.
    /// </summary>
    /// <param name="extension">The extension.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the extension has been uninstalled.</returns>
    public async Task UninstallAsync(WebExtension extension, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(extension);
        Dictionary<string, object?> parameters = new() { ["id"] = extension.Id };
        if (this.driver.UsesBiDi)
        {
            await this.driver.ExecuteAsync(WebExtensionCommands.UninstallCommand, parameters, cancellationToken).ConfigureAwait(false);
            return;
        }

        this.RequireFirefox();
        await this.driver.ExecuteAsync(FirefoxDriver.UninstallAddOnCommand, parameters, cancellationToken).ConfigureAwait(false);
    }

    private static byte[] CreateArchive(string directory, string root)
    {
        using MemoryStream stream = new();
        using (ZipArchive archive = new(stream, ZipArchiveMode.Create, true))
        {
            string parent = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            foreach (string file in Directory.EnumerateFiles(parent, "*", SearchOption.AllDirectories))
            {
                string name = file.Substring(parent.Length).Replace(Path.DirectorySeparatorChar, '/');
                archive.CreateEntryFromFile(file, root + name);
            }
        }

        return stream.ToArray();
    }

    private async Task<WebExtension> InstallArchiveAsync(string base64EncodedExtension, FirefoxWebExtensionOptions? options, CancellationToken cancellationToken)
    {
        if (this.driver.UsesBiDi)
        {
            return await this.InstallOverBiDiAsync(WebExtensionCommands.ArchiveParameter, base64EncodedExtension, options, cancellationToken).ConfigureAwait(false);
        }

        this.RequireFirefox();
        Dictionary<string, object?> parameters = new() { ["addon"] = base64EncodedExtension };
        if (options?.IsPermanent is { } isPermanent)
        {
            parameters["temporary"] = !isPermanent;
        }

        if (options?.AllowsPrivateBrowsing is { } allowsPrivateBrowsing)
        {
            parameters["allowPrivateBrowsing"] = allowsPrivateBrowsing;
        }

        Response response = await this.driver.ExecuteAsync(FirefoxDriver.InstallAddOnCommand, parameters, cancellationToken).ConfigureAwait(false);
        return new WebExtension(response.EnsureValueIsNotNull().Value!.ToString()!);
    }

    private async Task<WebExtension> InstallOverBiDiAsync(string source, string value, FirefoxWebExtensionOptions? options, CancellationToken cancellationToken)
    {
        Dictionary<string, object?> parameters = new()
        {
            [source] = value,
            [WebExtensionCommands.PermanentParameter] = options?.IsPermanent,
            [WebExtensionCommands.PrivateBrowsingParameter] = options?.AllowsPrivateBrowsing,
        };
        Response response = await this.driver.ExecuteAsync(WebExtensionCommands.InstallCommand, parameters, cancellationToken).ConfigureAwait(false);
        return new WebExtension(response.EnsureValueIsNotNull().Value!.ToString()!);
    }

    private FirefoxWebExtensionOptions? CheckOptions(WebExtensionOptions? options)
    {
        if (options is not null && !this.IsFirefox)
        {
            throw new ArgumentException($"{options.GetType().Name} cannot be used with this browser", nameof(options));
        }

        return options as FirefoxWebExtensionOptions;
    }

    private void RequireFirefox()
    {
        if (!this.IsFirefox)
        {
            throw new WebDriverException("This session cannot install or uninstall extensions, because it does not use WebDriver BiDi.");
        }

        // Only FirefoxDriver registers the commands itself, but a remote Firefox has them too.
        this.driver.RegisterDriverCommand(FirefoxDriver.InstallAddOnCommand, FirefoxDriver.CustomCommandDefinitions[FirefoxDriver.InstallAddOnCommand], true);
        this.driver.RegisterDriverCommand(FirefoxDriver.UninstallAddOnCommand, FirefoxDriver.CustomCommandDefinitions[FirefoxDriver.UninstallAddOnCommand], true);
    }

    private bool IsOnThisComputer()
    {
        return this.driver.CommandExecutor is BiDiCommandExecutor { HttpExecutor: DriverServiceCommandExecutor };
    }

    private async Task<string> UploadDirectoryAsync(string path, CancellationToken cancellationToken)
    {
        // The server unpacks the archive and returns the path of the one thing in it.
        string name = Path.GetFileName(Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar));
        Dictionary<string, object?> parameters = new() { ["file"] = Convert.ToBase64String(CreateArchive(path, name + "/")) };
        Response response = await this.driver.ExecuteAsync(DriverCommand.UploadFile, parameters, cancellationToken).ConfigureAwait(false);
        return response.EnsureValueIsNotNull().Value!.ToString()!;
    }
}
