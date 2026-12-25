// <copyright file="FederatedCredentialManagementDialogType.cs" company="Selenium Committers">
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
/// Kinds of FedCM dialog.
/// </summary>
public enum FederatedCredentialManagementDialogType
{
    /// <summary>
    /// A kind of dialog that this version of Selenium does not know.
    /// </summary>
    Other,

    /// <summary>
    /// The dialog in which the user chooses an account.
    /// </summary>
    AccountChooser,

    /// <summary>
    /// The dialog that tells the user they are being signed in again automatically.
    /// </summary>
    AutoReauthn,

    /// <summary>
    /// The dialog that asks the user to sign in to the identity provider.
    /// </summary>
    ConfirmIdpLogin,
}
