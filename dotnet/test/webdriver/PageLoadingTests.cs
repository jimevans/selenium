// <copyright file="PageLoadingTests.cs" company="Selenium Committers">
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


namespace OpenQA.Selenium.Tests;

[TestFixture]
public class PageLoadingTests : DriverTestFixture
{
    private IWebDriver localDriver;

    [SetUp]
    public async Task RestartOriginalDriver()
    {
        if (Driver is null)
        {
            await CreateFreshDriverAsync();
        }
    }

    [TearDown]
    public void QuitAdditionalDriver()
    {
        if (localDriver != null)
        {
            localDriver.Dispose();
            localDriver = null;
        }
    }

    [Test]
    public async Task NoneStrategyShouldNotWaitForPageToLoad()
    {
        await InitLocalDriver(PageLoadStrategy.None);

        string slowPage = Urls.WhereIs("sleep?time=5");

        DateTime start = DateTime.Now;
        await localDriver.Navigate().GoToUrlAsync(slowPage);
        DateTime end = DateTime.Now;

        TimeSpan duration = end - start;
        // The slow loading resource on that page takes 6 seconds to return,
        // but with 'none' page loading strategy 'get' operation should not wait.
        Assert.That(duration.TotalMilliseconds, Is.LessThan(1000), "Took too long to load page: " + duration.TotalMilliseconds);
    }

    [Test]
    public async Task NoneStrategyShouldNotWaitForPageToRefresh()
    {
        await InitLocalDriver(PageLoadStrategy.None);

        string slowPage = Urls.WhereIs("sleep?time=5");

        // We discard the element, but want a check to make sure the page is loaded
        await WaitForAsync(async () => await localDriver.FindElementAsync(By.TagName("body")), TimeSpan.FromSeconds(10), "did not find body");

        DateTime start = DateTime.Now;
        await localDriver.Navigate().RefreshAsync();
        DateTime end = DateTime.Now;

        TimeSpan duration = end - start;
        // The slow loading resource on that page takes 6 seconds to return,
        // but with 'none' page loading strategy 'refresh' operation should not wait.
        Assert.That(duration.TotalMilliseconds, Is.LessThan(1000), "Took too long to load page: " + duration.TotalMilliseconds);
    }

    [Test]
    public async Task EagerStrategyShouldNotWaitForResources()
    {
        await InitLocalDriver(PageLoadStrategy.Eager);

        string slowPage = Urls.WhereIs("slowLoadingResourcePage.html");

        DateTime start = DateTime.Now;
        await localDriver.Navigate().GoToUrlAsync(slowPage);
        // We discard the element, but want a check to make sure the GET actually
        // completed.
        await WaitForAsync(async () => await localDriver.FindElementAsync(By.Id("peas")), TimeSpan.FromSeconds(10), "did not find element");
        DateTime end = DateTime.Now;

        // The slow loading resource on that page takes 6 seconds to return. If we
        // waited for it, our load time should be over 6 seconds.
        TimeSpan duration = end - start;
        Assert.That(duration.TotalMilliseconds, Is.LessThan(5 * 1000), "Took too long to load page: " + duration.TotalMilliseconds);
    }

    [Test]
    public async Task EagerStrategyShouldNotWaitForResourcesOnRefresh()
    {
        await InitLocalDriver(PageLoadStrategy.Eager);

        string slowPage = Urls.WhereIs("slowLoadingResourcePage.html");
        await localDriver.Navigate().GoToUrlAsync(slowPage);

        // We discard the element, but want a check to make sure the GET actually
        // completed.
        await WaitForAsync(async () => await localDriver.FindElementAsync(By.Id("peas")), TimeSpan.FromSeconds(10), "did not find element");

        DateTime start = DateTime.Now;
        await localDriver.Navigate().RefreshAsync();
        // We discard the element, but want a check to make sure the GET actually
        // completed.
        await WaitForAsync(async () => await localDriver.FindElementAsync(By.Id("peas")), TimeSpan.FromSeconds(10), "did not find element");
        DateTime end = DateTime.Now;

        // The slow loading resource on that page takes 6 seconds to return. If we
        // waited for it, our load time should be over 6 seconds.
        TimeSpan duration = end - start;
        Assert.That(duration.TotalMilliseconds, Is.LessThan(5 * 1000), "Took too long to load page: " + duration.TotalMilliseconds);
    }

    [Test]
    public async Task EagerStrategyShouldWaitForDocumentToBeLoaded()
    {
        await InitLocalDriver(PageLoadStrategy.Eager);

        string slowPage = Urls.WhereIs("sleep?time=3");

        await localDriver.Navigate().GoToUrlAsync(slowPage);

        // We discard the element, but want a check to make sure the GET actually completed.
        await WaitForAsync(async () => await localDriver.FindElementAsync(By.TagName("body")), TimeSpan.FromSeconds(10), "did not find body");
    }

    [Test]
    public async Task NormalStrategyShouldWaitForDocumentToBeLoaded()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Hello WebDriver"));
    }

    [Test]
    public async Task ShouldFollowRedirectsSentInTheHttpResponseHeaders()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.RedirectPage);
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task ShouldFollowMetaRedirects()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MetaRedirectPage);
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "We Arrive Here"; }, "Browser title was not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task ShouldBeAbleToGetAFragmentOnTheCurrentPage()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage + "#text");
        await Driver.FindElementAsync(By.Id("id1"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true)]
    public void ShouldThrowIfUrlIsMalformed()
    {
        Assert.That(async () => await Driver.Navigate().GoToUrlAsync("www.test.com"), Throws.InstanceOf<WebDriverException>());
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true)]
    public void ShouldThrowIfUrlIsMalformedInPortPart()
    {
        Assert.That(async () => await Driver.Navigate().GoToUrlAsync("http://localhost:30001bla"), Throws.InstanceOf<WebDriverException>());
    }

    [Test]
    public async Task ShouldReturnUrlOnNotExistedPage()
    {
        string url = Urls.WhereIs("not_existed_page.html");
        await Driver.Navigate().GoToUrlAsync(url);
        Assert.That(await Driver.GetUrlAsync(), Is.EqualTo(url));
    }

    [Test]
    public async Task ShouldBeAbleToLoadAPageWithFramesetsAndWaitUntilAllFramesAreLoaded()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);

        await Driver.SwitchTo().FrameAsync(0);
        IWebElement pageNumber = await Driver.FindElementAsync(By.XPath("//span[@id='pageNumber']"));
        Assert.That((await pageNumber.GetTextAsync()).Trim(), Is.EqualTo("1"));

        await (await Driver.SwitchTo().DefaultContentAsync()).SwitchTo().FrameAsync(1);
        pageNumber = await Driver.FindElementAsync(By.XPath("//span[@id='pageNumber']"));
        Assert.That((await pageNumber.GetTextAsync()).Trim(), Is.EqualTo("2"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true)]
    public async Task ShouldDoNothingIfThereIsNothingToGoBackTo()
    {
        string originalTitle = await Driver.GetTitleAsync();
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        await Driver.Navigate().BackAsync();
        // We may have returned to the browser's home page
        string currentTitle = await Driver.GetTitleAsync();
        Assert.That(currentTitle, Is.EqualTo(originalTitle).Or.EqualTo("We Leave From Here"));
        if (await Driver.GetTitleAsync() == originalTitle)
        {
            await Driver.Navigate().BackAsync();
            Assert.That(await Driver.GetTitleAsync(), Is.EqualTo(originalTitle));
        }
    }

    [Test]
    public async Task ShouldBeAbleToNavigateBackInTheBrowserHistory()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        await (await Driver.FindElementAsync(By.Id("imageButton"))).SubmitAsync();
        await WaitForAsync(TitleToBeEqualTo("We Arrive Here"), "Browser title was not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));

        await Driver.Navigate().BackAsync();
        await WaitForAsync(TitleToBeEqualTo("We Leave From Here"), "Browser title was not 'We Leave From Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Leave From Here"));
    }

    [Test]
    public async Task ShouldBeAbleToNavigateBackInTheBrowserHistoryInPresenceOfIframes()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        await (await Driver.FindElementAsync(By.Name("sameWindow"))).ClickAsync();
        await WaitForAsync(TitleToBeEqualTo("This page has iframes"), "Browser title was not 'This page has iframes'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("This page has iframes"));

        await Driver.Navigate().BackAsync();
        await WaitForAsync(TitleToBeEqualTo("XHTML Test Page"), "Browser title was not 'XHTML Test Page'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    public async Task ShouldBeAbleToNavigateForwardsInTheBrowserHistory()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        await (await Driver.FindElementAsync(By.Id("imageButton"))).SubmitAsync();
        await WaitForAsync(TitleToBeEqualTo("We Arrive Here"), "Browser title was not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));

        await Driver.Navigate().BackAsync();
        await WaitForAsync(TitleToBeEqualTo("We Leave From Here"), "Browser title was not 'We Leave From Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Leave From Here"));

        await Driver.Navigate().ForwardAsync();
        await WaitForAsync(TitleToBeEqualTo("We Arrive Here"), "Browser title was not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Chrome rejects the test server's TLS with net::ERR_SSL_PROTOCOL_ERROR")]
    [IgnoreBrowser(Browser.Edge, "Not tried yet; Chrome rejects the test server's TLS with net::ERR_SSL_PROTOCOL_ERROR")]
    [IgnoreBrowser(Browser.IE, "Browser does not support using insecure SSL certs")]
    [IgnoreBrowser(Browser.Safari, "Browser does not support using insecure SSL certs")]
    public async Task ShouldBeAbleToAccessPagesWithAnInsecureSslCertificate()
    {
        String url = Urls.WhereIsSecure("simpleTest.html");
        await Driver.Navigate().GoToUrlAsync(url);

        // This should work
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Hello WebDriver"));
    }

    [Test]
    public async Task ShouldBeAbleToRefreshAPage()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        await Driver.Navigate().RefreshAsync();

        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    /// <summary>
    /// see <a href="http://code.google.com/p/selenium/issues/detail?id=208">Issue 208</a>
    /// </summary>
    [Test]
    [IgnoreBrowser(Browser.IE, "Browser does, in fact, hang in this case.")]
    [IgnoreBrowser(Browser.Firefox, "Browser does, in fact, hang in this case.", OnlyOverClassicHttp = true)]
    public async Task ShouldNotHangIfDocumentOpenCallIsNeverFollowedByDocumentCloseCall()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DocumentWrite);

        // If this command succeeds, then all is well.
        await Driver.FindElementAsync(By.XPath("//body"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true)]
    public async Task ShouldSetAndGetPageLoadTimeout()
    {
        ITimeouts timeouts = Driver.Manage().Timeouts();
        Assert.That(await timeouts.GetPageLoadAsync(), Is.EqualTo(TimeSpan.FromMilliseconds(300_000)));

        try
        {
            await timeouts.SetPageLoadAsync(TimeSpan.FromMilliseconds(3000));

            Assert.That(await timeouts.GetPageLoadAsync(), Is.EqualTo(TimeSpan.FromMilliseconds(3000)));
        }
        finally
        {
            await timeouts.SetPageLoadAsync(TimeSpan.FromMilliseconds(300_000));
        }
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task PageLoadTimeoutCanBeChanged()
    {
        await TestPageLoadTimeoutIsEnforced(2);
        await TestPageLoadTimeoutIsEnforced(3);
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task CanHandleSequentialPageLoadTimeouts()
    {
        long pageLoadTimeout = 2;
        long pageLoadTimeBuffer = 10;
        string slowLoadingPageUrl = Urls.WhereIs("sleep?time=" + (pageLoadTimeout + pageLoadTimeBuffer));
        await Driver.Manage().Timeouts().SetPageLoadAsync(TimeSpan.FromSeconds(2));
        await AssertPageLoadTimeoutIsEnforced(async () => await Driver.Navigate().GoToUrlAsync(slowLoadingPageUrl), pageLoadTimeout, pageLoadTimeBuffer);
        await AssertPageLoadTimeoutIsEnforced(async () => await Driver.Navigate().GoToUrlAsync(slowLoadingPageUrl), pageLoadTimeout, pageLoadTimeBuffer);
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldTimeoutIfAPageTakesTooLongToLoad()
    {
        try
        {
            await TestPageLoadTimeoutIsEnforced(2);
        }
        finally
        {
            await Driver.Manage().Timeouts().SetPageLoadAsync(TimeSpan.FromSeconds(300));
        }

        // Load another page after get() timed out but before test HTTP server served previous page.
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await WaitForAsync(TitleToBeEqualTo("XHTML Test Page"), "Title was not expected value");
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldTimeoutIfAPageTakesTooLongToLoadAfterClick()
    {
        await Driver.Manage().Timeouts().SetPageLoadAsync(TimeSpan.FromSeconds(2));

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("page_with_link_to_slow_loading_page.html"));
        IWebElement link = await WaitForAsync(async () => await Driver.FindElementAsync(By.Id("link-to-slow-loading-page")), "Could not find link");

        try
        {
            await AssertPageLoadTimeoutIsEnforced(async () => await link.ClickAsync(), 2, 3);
        }
        finally
        {
            await Driver.Manage().Timeouts().SetPageLoadAsync(TimeSpan.FromSeconds(300));
        }

        // Load another page after get() timed out but before test HTTP server served previous page.
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await WaitForAsync(TitleToBeEqualTo("XHTML Test Page"), "Title was not expected value");
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldTimeoutIfAPageTakesTooLongToRefresh()
    {
        // Get the sleeping servlet with a pause of 5 seconds
        string slowLoadingPageUrl = Urls.WhereIs("sleep?time=5");
        await Driver.Navigate().GoToUrlAsync(slowLoadingPageUrl);

        await Driver.Manage().Timeouts().SetPageLoadAsync(TimeSpan.FromSeconds(2));

        try
        {
            await AssertPageLoadTimeoutIsEnforced(() => Driver.Navigate().RefreshAsync(), 2, 4);
        }
        finally
        {
            await Driver.Manage().Timeouts().SetPageLoadAsync(TimeSpan.FromSeconds(300));
        }

        // Load another page after get() timed out but before test HTTP server served previous page.
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await WaitForAsync(TitleToBeEqualTo("XHTML Test Page"), "Title was not expected value");
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Chrome driver does, in fact, stop loading page after a timeout.")]
    [IgnoreBrowser(Browser.Edge, "Edge driver does, in fact, stop loading page after a timeout.")]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldNotStopLoadingPageAfterTimeout()
    {
        try
        {
            await TestPageLoadTimeoutIsEnforced(1);
        }
        finally
        {
            await Driver.Manage().Timeouts().SetPageLoadAsync(TimeSpan.FromSeconds(300));
        }

        await WaitForAsync(async () =>
        {
            try
            {
                string text = await (await Driver.FindElementAsync(By.TagName("body"))).GetTextAsync();
                return text.Contains("Slept for 11s");
            }
            catch (NoSuchElementException)
            {
            }
            catch (StaleElementReferenceException)
            {
            }
            return false;
        }, TimeSpan.FromSeconds(30), "Did not find expected text");
    }

    private Func<Task<bool>> TitleToBeEqualTo(string expectedTitle)
    {
        return async () => { return await Driver.GetTitleAsync() == expectedTitle; };
    }

    /**
     * Sets given pageLoadTimeout to the {@link #driver} and asserts that attempt to navigate to a
     * page that takes much longer (10 seconds longer) to load results in a TimeoutException.
     * <p>
     * Side effects: 1) {@link #driver} is configured to use given pageLoadTimeout,
     * 2) test HTTP server still didn't serve the page to browser (some browsers may still
     * be waiting for the page to load despite the fact that driver responded with the timeout).
     * </p>
     */
    private async Task TestPageLoadTimeoutIsEnforced(long webDriverPageLoadTimeoutInSeconds)
    {
        // Test page will load this many seconds longer than WD pageLoadTimeout.
        long pageLoadTimeBufferInSeconds = 10;
        string slowLoadingPageUrl = Urls.WhereIs("sleep?time=" + (webDriverPageLoadTimeoutInSeconds + pageLoadTimeBufferInSeconds));
        await Driver.Manage().Timeouts().SetPageLoadAsync(TimeSpan.FromSeconds(webDriverPageLoadTimeoutInSeconds));
        await AssertPageLoadTimeoutIsEnforced(async () => await Driver.Navigate().GoToUrlAsync(slowLoadingPageUrl), webDriverPageLoadTimeoutInSeconds, pageLoadTimeBufferInSeconds);
    }

    private async Task AssertPageLoadTimeoutIsEnforced(Func<Task> action, long webDriverPageLoadTimeoutInSeconds, long pageLoadTimeBufferInSeconds)
    {
        DateTime start = DateTime.Now;
        Assert.That(() => action(), Throws.InstanceOf<WebDriverTimeoutException>(), "I should have timed out after " + webDriverPageLoadTimeoutInSeconds + " seconds");
        DateTime end = DateTime.Now;
        TimeSpan duration = end - start;
        Assert.That(duration.TotalSeconds, Is.GreaterThan(webDriverPageLoadTimeoutInSeconds));
        Assert.That(duration.TotalSeconds, Is.LessThan(webDriverPageLoadTimeoutInSeconds + pageLoadTimeBufferInSeconds));
    }

    private async Task InitLocalDriver(PageLoadStrategy strategy)
    {
        await CloseDriverAsync();
        if (localDriver != null)
        {
            await localDriver.QuitAsync();
        }

        PageLoadStrategyOptions options = new PageLoadStrategyOptions();
        options.PageLoadStrategy = strategy;
        localDriver = await CreateDriverInstanceAsync(options);
    }

    private class PageLoadStrategyOptions : DriverOptions
    {
        public override void AddAdditionalOption(string capabilityName, object capabilityValue)
        {
        }

        public override ICapabilities ToCapabilities()
        {
            return null;
        }
    }
}
