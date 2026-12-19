// <copyright file="CookieCommands.cs" company="Selenium Committers">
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

using WebDriverBiDi;
using WebDriverBiDi.BrowsingContext;
using WebDriverBiDi.Network;
using WebDriverBiDi.Storage;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// The commands that read and change cookies.
/// </summary>
internal sealed class CookieCommands : ICommandGroup
{
    private static readonly DateTime epoch = new(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly BiDiSession session;

    public CookieCommands(BiDiSession session)
    {
        this.session = session;
    }

    /// <inheritdoc/>
    public void AddHandlers(Dictionary<string, CommandHandler> handlers)
    {
        handlers[DriverCommand.AddCookie] = this.AddCookieAsync;
        handlers[DriverCommand.GetAllCookies] = this.GetCookiesAsync;
        handlers[DriverCommand.GetCookie] = this.GetCookieAsync;
        handlers[DriverCommand.DeleteCookie] = this.DeleteCookieAsync;
        handlers[DriverCommand.DeleteAllCookies] = this.DeleteAllCookiesAsync;
    }

    private static bool IsSentTo(WebDriverBiDi.Network.Cookie cookie, Uri page)
    {
        string domain = cookie.Domain.TrimStart('.');
        bool isDomainMatch = string.Equals(page.Host, domain, StringComparison.OrdinalIgnoreCase)
            || (cookie.Domain.StartsWith(".", StringComparison.Ordinal) && page.Host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase));

        string path = page.AbsolutePath;
        bool isPathMatch = path == cookie.Path
            || (path.StartsWith(cookie.Path, StringComparison.Ordinal) && (cookie.Path.EndsWith("/", StringComparison.Ordinal) || path[cookie.Path.Length] == '/'));

        // Browsers treat the local computer as secure.
        return isDomainMatch && isPathMatch && (!cookie.Secure || page.Scheme == "https" || page.IsLoopback);
    }

    private static Dictionary<string, object?> ToDictionary(WebDriverBiDi.Network.Cookie cookie)
    {
        Dictionary<string, object?> result = new()
        {
            ["name"] = cookie.Name,
            ["value"] = cookie.Value.Type == BytesValueType.String ? cookie.Value.Value : System.Text.Encoding.UTF8.GetString(cookie.Value.ValueAsByteArray),
            ["domain"] = cookie.Domain,
            ["path"] = cookie.Path,
            ["secure"] = cookie.Secure,
            ["httpOnly"] = cookie.HttpOnly,
        };

        if (cookie.EpochExpires is { } expiry)
        {
            result["expiry"] = (long)expiry;
        }

        // Classic has no name for a cookie that does not say, and browsers then treat it as "Lax".
        result["sameSite"] = cookie.SameSite == CookieSameSiteValue.Default ? "Lax" : cookie.SameSite.ToString();
        return result;
    }

    private async Task<object?> AddCookieAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        Cookie cookie = (Cookie)parameters["cookie"]!;
        Uri page = await this.GetPageAddressAsync(cancellationToken).ConfigureAwait(false);
        if (page.Scheme is not ("http" or "https"))
        {
            throw new BiDiCommandException(WebDriverError.InvalidCookieDomain, "invalid cookie domain: the current page cannot have cookies");
        }

        string domain = page.Host;
        if (!string.IsNullOrEmpty(cookie.Domain))
        {
            string requested = cookie.Domain!.TrimStart('.');
            bool isSameHost = string.Equals(page.Host, requested, StringComparison.OrdinalIgnoreCase);
            if (!isSameHost && !page.Host.EndsWith("." + requested, StringComparison.OrdinalIgnoreCase))
            {
                throw new BiDiCommandException(WebDriverError.InvalidCookieDomain, $"invalid cookie domain: '{cookie.Domain}' does not match the current page");
            }

            // The leading dot is what makes a cookie visible to subdomains, but it has no meaning for an address.
            domain = Uri.CheckHostName(requested) == UriHostNameType.Dns && requested.Contains('.') ? "." + requested : requested;
        }

        PartialCookie partial = new(cookie.Name, BytesValue.FromString(cookie.Value), domain)
        {
            Path = string.IsNullOrEmpty(cookie.Path) ? "/" : cookie.Path,
            Secure = cookie.Secure,
            HttpOnly = cookie.IsHttpOnly,
        };
        if (cookie.Expiry is { } expiry)
        {
            DateTime moment = expiry.ToUniversalTime();
            partial.Expires = moment > epoch ? moment : epoch;
        }

        if (!string.IsNullOrEmpty(cookie.SameSite))
        {
            partial.SameSite = Enum.TryParse(cookie.SameSite, true, out CookieSameSiteValue sameSite)
                ? sameSite
                : throw new BiDiCommandException(WebDriverError.InvalidArgument, $"invalid argument: '{cookie.SameSite}' is not a SameSite value");
        }

        try
        {
            await this.session.Connection.Storage.SetCookieAsync(new SetCookieCommandParameters(partial), null, cancellationToken).ConfigureAwait(false);
        }
        catch (WebDriverBiDiErrorResponseException ex) when (ex.ProtocolErrorType != WebDriverError.InvalidArgument)
        {
            throw new BiDiCommandException(WebDriverError.UnableToSetCookie, $"unable to set cookie: {ex.ProtocolErrorMessage}");
        }

        return null;
    }

    private async Task<object?> GetCookiesAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        return (await this.GetPageCookiesAsync(null, cancellationToken).ConfigureAwait(false)).Select(cookie => (object?)ToDictionary(cookie)).ToArray();
    }

    private async Task<object?> GetCookieAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        string name = (string)parameters["name"]!;
        List<WebDriverBiDi.Network.Cookie> cookies = await this.GetPageCookiesAsync(name, cancellationToken).ConfigureAwait(false);
        return cookies.Count > 0 ? ToDictionary(cookies[0]) : throw new BiDiCommandException(WebDriverError.NoSuchCookie, $"no such cookie: there is no cookie named '{name}'");
    }

    private async Task<object?> DeleteCookieAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        await this.DeletePageCookiesAsync((string)parameters["name"]!, cancellationToken).ConfigureAwait(false);
        return null;
    }

    private async Task<object?> DeleteAllCookiesAsync(Dictionary<string, object?> parameters, CancellationToken cancellationToken)
    {
        await this.DeletePageCookiesAsync(null, cancellationToken).ConfigureAwait(false);
        return null;
    }

    private async Task DeletePageCookiesAsync(string? name, CancellationToken cancellationToken)
    {
        foreach (WebDriverBiDi.Network.Cookie cookie in await this.GetPageCookiesAsync(name, cancellationToken).ConfigureAwait(false))
        {
            DeleteCookiesCommandParameters command = new()
            {
                Filter = new CookieFilter { Name = cookie.Name, Domain = cookie.Domain, Path = cookie.Path },
                Partition = new BrowsingContextPartitionDescriptor(this.session.CurrentContext),
            };
            await this.session.Connection.Storage.DeleteCookiesAsync(command, null, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<List<WebDriverBiDi.Network.Cookie>> GetPageCookiesAsync(string? name, CancellationToken cancellationToken)
    {
        Uri page = await this.GetPageAddressAsync(cancellationToken).ConfigureAwait(false);
        GetCookiesCommandParameters command = new() { Partition = new BrowsingContextPartitionDescriptor(this.session.CurrentContext) };
        if (name is not null)
        {
            command.Filter = new CookieFilter { Name = name };
        }

        GetCookiesCommandResult result = await this.session.Connection.Storage.GetCookiesAsync(command, null, cancellationToken).ConfigureAwait(false);
        return result.Cookies.Where(cookie => IsSentTo(cookie, page)).ToList();
    }

    private async Task<Uri> GetPageAddressAsync(CancellationToken cancellationToken)
    {
        this.session.EnsureContext();
        GetTreeCommandParameters command = new() { RootBrowsingContextId = this.session.CurrentContext, MaxDepth = 0 };
        GetTreeCommandResult tree = await this.session.Connection.BrowsingContext.GetTreeAsync(command, null, cancellationToken).ConfigureAwait(false);
        return new Uri(tree.ContextTree[0].Url);
    }
}
