// <copyright file="ClickTests.cs" company="Selenium Committers">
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
public class ClickTests : DriverTestFixture
{
    [SetUp]
    public async Task SetupMethod()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClicksPage);
    }

    [TearDown]
    public async Task TearDownMethod()
    {
        await Driver.SwitchTo().DefaultContentAsync();
    }

    [Test]
    public async Task CanClickOnALinkAndFollowIt()
    {
        await (await Driver.FindElementAsync(By.Id("normal"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title was not 'XHTML Test Page'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    public async Task CanClickOnALinkThatOverflowsAndFollowIt()
    {
        await (await Driver.FindElementAsync(By.Id("overflowLink"))).ClickAsync();

        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title was not 'XHTML Test Page'");
    }

    [Test]
    public async Task CanClickOnAnAnchorAndNotReloadThePage()
    {
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("document.latch = true");

        await (await Driver.FindElementAsync(By.Id("anchor"))).ClickAsync();

        bool samePage = (bool)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return document.latch");

        Assert.That(samePage, Is.True, "Latch was reset");
    }

    [Test]
    public async Task CanClickOnALinkThatUpdatesAnotherFrame()
    {
        await Driver.SwitchTo().FrameAsync("source");

        await (await Driver.FindElementAsync(By.Id("otherframe"))).ClickAsync();
        await (await Driver.SwitchTo().DefaultContentAsync()).SwitchTo().FrameAsync("target");

        Assert.That(await Driver.GetPageSourceAsync(), Does.Contain("Hello WebDriver"));
    }

    [Test]
    public async Task ElementsFoundByJsCanLoadUpdatesInAnotherFrame()
    {
        await Driver.SwitchTo().FrameAsync("source");

        IWebElement toClick = (IWebElement)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return document.getElementById('otherframe');");
        await toClick.ClickAsync();
        await (await Driver.SwitchTo().DefaultContentAsync()).SwitchTo().FrameAsync("target");

        Assert.That(await Driver.GetPageSourceAsync(), Does.Contain("Hello WebDriver"));
    }

    [Test]
    public async Task JsLocatedElementsCanUpdateFramesIfFoundSomehowElse()
    {
        await Driver.SwitchTo().FrameAsync("source");

        // Prime the cache of elements
        await Driver.FindElementAsync(By.Id("otherframe"));

        // This _should_ return the same element
        IWebElement toClick = (IWebElement)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return document.getElementById('otherframe');");
        await toClick.ClickAsync();
        await (await Driver.SwitchTo().DefaultContentAsync()).SwitchTo().FrameAsync("target");

        Assert.That(await Driver.GetPageSourceAsync(), Does.Contain("Hello WebDriver"));
    }

    [Test]

    public async Task CanClickOnAnElementWithTopSetToANegativeNumber()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("styledPage.html"));
        IWebElement searchBox = await Driver.FindElementAsync(By.Name("searchBox"));
        await searchBox.SendKeysAsync("Cheese");
        await (await Driver.FindElementAsync(By.Name("btn"))).ClickAsync();

        string log = await (await Driver.FindElementAsync(By.Id("log"))).GetTextAsync();
        Assert.That(log, Is.EqualTo("click"));
    }

    [Test]
    public async Task ShouldSetRelatedTargetForMouseOver()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        await (await Driver.FindElementAsync(By.Id("movable"))).ClickAsync();

        string log = await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync();

        // Note: It is not guaranteed that the relatedTarget property of the mouseover
        // event will be the parent, when using native events. Only check that the mouse
        // has moved to this element, not that the parent element was the related target.
        if (this.IsNativeEventsEnabled)
        {
            Assert.That(log, Does.StartWith("parent matches?"));
        }
        else
        {
            Assert.That(log, Is.EqualTo("parent matches? true"));
        }
    }

    [Test]
    public async Task ShouldClickOnFirstBoundingClientRectWithNonZeroSize()
    {
        await (await Driver.FindElementAsync(By.Id("twoClientRects"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title was not 'XHTML Test Page'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldOnlyFollowHrefOnce()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClicksPage);
        int windowHandlesBefore = (await Driver.GetWindowHandlesAsync()).Count;

        await (await Driver.FindElementAsync(By.Id("new-window"))).ClickAsync();
        await WaitForAsync(async () => { return (await Driver.GetWindowHandlesAsync()).Count >= windowHandlesBefore + 1; }, "Window handles was not " + (windowHandlesBefore + 1).ToString());
        Assert.That(await Driver.GetWindowHandlesAsync(), Has.Exactly(windowHandlesBefore + 1).Items);
    }

    [Test]
    public async Task ClickingLabelShouldSetCheckbox()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        await (await Driver.FindElementAsync(By.Id("label-for-checkbox-with-label"))).ClickAsync();

        Assert.That(await (await Driver.FindElementAsync(By.Id("checkbox-with-label"))).IsSelectedAsync(), "Checkbox should be selected");
    }

    [Test]
    public async Task CanClickOnALinkWithEnclosedImage()
    {
        await (await Driver.FindElementAsync(By.Id("link-with-enclosed-image"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title was not 'XHTML Test Page'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    public async Task CanClickOnAnImageEnclosedInALink()
    {
        await (await (await Driver.FindElementAsync(By.Id("link-with-enclosed-image"))).FindElementAsync(By.TagName("img"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title was not 'XHTML Test Page'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    public async Task CanClickOnALinkThatContainsTextWrappedInASpan()
    {
        await (await Driver.FindElementAsync(By.Id("link-with-enclosed-span"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title was not 'XHTML Test Page'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://github.com/mozilla/geckodriver/issues/653")]
    public async Task CanClickOnALinkThatContainsEmbeddedBlockElements()
    {
        await (await Driver.FindElementAsync(By.Id("embeddedBlock"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title was not 'XHTML Test Page'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    public async Task CanClickOnAnElementEnclosedInALink()
    {
        await (await (await Driver.FindElementAsync(By.Id("link-with-enclosed-span"))).FindElementAsync(By.TagName("span"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title was not 'XHTML Test Page'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    public async Task ShouldBeAbleToClickOnAnElementInTheViewport()
    {
        string url = Urls.WhereIs("click_out_of_bounds.html");

        await Driver.Navigate().GoToUrlAsync(url);
        IWebElement button = await Driver.FindElementAsync(By.Id("button"));
        await button.ClickAsync();
    }

    [Test]
    public async Task ClicksASurroundingStrongTag()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("ClickTest_testClicksASurroundingStrongTag.html"));
        await (await Driver.FindElementAsync(By.TagName("a"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title was not 'XHTML Test Page'");
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://bugzilla.mozilla.org/show_bug.cgi?id=1502636")]
    public async Task CanClickAnImageMapArea()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("click_tests/google_map.html"));
        await (await Driver.FindElementAsync(By.Id("rectG"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "Target Page 1"; }, "Browser title was not 'Target Page 1'");

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("click_tests/google_map.html"));
        await (await Driver.FindElementAsync(By.Id("circleO"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "Target Page 2"; }, "Browser title was not 'Target Page 2'");

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("click_tests/google_map.html"));
        await (await Driver.FindElementAsync(By.Id("polyLE"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "Target Page 3"; }, "Browser title was not 'Target Page 3'");
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://bugzilla.mozilla.org/show_bug.cgi?id=1422272")]
    public async Task ShouldBeAbleToClickOnAnElementGreaterThanTwoViewports()
    {
        string url = Urls.WhereIs("click_too_big.html");
        await Driver.Navigate().GoToUrlAsync(url);

        IWebElement element = await Driver.FindElementAsync(By.Id("click"));

        await element.ClickAsync();

        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "clicks"; }, "Browser title was not 'clicks'");
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://bugzilla.mozilla.org/show_bug.cgi?id=1937115")]
    public async Task ShouldBeAbleToClickOnAnElementInFrameGreaterThanTwoViewports()
    {
        string url = Urls.WhereIs("click_too_big_in_frame.html");
        await Driver.Navigate().GoToUrlAsync(url);

        IWebElement frame = await Driver.FindElementAsync(By.Id("iframe1"));
        await Driver.SwitchTo().FrameAsync(frame);

        IWebElement element = await Driver.FindElementAsync(By.Id("click"));

        await element.ClickAsync();

        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "clicks"; }, "Browser title was not 'clicks'");
    }

    [Test]
    public async Task ShouldBeAbleToClickOnRightToLeftLanguageLink()
    {
        String url = Urls.WhereIs("click_rtl.html");
        await Driver.Navigate().GoToUrlAsync(url);

        IWebElement element = await Driver.FindElementAsync(By.Id("ar_link"));
        await element.ClickAsync();

        await WaitForAsync(async () => await Driver.GetTitleAsync() == "clicks", "Expected title to be 'clicks'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("clicks"));
    }

    [Test]
    public async Task ShouldBeAbleToClickOnLinkInAbsolutelyPositionedFooter()
    {
        string url = Urls.WhereIs("fixedFooterNoScroll.html");
        await Driver.Navigate().GoToUrlAsync(url);

        await (await Driver.FindElementAsync(By.Id("link"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title was not 'XHTML Test Page'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    public async Task ShouldBeAbleToClickOnLinkInAbsolutelyPositionedFooterInQuirksMode()
    {
        string url = Urls.WhereIs("fixedFooterNoScrollQuirksMode.html");
        await Driver.Navigate().GoToUrlAsync(url);

        await (await Driver.FindElementAsync(By.Id("link"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title was not 'XHTML Test Page'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    public async Task ShouldBeAbleToClickOnLinksWithNoHrefAttribute()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.LinkText("No href"));
        await element.ClickAsync();

        await WaitForAsync(async () => await Driver.GetTitleAsync() == "Changed", "Expected title to be 'Changed'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Changed"));
    }

    [Test]
    public async Task ShouldBeAbleToClickOnALinkThatWrapsToTheNextLine()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("click_tests/link_that_wraps.html"));

        await (await Driver.FindElementAsync(By.Id("link"))).ClickAsync();

        await WaitForAsync(async () => await Driver.GetTitleAsync() == "Submitted Successfully!", "Expected title to be 'Submitted Successfully!'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Submitted Successfully!"));
    }

    [Test]
    public async Task ShouldBeAbleToClickOnASpanThatWrapsToTheNextLine()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("click_tests/span_that_wraps.html"));

        await (await Driver.FindElementAsync(By.Id("span"))).ClickAsync();

        await WaitForAsync(async () => await Driver.GetTitleAsync() == "Submitted Successfully!", "Expected title to be 'Submitted Successfully!'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Submitted Successfully!"));
    }

    [Test]
    public async Task ClickingOnADisabledElementIsANoOp()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("click_tests/disabled_element.html"));

        IWebElement element = await Driver.FindElementAsync(By.Name("disabled"));
        await element.ClickAsync();
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    public async Task ShouldBeAbleToClickLinkContainingLineBreak()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await (await Driver.FindElementAsync(By.Id("multilinelink"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "We Arrive Here"; }, "Browser title was not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }
}
