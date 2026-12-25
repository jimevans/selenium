// <copyright file="FederatedCredentialManagementAccount.cs" company="Selenium Committers">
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
/// An account that a FedCM dialog offers.
/// </summary>
/// <param name="AccountId">The identity provider's ID of the account.</param>
/// <param name="Email">The account's email address.</param>
/// <param name="Name">The account holder's full name.</param>
/// <param name="GivenName">The account holder's given name, if the identity provider gave one.</param>
/// <param name="PictureUrl">The address of the account's picture, if the identity provider gave one.</param>
/// <param name="IdpConfigUrl">The address of the identity provider's configuration.</param>
/// <param name="LoginState">Whether choosing the account signs the user in or up, if the browser said.</param>
/// <param name="TermsOfServiceUrl">The address of the site's terms of service, if the browser gave one.</param>
/// <param name="PrivacyPolicyUrl">The address of the site's privacy policy, if the browser gave one.</param>
public sealed record FederatedCredentialManagementAccount(
    string? AccountId,
    string? Email,
    string? Name,
    string? GivenName,
    string? PictureUrl,
    string? IdpConfigUrl,
    FederatedCredentialManagementLoginState? LoginState,
    string? TermsOfServiceUrl,
    string? PrivacyPolicyUrl);
