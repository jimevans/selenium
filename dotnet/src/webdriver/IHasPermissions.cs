// <copyright file="IHasPermissions.cs" company="Selenium Committers">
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
/// Interface indicating the driver can set the permissions that pages have.
/// </summary>
/// <remarks>
/// Every driver has this method, but not every session can carry it out. Sessions that don't use WebDriver BiDi need a
/// browser driver that supports the Permissions specification's extension command, and cannot name an origin.
/// </remarks>
public interface IHasPermissions
{
    /// <summary>
    /// Sets a permission for pages from an origin.
    /// </summary>
    /// <param name="name">The name of the permission, as the Permissions specification gives it, such as "geolocation".</param>
    /// <param name="state">The state to set the permission to.</param>
    /// <param name="origin">The origin the permission applies to, such as "https://example.com", or <see langword="null"/> for the origin of the current page.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="WebDriverException">If the browser does not know the permission, or the session cannot set it.</exception>
    Task SetPermissionAsync(string name, PermissionState state, string? origin = null, CancellationToken cancellationToken = default);
}
