// <copyright file="CookieTests.cs" company="Selenium Committers">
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
using System.Text;
using System.Text.RegularExpressions;
using OpenQA.Selenium.Internal;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class CookieTests : DriverTestFixture
{
    private readonly Random random = new Random();
    private bool isOnAlternativeHostName;
    private string hostname;

    [SetUp]
    public async Task GoToSimplePageAndDeleteCookies()
    {
        await GotoValidDomainAndClearCookies("simpleTest.html");
        await AssertNoCookiesArePresent();
    }

    [Test]
    public async Task ShouldGetCookieByName()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        string key = string.Format("key_{0}", random.Next());
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("document.cookie = arguments[0] + '=set';", key);

        Cookie cookie = await Driver.Manage().Cookies.GetCookieNamedAsync(key);
        Assert.That(cookie.Value, Is.EqualTo("set"));
    }

    [Test]
    public async Task ShouldBeAbleToAddCookie()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        string key = GenerateUniqueKey();
        string value = "foo";
        Cookie cookie = new Cookie(key, value);
        await AssertCookieIsNotPresentWithName(key);

        await Driver.Manage().Cookies.AddCookieAsync(cookie);

        await AssertCookieHasValue(key, value);
        Assert.That(await Driver.Manage().Cookies.GetAllCookiesAsync(), Does.Contain(cookie), "Cookie was not added successfully");
    }

    [Test]
    public async Task GetAllCookies()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        string key1 = GenerateUniqueKey();
        string key2 = GenerateUniqueKey();

        await AssertCookieIsNotPresentWithName(key1);
        await AssertCookieIsNotPresentWithName(key2);

        ReadOnlyCollection<Cookie> cookies = await Driver.Manage().Cookies.GetAllCookiesAsync();
        int count = cookies.Count;

        Cookie one = new Cookie(key1, "value");
        Cookie two = new Cookie(key2, "value");

        await Driver.Manage().Cookies.AddCookieAsync(one);
        await Driver.Manage().Cookies.AddCookieAsync(two);

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        cookies = await Driver.Manage().Cookies.GetAllCookiesAsync();
        Assert.That(cookies, Has.Count.EqualTo(count + 2));

        Assert.That(cookies, Does.Contain(one));
        Assert.That(cookies, Does.Contain(two));
    }

    [Test]
    public async Task DeleteAllCookies()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("document.cookie = 'foo=set';");
        await AssertSomeCookiesArePresent();

        await Driver.Manage().Cookies.DeleteAllCookiesAsync();

        await AssertNoCookiesArePresent();
    }

    [Test]
    public async Task DeleteCookieWithName()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        string key1 = GenerateUniqueKey();
        string key2 = GenerateUniqueKey();

        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("document.cookie = arguments[0] + '=set';", key1);
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("document.cookie = arguments[0] + '=set';", key2);

        await AssertCookieIsPresentWithName(key1);
        await AssertCookieIsPresentWithName(key2);

        await Driver.Manage().Cookies.DeleteCookieNamedAsync(key1);

        await AssertCookieIsNotPresentWithName(key1);
        await AssertCookieIsPresentWithName(key2);
    }

    [Test]
    public async Task ShouldNotDeleteCookiesWithASimilarName()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        string cookieOneName = "fish";
        Cookie cookie1 = new Cookie(cookieOneName, "cod");
        Cookie cookie2 = new Cookie(cookieOneName + "x", "earth");
        IOptions options = Driver.Manage();
        await AssertCookieIsNotPresentWithName(cookie1.Name);

        await options.Cookies.AddCookieAsync(cookie1);
        await options.Cookies.AddCookieAsync(cookie2);

        await AssertCookieIsPresentWithName(cookie1.Name);

        await options.Cookies.DeleteCookieNamedAsync(cookieOneName);

        Assert.That(await Driver.Manage().Cookies.GetAllCookiesAsync(), Does.Not.Contain(cookie1));
        Assert.That(await Driver.Manage().Cookies.GetAllCookiesAsync(), Does.Contain(cookie2));
    }

    [Test]
    public async Task AddCookiesWithDifferentPathsThatAreRelatedToOurs()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        Cookie cookie1 = new Cookie("fish", "cod", "/common/animals");
        Cookie cookie2 = new Cookie("planet", "earth", "/common/");
        IOptions options = Driver.Manage();
        await options.Cookies.AddCookieAsync(cookie1);
        await options.Cookies.AddCookieAsync(cookie2);

        UrlBuilder builder = Urls;
        await Driver.Navigate().GoToUrlAsync(builder.WhereIs("animals"));

        ReadOnlyCollection<Cookie> cookies = await options.Cookies.GetAllCookiesAsync();
        await AssertCookieIsPresentWithName(cookie1.Name);
        await AssertCookieIsPresentWithName(cookie2.Name);

        await Driver.Navigate().GoToUrlAsync(builder.WhereIs("simpleTest.html"));
        await AssertCookieIsNotPresentWithName(cookie1.Name);
    }

    [Test]
    public async Task GetCookiesInAFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("animals"));
        Cookie cookie1 = new Cookie("fish", "cod", "/common/animals");
        await Driver.Manage().Cookies.AddCookieAsync(cookie1);

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("frameWithAnimals.html"));
        await AssertCookieIsNotPresentWithName(cookie1.Name);

        await Driver.SwitchTo().FrameAsync("iframe1");
        await AssertCookieIsPresentWithName(cookie1.Name);
    }

    [Test]
    public async Task CannotGetCookiesWithPathDifferingOnlyInCase()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        string cookieName = "fish";
        await Driver.Manage().Cookies.AddCookieAsync(new Cookie(cookieName, "cod", "/Common/animals"));

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("animals"));
        Assert.That(await Driver.Manage().Cookies.GetCookieNamedAsync(cookieName), Is.Null);
    }

    [Test]
    public async Task ShouldNotGetCookieOnDifferentDomain()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        string cookieName = "fish";
        await Driver.Manage().Cookies.AddCookieAsync(new Cookie(cookieName, "cod"));
        await AssertCookieIsPresentWithName(cookieName);

        await Driver.Navigate().GoToUrlAsync(Urls.WhereElseIs("simpleTest.html"));

        await AssertCookieIsNotPresentWithName(cookieName);
    }

    [Test]
    public async Task ShouldBeAbleToAddToADomainWhichIsRelatedToTheCurrentDomain()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        // Cookies cannot be set on domain names with less than 2 dots, so
        // localhost is out. If we are in that boat, bail the test.
        string hostName = Urls.HostName;
        string[] hostNameParts = hostName.Split(new char[] { '.' });
        if (hostNameParts.Length < 3)
        {
            Assert.Ignore("Skipping test: Cookies can only be set on fully-qualified domain names.");
        }

        await AssertCookieIsNotPresentWithName("name");

        Regex replaceRegex = new Regex(".*?\\.");
        string shorter = replaceRegex.Replace(this.hostname, ".", 1);
        Cookie cookie = new Cookie("name", "value", shorter, "/", GetTimeInTheFuture());

        await Driver.Manage().Cookies.AddCookieAsync(cookie);

        await AssertCookieIsPresentWithName("name");
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE does not want to set cookie")]
    public async Task ShouldNotGetCookiesRelatedToCurrentDomainWithoutLeadingPeriod()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        string cookieName = "name";
        await AssertCookieIsNotPresentWithName(cookieName);

        Regex replaceRegex = new Regex(".*?\\.");
        string subdomain = replaceRegex.Replace(this.hostname, "subdomain.", 1);
        Cookie cookie = new Cookie(cookieName, "value", subdomain, "/", GetTimeInTheFuture());

        string originalUrl = await Driver.GetUrlAsync();
        string subdomainUrl = originalUrl.Replace(this.hostname, subdomain);
        await Driver.Navigate().GoToUrlAsync(subdomainUrl);
        await Driver.Manage().Cookies.AddCookieAsync(cookie);

        await Driver.Navigate().GoToUrlAsync(originalUrl);
        await AssertCookieIsNotPresentWithName(cookieName);
    }

    [Test]
    public async Task ShouldBeAbleToIncludeLeadingPeriodInDomainName()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        // Cookies cannot be set on domain names with less than 2 dots, so
        // localhost is out. If we are in that boat, bail the test.
        string hostName = Urls.HostName;
        string[] hostNameParts = hostName.Split(new char[] { '.' });
        if (hostNameParts.Length < 3)
        {
            Assert.Ignore("Skipping test: Cookies can only be set on fully-qualified domain names.");
        }

        await AssertCookieIsNotPresentWithName("name");

        // Replace the first part of the name with a period
        Regex replaceRegex = new Regex(".*?\\.");
        string shorter = replaceRegex.Replace(this.hostname, ".", 1);
        Cookie cookie = new Cookie("name", "value", shorter, "/", DateTime.Now.AddSeconds(100000));

        await Driver.Manage().Cookies.AddCookieAsync(cookie);

        await AssertCookieIsPresentWithName("name");
    }

    [Test]
    public async Task ShouldBeAbleToSetDomainToTheCurrentDomain()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        // Cookies cannot be set on domain names with less than 2 dots, so
        // localhost is out. If we are in that boat, bail the test.
        string hostName = Urls.HostName;
        string[] hostNameParts = hostName.Split(new char[] { '.' });
        if (hostNameParts.Length < 3)
        {
            Assert.Ignore("Skipping test: Cookies can only be set on fully-qualified domain names.");
        }

        Uri url = new Uri(await Driver.GetUrlAsync());
        String host = url.Host + ":" + url.Port.ToString();

        Cookie cookie1 = new Cookie("fish", "cod", host, "/", null);
        IOptions options = Driver.Manage();
        await options.Cookies.AddCookieAsync(cookie1);

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        ReadOnlyCollection<Cookie> cookies = await options.Cookies.GetAllCookiesAsync();
        Assert.That(cookies, Does.Contain(cookie1));
    }

    [Test]
    public async Task ShouldWalkThePathToDeleteACookie()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        Cookie cookie1 = new Cookie("fish", "cod");
        await Driver.Manage().Cookies.AddCookieAsync(cookie1);
        int count = (await Driver.Manage().Cookies.GetAllCookiesAsync()).Count;

        await Driver.Navigate().GoToUrlAsync(Urls.ChildPage);
        Cookie cookie2 = new Cookie("rodent", "hamster", "/common/child");
        await Driver.Manage().Cookies.AddCookieAsync(cookie2);
        count = (await Driver.Manage().Cookies.GetAllCookiesAsync()).Count;

        await Driver.Navigate().GoToUrlAsync(Urls.GrandchildPage);
        Cookie cookie3 = new Cookie("dog", "dalmatian", "/common/child/grandchild/");
        await Driver.Manage().Cookies.AddCookieAsync(cookie3);
        count = (await Driver.Manage().Cookies.GetAllCookiesAsync()).Count;

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("child/grandchild"));
        await Driver.Manage().Cookies.DeleteCookieNamedAsync("rodent");
        count = (await Driver.Manage().Cookies.GetAllCookiesAsync()).Count;

        Assert.That(await Driver.Manage().Cookies.GetCookieNamedAsync("rodent"), Is.Null);

        ReadOnlyCollection<Cookie> cookies = await Driver.Manage().Cookies.GetAllCookiesAsync();
        Assert.That(cookies, Has.Exactly(2).Items);
        Assert.That(cookies, Does.Contain(cookie1));
        Assert.That(cookies, Does.Contain(cookie3));

        await Driver.Manage().Cookies.DeleteAllCookiesAsync();
        await Driver.Navigate().GoToUrlAsync(Urls.GrandchildPage);
        await AssertNoCookiesArePresent();
    }

    [Test]
    public async Task ShouldIgnoreThePortNumberOfTheHostWhenSettingTheCookie()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        // Cookies cannot be set on domain names with less than 2 dots, so
        // localhost is out. If we are in that boat, bail the test.
        string hostName = Urls.HostName;
        string[] hostNameParts = hostName.Split(new char[] { '.' });
        if (hostNameParts.Length < 3)
        {
            Assert.Ignore("Skipping test: Cookies can only be set on fully-qualified domain names.");
        }

        Uri uri = new Uri(await Driver.GetUrlAsync());
        string host = string.Format("{0}:{1}", uri.Host, uri.Port);
        string cookieName = "name";
        await AssertCookieIsNotPresentWithName(cookieName);
        Cookie cookie = new Cookie(cookieName, "value", host, "/", null);
        await Driver.Manage().Cookies.AddCookieAsync(cookie);
        await AssertCookieIsPresentWithName(cookieName);
    }

    [Test]
    public async Task CookieEqualityAfterSetAndGet()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        DateTime time = DateTime.Now.AddDays(1);
        Cookie cookie1 = new Cookie("fish", "cod", null, "/common/animals", time);
        IOptions options = Driver.Manage();
        await options.Cookies.AddCookieAsync(cookie1);

        ReadOnlyCollection<Cookie> cookies = await options.Cookies.GetAllCookiesAsync();
        Cookie retrievedCookie = null;
        foreach (Cookie tempCookie in cookies)
        {
            if (cookie1.Equals(tempCookie))
            {
                retrievedCookie = tempCookie;
                break;
            }
        }

        Assert.That(retrievedCookie, Is.Not.Null);
        //Cookie.equals only compares name, domain and path
        Assert.That(retrievedCookie, Is.EqualTo(cookie1));
    }

    [Test]
    public async Task ShouldRetainCookieExpiry()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        // DateTime.Now contains milliseconds; the returned cookie expire date
        // will not. So we need to truncate the milliseconds.
        DateTime current = DateTime.Now;
        DateTime expireDate = new DateTime(current.Year, current.Month, current.Day, current.Hour, current.Minute, current.Second, DateTimeKind.Local).AddDays(1);

        Cookie addCookie = new Cookie("fish", "cod", "/common/animals", expireDate);
        IOptions options = Driver.Manage();
        await options.Cookies.AddCookieAsync(addCookie);

        Cookie retrieved = await options.Cookies.GetCookieNamedAsync("fish");
        Assert.That(retrieved, Is.Not.Null);
        Assert.That(retrieved.Expiry, Is.EqualTo(addCookie.Expiry), "Cookies are not equal");
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Chrome rejects the test server's TLS with net::ERR_SSL_PROTOCOL_ERROR")]
    [IgnoreBrowser(Browser.Edge, "Not tried yet; Chrome rejects the test server's TLS with net::ERR_SSL_PROTOCOL_ERROR")]
    [IgnoreBrowser(Browser.Firefox, "Java skips this in remote builds too", OnlyInRemoteBuilds = true)]
    [IgnoreBrowser(Browser.IE, "Browser does not handle untrusted SSL certificates.")]
    public async Task CanHandleSecureCookie()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIsSecure("animals"));

        Cookie addedCookie = new ReturnedCookie("fish", "cod", null, "/common/animals", null, true, false, null);
        await Driver.Manage().Cookies.AddCookieAsync(addedCookie);

        await Driver.Navigate().RefreshAsync();

        Cookie retrieved = await Driver.Manage().Cookies.GetCookieNamedAsync("fish");
        Assert.That(retrieved, Is.Not.Null);
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Chrome rejects the test server's TLS with net::ERR_SSL_PROTOCOL_ERROR")]
    [IgnoreBrowser(Browser.Edge, "Not tried yet; Chrome rejects the test server's TLS with net::ERR_SSL_PROTOCOL_ERROR")]
    [IgnoreBrowser(Browser.Firefox, "Java skips this in remote builds too", OnlyInRemoteBuilds = true)]
    [IgnoreBrowser(Browser.IE, "Browser does not handle untrusted SSL certificates.")]
    public async Task ShouldRetainCookieSecure()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIsSecure("animals"));

        ReturnedCookie addedCookie = new ReturnedCookie("fish", "cod", string.Empty, "/common/animals", null, true, false, null);

        await Driver.Manage().Cookies.AddCookieAsync(addedCookie);

        await Driver.Navigate().RefreshAsync();

        Cookie retrieved = await Driver.Manage().Cookies.GetCookieNamedAsync("fish");
        Assert.That(retrieved, Is.Not.Null);
        Assert.That(retrieved.Secure, "Secure attribute not set to true");
    }

    [Test]
    public async Task CanHandleHttpOnlyCookie()
    {
        StringBuilder url = new StringBuilder(Urls.WhereIs("cookie"));
        url.Append("?action=add");
        url.Append("&name=").Append("fish");
        url.Append("&value=").Append("cod");
        url.Append("&path=").Append("/common/animals");
        url.Append("&httpOnly=").Append("true");

        await Driver.Navigate().GoToUrlAsync(url.ToString());

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("animals"));
        Cookie retrieved = await Driver.Manage().Cookies.GetCookieNamedAsync("fish");
        Assert.That(retrieved, Is.Not.Null);
    }

    [Test]
    public async Task ShouldRetainHttpOnlyFlag()
    {
        StringBuilder url = new StringBuilder(Urls.WhereElseIs("cookie"));
        url.Append("?action=add");
        url.Append("&name=").Append("fish");
        url.Append("&value=").Append("cod");
        url.Append("&path=").Append("/common/animals");
        url.Append("&httpOnly=").Append("true");

        await Driver.Navigate().GoToUrlAsync(url.ToString());

        await Driver.Navigate().GoToUrlAsync(Urls.WhereElseIs("animals"));

        Cookie retrieved = await Driver.Manage().Cookies.GetCookieNamedAsync("fish");
        Assert.That(retrieved, Is.Not.Null);
        Assert.That(retrieved.IsHttpOnly, "HttpOnly attribute not set to true");
    }

    [Test]
    public async Task SettingACookieThatExpiredInThePast()
    {
        DateTime expires = DateTime.Now.AddSeconds(-1000);
        Cookie cookie = new Cookie("expired", "yes", "/common/animals", expires);
        IOptions options = Driver.Manage();
        await options.Cookies.AddCookieAsync(cookie);

        cookie = await options.Cookies.GetCookieNamedAsync("expired");
        Assert.That(cookie, Is.Null, "Cookie expired before it was set, so nothing should be returned: " + cookie);
    }

    [Test]
    public async Task CanSetCookieWithoutOptionalFieldsSet()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        string key = GenerateUniqueKey();
        string value = "foo";
        Cookie cookie = new Cookie(key, value);
        await AssertCookieIsNotPresentWithName(key);

        await Driver.Manage().Cookies.AddCookieAsync(cookie);

        await AssertCookieHasValue(key, value);
    }

    [Test]
    public async Task DeleteNotExistedCookie()
    {
        String key = GenerateUniqueKey();
        await AssertCookieIsNotPresentWithName(key);

        await Driver.Manage().Cookies.DeleteCookieNamedAsync(key);
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE does not want to set cookie")]
    public async Task DeleteAllCookiesDifferentUrls()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        Cookie cookie1 = new Cookie("fish1", "cod", Urls.HostName, null, null);
        Cookie cookie2 = new Cookie("fish2", "tune", Urls.AlternateHostName, null, null);

        string url1 = Urls.WhereIs("");
        string url2 = Urls.WhereElseIs("");

        IOptions options = Driver.Manage();

        await options.Cookies.AddCookieAsync(cookie1);
        await AssertCookieIsPresentWithName(cookie1.Name);

        await Driver.Navigate().GoToUrlAsync(url2);
        await options.Cookies.AddCookieAsync(cookie2);
        await AssertCookieIsNotPresentWithName(cookie1.Name);
        await AssertCookieIsPresentWithName(cookie2.Name);

        await Driver.Navigate().GoToUrlAsync(url1);
        await AssertCookieIsPresentWithName(cookie1.Name);
        await AssertCookieIsNotPresentWithName(cookie2.Name);

        await options.Cookies.DeleteAllCookiesAsync();
        await AssertCookieIsNotPresentWithName(cookie1.Name);

        await Driver.Navigate().GoToUrlAsync(url2);
        await AssertCookieIsPresentWithName(cookie2.Name);
    }

    [Test]
    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void ShouldThrowWhenGetInvalidCookieByName(string cookieName)
    {
        var getCookieAction = async () => await Driver.Manage().Cookies.GetCookieNamedAsync(cookieName);

        Assert.That(getCookieAction, Throws.ArgumentException);
    }

    [Test]
    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void ShouldThrowWhenDeleteInvalidCookieByName(string cookieName)
    {
        var deleteCookieAction = async () => await Driver.Manage().Cookies.DeleteCookieNamedAsync(cookieName);

        Assert.That(deleteCookieAction, Throws.ArgumentException);
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    public async Task CanSetCookiesOnADifferentPathOfTheSameHost()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        Cookie cookie1 = new Cookie("fish", "cod", "/common/animals");
        Cookie cookie2 = new Cookie("planet", "earth", "/common/galaxy");

        IOptions options = Driver.Manage();
        ReadOnlyCollection<Cookie> count = await options.Cookies.GetAllCookiesAsync();

        await options.Cookies.AddCookieAsync(cookie1);
        await options.Cookies.AddCookieAsync(cookie2);

        string url = Urls.WhereIs("animals");
        await Driver.Navigate().GoToUrlAsync(url);
        ReadOnlyCollection<Cookie> cookies = await options.Cookies.GetAllCookiesAsync();

        Assert.That(cookies, Does.Contain(cookie1));
        Assert.That(cookies, Does.Not.Contain(cookie2));

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("galaxy"));
        cookies = await options.Cookies.GetAllCookiesAsync();
        Assert.That(cookies, Does.Not.Contain(cookie1));
        Assert.That(cookies, Does.Contain(cookie2));
    }

    [Test]
    public async Task ShouldNotBeAbleToSetDomainToSomethingThatIsUnrelatedToTheCurrentDomain()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        Cookie cookie1 = new Cookie("fish", "cod");
        IOptions options = Driver.Manage();
        await options.Cookies.AddCookieAsync(cookie1);

        string url = Urls.WhereElseIs("simpleTest.html");
        await Driver.Navigate().GoToUrlAsync(url);

        Assert.That(await options.Cookies.GetCookieNamedAsync("fish"), Is.Null);
    }

    [Test]
    public async Task GetCookieDoesNotRetrieveBeyondCurrentDomain()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        Cookie cookie1 = new Cookie("fish", "cod");
        IOptions options = Driver.Manage();
        await options.Cookies.AddCookieAsync(cookie1);

        String url = Urls.WhereElseIs("");
        await Driver.Navigate().GoToUrlAsync(url);

        ReadOnlyCollection<Cookie> cookies = await options.Cookies.GetAllCookiesAsync();
        Assert.That(cookies, Does.Not.Contain(cookie1));
    }

    [Test]
    public async Task ShouldAddCookieToCurrentDomainAndPath()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        // Cookies cannot be set on domain names with less than 2 dots, so
        // localhost is out. If we are in that boat, bail the test.
        string hostName = Urls.HostName;
        string[] hostNameParts = hostName.Split(new char[] { '.' });
        if (hostNameParts.Length < 3)
        {
            Assert.Ignore("Skipping test: Cookies can only be set on fully-qualified domain names.");
        }

        await Driver.Navigate().GoToUrlAsync(Urls.MacbethPage);
        IOptions options = Driver.Manage();
        Cookie cookie = new Cookie("Homer", "Simpson", this.hostname, "/common", null);
        await options.Cookies.AddCookieAsync(cookie);
        ReadOnlyCollection<Cookie> cookies = await options.Cookies.GetAllCookiesAsync();
        Assert.That(cookies, Does.Contain(cookie), "Valid cookie was not returned");
    }

    [Test]
    public async Task ShouldNotShowCookieAddedToDifferentDomain()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            Assert.Ignore("Not on a standard domain for cookies (localhost doesn't count).");
        }

        await Driver.Navigate().GoToUrlAsync(Urls.MacbethPage);
        IOptions options = Driver.Manage();
        Cookie cookie = new Cookie("Bart", "Simpson", Urls.HostName + ".com", "/common", null);
        Assert.That(
            async () => await options.Cookies.AddCookieAsync(cookie),
            Throws.InstanceOf<WebDriverException>().Or.InstanceOf<InvalidOperationException>());

        ReadOnlyCollection<Cookie> cookies = await options.Cookies.GetAllCookiesAsync();
        Assert.That(cookies, Does.Not.Contain(cookie), "Invalid cookie was returned");
    }

    [Test]
    public async Task ShouldNotShowCookieAddedToDifferentPath()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        // Cookies cannot be set on domain names with less than 2 dots, so
        // localhost is out. If we are in that boat, bail the test.
        string hostName = Urls.HostName;
        string[] hostNameParts = hostName.Split(new char[] { '.' });
        if (hostNameParts.Length < 3)
        {
            Assert.Ignore("Skipping test: Cookies can only be set on fully-qualified domain names.");
        }

        await Driver.Navigate().GoToUrlAsync(Urls.MacbethPage);
        IOptions options = Driver.Manage();
        Cookie cookie = new Cookie("Lisa", "Simpson", Urls.HostName, "/commonIDoNotExist", null);
        await options.Cookies.AddCookieAsync(cookie);
        ReadOnlyCollection<Cookie> cookies = await options.Cookies.GetAllCookiesAsync();
        Assert.That(cookies, Does.Not.Contain(cookie), "Invalid cookie was returned");
    }

    [Test]
    public async Task ShouldThrowExceptionWhenAddingCookieToCookieAverseDocument()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        // URLs using a non-network scheme (like "about:" or "data:") are
        // averse to cookies, and should throw an InvalidCookieDomainException.
        await Driver.Navigate().GoToUrlAsync("about:blank");

        IOptions options = Driver.Manage();
        Cookie cookie = new Cookie("question", "dunno");
        Assert.That(
            async () => await options.Cookies.AddCookieAsync(cookie),
            Throws.InstanceOf<InvalidCookieDomainException>().Or.InstanceOf<InvalidOperationException>());
    }

    [Test]
    public async Task ShouldReturnNullBecauseCookieRetainsExpiry()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        Cookie addCookie = new Cookie("fish", "cod", "/common/animals", DateTime.Now.AddHours(-1));
        IOptions options = Driver.Manage();
        await options.Cookies.AddCookieAsync(addCookie);

        Cookie retrieved = await options.Cookies.GetCookieNamedAsync("fish");
        Assert.That(retrieved, Is.Null);
    }

    [Test]
    public async Task ShouldAddCookieToCurrentDomain()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.MacbethPage);
        IOptions options = Driver.Manage();
        Cookie cookie = new Cookie("Marge", "Simpson", "/");
        await options.Cookies.AddCookieAsync(cookie);
        ReadOnlyCollection<Cookie> cookies = await options.Cookies.GetAllCookiesAsync();
        Assert.That(cookies, Does.Contain(cookie), "Valid cookie was not returned");
    }

    [Test]
    public async Task ShouldDeleteCookie()
    {
        if (!await CheckIsOnValidHostNameForCookieTests())
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.MacbethPage);
        IOptions options = Driver.Manage();
        Cookie cookieToDelete = new Cookie("answer", "42");
        Cookie cookieToKeep = new Cookie("canIHaz", "Cheeseburguer");
        await options.Cookies.AddCookieAsync(cookieToDelete);
        await options.Cookies.AddCookieAsync(cookieToKeep);
        ReadOnlyCollection<Cookie> cookies = await options.Cookies.GetAllCookiesAsync();
        await options.Cookies.DeleteCookieAsync(cookieToDelete);
        ReadOnlyCollection<Cookie> cookies2 = await options.Cookies.GetAllCookiesAsync();
        Assert.That(cookies2, Does.Not.Contain(cookieToDelete), "Cookie was not deleted successfully");
        Assert.That(cookies2, Does.Contain(cookieToKeep), "Valid cookie was not returned");
    }

    //////////////////////////////////////////////
    // Support functions
    //////////////////////////////////////////////

    private async Task GotoValidDomainAndClearCookies(string page)
    {
        this.hostname = null;
        String hostname = Urls.HostName;
        if (await IsValidHostNameForCookieTests(hostname))
        {
            this.isOnAlternativeHostName = false;
            this.hostname = hostname;
        }

        hostname = Urls.AlternateHostName;
        if (this.hostname == null && await IsValidHostNameForCookieTests(hostname))
        {
            this.isOnAlternativeHostName = true;
            this.hostname = hostname;
        }

        await GoToPage(page);

        await Driver.Manage().Cookies.DeleteAllCookiesAsync();
        if ((await Driver.Manage().Cookies.GetAllCookiesAsync()).Count != 0)
        {
            // If cookies are still present, restart the driver and try again.
            // This may mask some errors, where DeleteAllCookies doesn't fully
            // delete all it should, but that's a tradeoff we need to be willing
            // to make.
            await CreateFreshDriverAsync();
            await GoToPage(page);
        }
    }

    private async Task<bool> CheckIsOnValidHostNameForCookieTests()
    {
        bool correct = this.hostname != null && await IsValidHostNameForCookieTests(this.hostname);
        if (!correct)
        {
            Console.WriteLine("Skipping test: unable to find domain name to use");
        }

        return correct;
    }

    private async Task GoToPage(String pageName)
    {
        await Driver.Navigate().GoToUrlAsync(this.isOnAlternativeHostName ? Urls.WhereElseIs(pageName) : Urls.WhereIs(pageName));
    }

    private async Task GoToOtherPage(String pageName)
    {
        await Driver.Navigate().GoToUrlAsync(this.isOnAlternativeHostName ? Urls.WhereIs(pageName) : Urls.WhereElseIs(pageName));
    }

    private async Task<bool> IsValidHostNameForCookieTests(string hostname)
    {
        // TODO(JimEvan): Some coverage is better than none, so we
        // need to ignore the fact that localhost cookies are problematic.
        // Re-enable this when we have a better solution per DanielWagnerHall.
        // ChromeDriver2 has trouble with localhost. IE and Firefox don't.
        // return !IsIpv4Address(hostname) && "localhost" != hostname;
        bool isLocalHostOkay = !("localhost" == hostname && !await TestUtilities.IsInternetExplorer(Driver));

        return !IsIpv4Address(hostname) && isLocalHostOkay;
    }

    private static bool IsIpv4Address(string addrString)
    {
        return Regex.IsMatch(addrString, "\\d{1,3}(?:\\.\\d{1,3}){3}");
    }

    private string GenerateUniqueKey()
    {
        return string.Format("key_{0}", random.Next());
    }

    private async Task<string> GetDocumentCookieOrNull()
    {
        if (Driver is not IJavaScriptExecutor jsDriver)
        {
            return null;
        }
        try
        {
            return (string)await jsDriver.ExecuteScriptAsync("return document.cookie");
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private async Task AssertNoCookiesArePresent()
    {
        Assert.That(await Driver.Manage().Cookies.GetAllCookiesAsync(), Is.Empty, "Cookies were not empty");
        string documentCookie = await GetDocumentCookieOrNull();
        if (documentCookie != null)
        {
            Assert.That(documentCookie, Is.Empty, "Cookies were not empty");
        }
    }

    private async Task AssertSomeCookiesArePresent()
    {
        Assert.That(await Driver.Manage().Cookies.GetAllCookiesAsync(), Is.Not.Empty, "Cookies were empty");
        String documentCookie = await GetDocumentCookieOrNull();
        if (documentCookie != null)
        {
            Assert.That(documentCookie, Is.Not.Empty, "Cookies were empty");
        }
    }

    private async Task AssertCookieIsNotPresentWithName(string key)
    {
        Assert.That(await Driver.Manage().Cookies.GetCookieNamedAsync(key), Is.Null, "Cookie was present with name " + key);
        string documentCookie = await GetDocumentCookieOrNull();
        if (documentCookie != null)
        {
            Assert.That(documentCookie, Does.Not.Contain(key + "="));
        }
    }

    private async Task AssertCookieIsPresentWithName(string key)
    {
        Assert.That(await Driver.Manage().Cookies.GetCookieNamedAsync(key), Is.Not.Null, "Cookie was present with name " + key);
        string documentCookie = await GetDocumentCookieOrNull();
        if (documentCookie != null)
        {
            Assert.That(documentCookie, Does.Contain(key + "="));
        }
    }

    private async Task AssertCookieHasValue(string key, string value)
    {
        Assert.That((await Driver.Manage().Cookies.GetCookieNamedAsync(key)).Value, Is.EqualTo(value), "Cookie had wrong value");
        string documentCookie = await GetDocumentCookieOrNull();
        if (documentCookie != null)
        {
            Assert.That(documentCookie, Does.Contain(key + "=" + value));
        }
    }

    private DateTime GetTimeInTheFuture()
    {
        return DateTime.Now.Add(TimeSpan.FromMilliseconds(100000));
    }
}
