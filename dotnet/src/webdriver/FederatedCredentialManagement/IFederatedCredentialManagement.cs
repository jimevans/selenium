// <copyright file="IFederatedCredentialManagement.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.FederatedCredentialManagement;

/// <summary>
/// Works with the dialogs of the Federated Credential Management API (FedCM), as its spec's automation section
/// defines. Browsers offer this only over classic WebDriver, so these commands use HTTP even in a WebDriver BiDi
/// session.
/// </summary>
public interface IFederatedCredentialManagement
{
    /// <summary>
    /// Sets whether the browser delays the promise of a FedCM request, as it does to hide from the page whether the user
    /// has accounts. Turning the delay off makes tests faster.
    /// </summary>
    /// <param name="enabled"><see langword="true"/> to delay the promise; <see langword="false"/> not to.</param>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the browser has changed the setting.</returns>
    Task SetDelayEnabledAsync(bool enabled, CancellationToken cancellationToken = default);

    /// <summary>
    /// Resets the cooldown that the browser starts when the user cancels a FedCM dialog, during which it shows no
    /// dialog for the same site.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task that completes when the cooldown is reset.</returns>
    Task ResetCooldownAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the FedCM dialog that is open in the current window.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels the wait.</param>
    /// <returns>A task whose result is the dialog as it is now, or <see langword="null"/> if none is open.</returns>
    Task<FederatedCredentialManagementDialog?> GetDialogAsync(CancellationToken cancellationToken = default);
}
