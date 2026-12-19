// <copyright file="StorageTests.cs" company="Selenium Committers">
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

using OpenQA.Selenium.BiDi.Network;

namespace OpenQA.Selenium.Tests.BiDi.Storage;

internal class StorageTests : BiDiTestFixture
{
    [Test]
    public async Task CanGetCookieByName()
    {
        await driver.Navigate().GoToUrlAsync(Urls.WhereIs("animals"));

        var cookiesResult = await bidi.Storage.GetCookiesAsync(new()
        {
            Filter = new()
            {
                Name = Guid.NewGuid().ToString(),
                Value = "set"
            }
        });

        Assert.That(cookiesResult, Is.Not.Null);
        Assert.That(cookiesResult.Cookies, Is.Empty);
    }

    [Test]
    public async Task CanGetCookieInDefaultUserContext()
    {
        await driver.Navigate().GoToUrlAsync(Urls.WhereIs("animals"));

        var userContextsResult = await bidi.Browser.GetUserContextsAsync();

        var cookiesResult = await context.Storage.GetCookiesAsync(new()
        {
            Filter = new()
            {
                Name = Guid.NewGuid().ToString(),
                Value = "set"
            }
        });

        Assert.That(cookiesResult, Is.Not.Null);
        Assert.That(cookiesResult.Cookies, Is.Empty);
        Assert.That(cookiesResult.PartitionKey.UserContext, Is.EqualTo(userContextsResult.UserContexts[0].UserContext));
    }

    [Test]
    public async Task CanAddCookie()
    {
        await driver.Navigate().GoToUrlAsync(Urls.WhereIs("animals"));

        var partitionKey = await context.Storage.SetCookieAsync(new("fish", "cod", Urls.HostName));

        Assert.That(partitionKey, Is.Not.Null);
    }

    [Test]
    [IgnoreBrowser(Testing.NUnit.Browser.Edge, "GetCookiesAsync returns incorrect cookies: https://github.com/MicrosoftEdge/EdgeWebDriver/issues/194")]
    public async Task CanAddAndGetCookie()
    {
        await driver.Navigate().GoToUrlAsync(Urls.WhereIs("animals"));

        var expiry = DateTimeOffset.Now.AddDays(1);

        await context.Storage.SetCookieAsync(new("fish", "cod", Urls.HostName)
        {
            Path = "/common/animals",
            HttpOnly = true,
            Secure = false,
            SameSite = SameSite.Lax,
            Expiry = expiry
        });

        var cookiesResult = await context.Storage.GetCookiesAsync();

        Assert.That(cookiesResult, Is.Not.Null);
        Assert.That(cookiesResult.Cookies, Has.Length.EqualTo(1));

        var cookie = cookiesResult.Cookies[0];

        Assert.That(cookie.Name, Is.EqualTo("fish"));
        Assert.That((cookie.Value as StringBytesValue).Value, Is.EqualTo("cod"));
        Assert.That(cookie.Path, Is.EqualTo("/common/animals"));
        Assert.That(cookie.HttpOnly, Is.True);
        Assert.That(cookie.Secure, Is.False);
        Assert.That(cookie.SameSite, Is.EqualTo(SameSite.Lax));
        Assert.That(cookie.Size, Is.EqualTo(7));
        Assert.That(cookie.Expiry, Is.EqualTo(expiry).Within(1).Seconds);
    }

    [Test]
    [IgnoreBrowser(Testing.NUnit.Browser.Edge, "GetCookiesAsync returns incorrect cookies: https://github.com/MicrosoftEdge/EdgeWebDriver/issues/194")]
    public async Task CanGetAllCookies()
    {
        await driver.Navigate().GoToUrlAsync(Urls.WhereIs("animals"));

        await driver.Manage().Cookies.AddCookieAsync(new("key1", "value1"));
        await driver.Manage().Cookies.AddCookieAsync(new("key2", "value2"));

        var cookiesResult = await bidi.Storage.GetCookiesAsync();

        Assert.That(cookiesResult, Is.Not.Null);
        Assert.That(cookiesResult.Cookies, Has.Length.EqualTo(2));
        Assert.That(cookiesResult.Cookies[0].Name, Is.EqualTo("key1"));
        Assert.That(cookiesResult.Cookies[1].Name, Is.EqualTo("key2"));
    }

    [Test]
    public async Task CanDeleteAllCookies()
    {
        await driver.Navigate().GoToUrlAsync(Urls.WhereIs("animals"));

        await driver.Manage().Cookies.AddCookieAsync(new("key1", "value1"));
        await driver.Manage().Cookies.AddCookieAsync(new("key2", "value2"));

        var result = await bidi.Storage.DeleteCookiesAsync();

        Assert.That(result, Is.Not.Null);

        var cookiesResult = await bidi.Storage.GetCookiesAsync();

        Assert.That(cookiesResult, Is.Not.Null);
        Assert.That(cookiesResult.Cookies.Count, Is.EqualTo(0));
    }

    [Test]
    [IgnoreBrowser(Testing.NUnit.Browser.Edge, "GetCookiesAsync returns incorrect cookies: https://github.com/MicrosoftEdge/EdgeWebDriver/issues/194")]
    public async Task CanDeleteCookieWithName()
    {
        await driver.Navigate().GoToUrlAsync(Urls.WhereIs("animals"));

        await driver.Manage().Cookies.AddCookieAsync(new("key1", "value1"));
        await driver.Manage().Cookies.AddCookieAsync(new("key2", "value2"));

        var result = await bidi.Storage.DeleteCookiesAsync(new() { Filter = new() { Name = "key1" } });

        Assert.That(result, Is.Not.Null);

        var cookiesResult = await bidi.Storage.GetCookiesAsync();

        Assert.That(cookiesResult, Is.Not.Null);
        Assert.That(cookiesResult.Cookies, Has.Length.EqualTo(1));
        Assert.That(cookiesResult.Cookies[0].Name, Is.EqualTo("key2"));
    }

    [Test]
    public async Task AddCookiesWithDifferentPathsThatAreRelatedToOurs()
    {
        await driver.Navigate().GoToUrlAsync(Urls.WhereIs("animals"));

        await context.Storage.SetCookieAsync(new("fish", "cod", Urls.HostName)
        {
            Path = "/common/animals"
        });

        await driver.Navigate().GoToUrlAsync(Urls.WhereIs("simpleTest"));

        var result = await driver.Manage().Cookies.GetAllCookiesAsync();

        Assert.That(result, Is.Empty);
    }
}
