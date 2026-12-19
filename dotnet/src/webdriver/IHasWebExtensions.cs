// <copyright file="IHasWebExtensions.cs" company="Selenium Committers">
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
/// Interface indicating the driver can install browser extensions while the session is running.
/// </summary>
/// <remarks>
/// Every driver has these methods, but not every session can carry them out. They need WebDriver BiDi, except in Firefox.
/// </remarks>
public interface IHasWebExtensions
{
    /// <summary>
    /// Installs a browser extension from an archive or a directory on this computer.
    /// </summary>
    /// <param name="path">The path of the archive or directory. Chrome only accepts a directory.</param>
    /// <param name="options">The options of the browser in use, or <see langword="null"/> for its defaults.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the extension.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">If nothing exists at <paramref name="path"/>, or <paramref name="options"/> are for a different browser.</exception>
    /// <exception cref="WebDriverException">If the session cannot install the extension.</exception>
    Task<WebExtension> InstallWebExtensionAsync(string path, WebExtensionOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Installs a browser extension from the content of an archive.
    /// </summary>
    /// <param name="base64EncodedExtension">The archive, encoded as base64. Chrome does not accept archives.</param>
    /// <param name="options">The options of the browser in use, or <see langword="null"/> for its defaults.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task whose result identifies the extension.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="base64EncodedExtension"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">If <paramref name="base64EncodedExtension"/> is not valid, or <paramref name="options"/> are for a different browser.</exception>
    /// <exception cref="WebDriverException">If the session cannot install the extension.</exception>
    Task<WebExtension> InstallWebExtensionFromBase64Async(string base64EncodedExtension, WebExtensionOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Uninstalls a browser extension.
    /// </summary>
    /// <param name="extension">The extension, as returned when it was installed.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="extension"/> is <see langword="null"/>.</exception>
    /// <exception cref="WebDriverException">If the extension is not installed, or the session cannot uninstall it.</exception>
    Task UninstallWebExtensionAsync(WebExtension extension, CancellationToken cancellationToken = default);
}
