// <copyright file="FederatedCredentialManagementManager.cs" company="Selenium Committers">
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
/// Sends the FedCM commands of a driver.
/// </summary>
internal sealed class FederatedCredentialManagementManager : IFederatedCredentialManagement
{
    private readonly WebDriver driver;

    /// <summary>
    /// Initializes a new instance of the <see cref="FederatedCredentialManagementManager"/> class.
    /// </summary>
    /// <param name="driver">The driver that sends the commands.</param>
    public FederatedCredentialManagementManager(WebDriver driver)
    {
        this.driver = driver;
    }

    /// <inheritdoc/>
    public async Task SetDelayEnabledAsync(bool enabled, CancellationToken cancellationToken = default)
    {
        Dictionary<string, object?> parameters = new() { ["enabled"] = enabled };
        await this.driver.ExecuteAsync(DriverCommand.SetFedCmDelayEnabled, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task ResetCooldownAsync(CancellationToken cancellationToken = default)
    {
        await this.driver.ExecuteAsync(DriverCommand.ResetFedCmCooldown, null, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc/>
    public async Task<FederatedCredentialManagementDialog?> GetDialogAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            Response type = await this.driver.ExecuteAsync(DriverCommand.GetFedCmDialogType, null, cancellationToken).ConfigureAwait(false);
            Response title = await this.driver.ExecuteAsync(DriverCommand.GetFedCmTitle, null, cancellationToken).ConfigureAwait(false);
            Response accounts = await this.driver.ExecuteAsync(DriverCommand.GetFedCmAccounts, null, cancellationToken).ConfigureAwait(false);
            Dictionary<string, object?>? titles = title.Value as Dictionary<string, object?>;
            return new FederatedCredentialManagementDialog(
                this.driver,
                ReadType(type.Value as string),
                ReadString(titles, "title"),
                ReadString(titles, "subtitle"),
                ReadAccounts(accounts.Value));
        }
        catch (NoAlertPresentException)
        {
            // The browser reports "no such alert" when no dialog is open, including one that closed while being read.
            return null;
        }
    }

    private static string? ReadString(Dictionary<string, object?>? values, string name)
    {
        return values is not null && values.TryGetValue(name, out object? value) ? value as string : null;
    }

    private static FederatedCredentialManagementDialogType ReadType(string? type)
    {
        return Enum.TryParse(type, out FederatedCredentialManagementDialogType value) ? value : FederatedCredentialManagementDialogType.Other;
    }

    private static List<FederatedCredentialManagementAccount> ReadAccounts(object? value)
    {
        List<FederatedCredentialManagementAccount> accounts = [];
        if (value is not object?[] list)
        {
            return accounts;
        }

        foreach (Dictionary<string, object?> account in list.OfType<Dictionary<string, object?>>())
        {
            string? loginState = ReadString(account, "loginState");
            accounts.Add(new FederatedCredentialManagementAccount(
                ReadString(account, "accountId"),
                ReadString(account, "email"),
                ReadString(account, "name"),
                ReadString(account, "givenName"),
                ReadString(account, "pictureUrl"),
                ReadString(account, "idpConfigUrl"),
                Enum.TryParse(loginState, out FederatedCredentialManagementLoginState state) ? state : null,
                ReadString(account, "termsOfServiceUrl"),
                ReadString(account, "privacyPolicyUrl")));
        }

        return accounts;
    }
}
