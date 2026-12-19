// <copyright file="CookieJar.cs" company="Selenium Committers">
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

using System.Collections.ObjectModel;

namespace OpenQA.Selenium;

internal sealed class CookieJar(WebDriver driver) : ICookieJar
{
    /// <summary>
    /// Gets all cookies defined for the current page.
    /// </summary>
    [Obsolete("Use GetAllCookiesAsync instead.")]
    public ReadOnlyCollection<Cookie> AllCookies => Task.Run(() => this.GetAllCookiesAsync()).GetAwaiter().GetResult();

    /// <summary>
    /// Gets all cookies defined for the current page.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task<ReadOnlyCollection<Cookie>> GetAllCookiesAsync(CancellationToken cancellationToken = default)
    {
        Response response = await driver.ExecuteAsync(DriverCommand.GetAllCookies, new Dictionary<string, object?>(), cancellationToken).ConfigureAwait(false);

        List<Cookie> toReturn = new List<Cookie>();
        if (response.Value is object?[] cookies)
        {
            foreach (object? rawCookie in cookies)
            {
                if (rawCookie != null)
                {
                    Cookie newCookie = Cookie.FromDictionary((Dictionary<string, object?>)rawCookie);
                    toReturn.Add(newCookie);
                }
            }
        }

        return new ReadOnlyCollection<Cookie>(toReturn);
    }

    /// <summary>
    /// Method for creating a cookie in the browser
    /// </summary>
    /// <param name="cookie"><see cref="Cookie"/> that represents a cookie in the browser</param>
    /// <exception cref="ArgumentNullException">If <paramref name="cookie"/> is <see langword="null"/>.</exception>
    [Obsolete("Use AddCookieAsync instead.")]
    public void AddCookie(Cookie cookie)
    {
        Task.Run(() => this.AddCookieAsync(cookie)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Method for creating a cookie in the browser.
    /// </summary>
    /// <param name="cookie"><see cref="Cookie"/> that represents a cookie in the browser.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="cookie"/> is <see langword="null"/>.</exception>
    public async Task AddCookieAsync(Cookie cookie, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cookie);

        Dictionary<string, object?> parameters = new Dictionary<string, object?>();
        parameters.Add("cookie", cookie);
        await driver.ExecuteAsync(DriverCommand.AddCookie, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Delete the cookie by passing in the name of the cookie
    /// </summary>
    /// <param name="name">The name of the cookie that is in the browser</param>
    /// <exception cref="ArgumentException">If <paramref name="name"/> is <see langword="null"/> or <see cref="string.Empty"/>.</exception>
    [Obsolete("Use DeleteCookieNamedAsync instead.")]
    public void DeleteCookieNamed(string name)
    {
        Task.Run(() => this.DeleteCookieNamedAsync(name)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Delete the cookie by passing in the name of the cookie.
    /// </summary>
    /// <param name="name">The name of the cookie that is in the browser.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentException">If <paramref name="name"/> is <see langword="null"/> or <see cref="string.Empty"/>.</exception>
    public async Task DeleteCookieNamedAsync(string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Cookie name cannot be null or empty", nameof(name));
        }

        Dictionary<string, object?> parameters = new() { { "name", name } };

        await driver.ExecuteAsync(DriverCommand.DeleteCookie, parameters, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Delete a cookie in the browser by passing in a copy of a cookie
    /// </summary>
    /// <param name="cookie">An object that represents a copy of the cookie that needs to be deleted</param>
    /// <exception cref="ArgumentNullException">If <paramref name="cookie"/> is <see langword="null"/>.</exception>
    [Obsolete("Use DeleteCookieAsync instead.")]
    public void DeleteCookie(Cookie cookie)
    {
        Task.Run(() => this.DeleteCookieAsync(cookie)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Delete a cookie in the browser by passing in a copy of a cookie.
    /// </summary>
    /// <param name="cookie">An object that represents a copy of the cookie that needs to be deleted.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="cookie"/> is <see langword="null"/>.</exception>
    public async Task DeleteCookieAsync(Cookie cookie, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cookie);

        await this.DeleteCookieNamedAsync(cookie.Name, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Delete All Cookies that are present in the browser
    /// </summary>
    [Obsolete("Use DeleteAllCookiesAsync instead.")]
    public void DeleteAllCookies()
    {
        Task.Run(() => this.DeleteAllCookiesAsync()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Delete All Cookies that are present in the browser.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task DeleteAllCookiesAsync(CancellationToken cancellationToken = default)
    {
        await driver.ExecuteAsync(DriverCommand.DeleteAllCookies, null, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Method for returning a getting a cookie by name
    /// </summary>
    /// <param name="name">name of the cookie that needs to be returned</param>
    /// <returns>A Cookie from the name; or <see langword="null"/> if not found.</returns>
    /// <exception cref="ArgumentException">If <paramref name="name"/> is <see langword="null"/> or <see cref="string.Empty"/>.</exception>
    [Obsolete("Use GetCookieNamedAsync instead.")]
    public Cookie? GetCookieNamed(string name)
    {
        return Task.Run(() => this.GetCookieNamedAsync(name)).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Method for returning a getting a cookie by name.
    /// </summary>
    /// <param name="name">name of the cookie that needs to be returned.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the following: A Cookie from the name; or <see langword="null"/> if not found.</returns>
    /// <exception cref="ArgumentException">If <paramref name="name"/> is <see langword="null"/> or <see cref="string.Empty"/>.</exception>
    public async Task<Cookie?> GetCookieNamedAsync(string name, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Cookie name cannot be null or empty", nameof(name));
        }

        try
        {
            var rawCookie = (await driver.ExecuteAsync(DriverCommand.GetCookie, new() { { "name", name } }, cancellationToken).ConfigureAwait(false)).Value;

            return Cookie.FromDictionary((Dictionary<string, object?>)rawCookie!);
        }
        catch (NoSuchCookieException)
        {
            return null;
        }
    }
}
