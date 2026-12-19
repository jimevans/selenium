// <copyright file="AuthenticationChallenge.cs" company="Selenium Committers">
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

using OpenQA.Selenium.BiDi;

namespace OpenQA.Selenium;

/// <summary>
/// A demand for credentials that is waiting for handlers to run. If none of them settles it, the browser does what it
/// would do for a user.
/// </summary>
public sealed class AuthenticationChallenge
{
    private readonly NetworkSettlement settlement = new();

    internal AuthenticationChallenge(NetworkRequestInfo request, NetworkResponseInfo response, string? scheme, string? realm)
    {
        this.Request = request;
        this.Response = response;
        this.Scheme = scheme;
        this.Realm = realm;
    }

    /// <summary>
    /// Gets the address that needs credentials.
    /// </summary>
    public string Url => this.Request.Url;

    /// <summary>
    /// Gets the request that was refused.
    /// </summary>
    public NetworkRequestInfo Request { get; }

    /// <summary>
    /// Gets the response that demands credentials. Its status code is zero if the browser does not say, as in Chrome
    /// 159 and earlier.
    /// </summary>
    public NetworkResponseInfo Response { get; }

    /// <summary>
    /// Gets the authentication scheme, such as "Basic", if the browser says.
    /// </summary>
    public string? Scheme { get; }

    /// <summary>
    /// Gets the part of the server that the credentials are for, if the browser says.
    /// </summary>
    public string? Realm { get; }

    internal NetworkSettlement Settlement => this.settlement;

    internal PasswordCredentials? Credentials { get; private set; }

    /// <summary>
    /// Gives the credentials. No other handler is run.
    /// </summary>
    /// <param name="credentials">The credentials, which must be <see cref="PasswordCredentials"/>.</param>
    /// <exception cref="ArgumentException">If <paramref name="credentials"/> are of another kind, or have no user name or password.</exception>
    /// <exception cref="InvalidOperationException">If the challenge has already been settled.</exception>
    public void Authenticate(ICredentials credentials)
    {
        PasswordCredentials passwordCredentials = CheckCredentials(credentials);
        this.settlement.Settle(NetworkDisposition.Authenticate);
        this.Credentials = passwordCredentials;
    }

    /// <summary>
    /// Gives the credentials. No other handler is run.
    /// </summary>
    /// <param name="userName">The user name.</param>
    /// <param name="password">The password.</param>
    /// <exception cref="InvalidOperationException">If the challenge has already been settled.</exception>
    public void Authenticate(string userName, string password)
    {
        ArgumentNullException.ThrowIfNull(userName);
        ArgumentNullException.ThrowIfNull(password);
        this.Authenticate(new PasswordCredentials(userName, password));
    }

    /// <summary>
    /// Refuses to give credentials, which shows the response of the server. No other handler is run.
    /// </summary>
    /// <exception cref="InvalidOperationException">If the challenge has already been settled.</exception>
    public void Cancel()
    {
        this.settlement.Settle(NetworkDisposition.Cancel);
    }

    internal static PasswordCredentials CheckCredentials(ICredentials credentials)
    {
        ArgumentNullException.ThrowIfNull(credentials);
        if (credentials is not PasswordCredentials { UserName: not null, Password: not null } passwordCredentials)
        {
            throw new ArgumentException("Credentials must contain user name and password (PasswordCredentials)", nameof(credentials));
        }

        return passwordCredentials;
    }
}
