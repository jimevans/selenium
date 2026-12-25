// <copyright file="FrameSwitchingTests.cs" company="Selenium Committers">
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

using System.Diagnostics;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class FrameSwitchingTests : DriverTestFixture
{
    // ----------------------------------------------------------------------------------------------
    //
    // Tests that WebDriver doesn't do anything fishy when it navigates to a page with frames.
    //
    // ----------------------------------------------------------------------------------------------

    [Test]
    public async Task ShouldAlwaysFocusOnTheTopMostFrameAfterANavigationEvent()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        IWebElement element = await Driver.FindElementAsync(By.TagName("frameset"));
        Assert.That(element, Is.Not.Null);
    }

    [Test]
    public async Task ShouldNotAutomaticallySwitchFocusToAnIFrameWhenAPageContainingThemIsLoaded()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromSeconds(1));
        IWebElement element = await Driver.FindElementAsync(By.Id("iframe_page_heading"));
        await Driver.Manage().Timeouts().SetImplicitWaitAsync(TimeSpan.FromSeconds(0));
        Assert.That(element, Is.Not.Null);
    }

    [Test]
    public async Task ShouldOpenPageWithBrokenFrameset()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("framesetPage3.html"));

        IWebElement frame1 = await Driver.FindElementAsync(By.Id("first"));
        await Driver.SwitchTo().FrameAsync(frame1);

        await Driver.SwitchTo().DefaultContentAsync();

        IWebElement frame2 = await Driver.FindElementAsync(By.Id("second"));

        try
        {
            await Driver.SwitchTo().FrameAsync(frame2);
        }
        catch (WebDriverException)
        {
            // IE9 can not switch to this broken frame - it has no window.
        }
    }

    // ----------------------------------------------------------------------------------------------
    //
    // Tests that WebDriver can switch to frames as expected.
    //
    // ----------------------------------------------------------------------------------------------

    [Test]
    public async Task ShouldBeAbleToSwitchToAFrameByItsIndex()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await Driver.SwitchTo().FrameAsync(1);

        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("2"));
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToAnIframeByItsIndex()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync(0);

        Assert.That(await (await Driver.FindElementAsync(By.Name("id-name1"))).GetAttributeAsync("value"), Is.EqualTo("name"));
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToAFrameByItsName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await Driver.SwitchTo().FrameAsync("fourth");
        Assert.That(await (await Driver.FindElementAsync(By.TagName("frame"))).GetAttributeAsync("name"), Is.EqualTo("child1"));

    }

    [Test]
    public async Task ShouldBeAbleToSwitchToAnIframeByItsName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync("iframe1-name");
        Assert.That(await (await Driver.FindElementAsync(By.Name("id-name1"))).GetAttributeAsync("value"), Is.EqualTo("name"));

    }

    [Test]
    public async Task ShouldBeAbleToSwitchToAFrameByItsID()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await Driver.SwitchTo().FrameAsync("fifth");
        Assert.That(await (await Driver.FindElementAsync(By.Name("windowOne"))).GetTextAsync(), Is.EqualTo("Open new window"));

    }

    [Test]
    public async Task ShouldBeAbleToSwitchToAnIframeByItsID()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync("iframe1");
        Assert.That(await (await Driver.FindElementAsync(By.Name("id-name1"))).GetAttributeAsync("value"), Is.EqualTo("name"));
    }

    [TestCase("id", "1")]
    [TestCase("id", "frame 1")]
    [TestCase("id", "-1")]
    [TestCase("name", "O'Brien")]
    [TestCase("id", "O'Brien")]
    [TestCase("name", "a\nb")]
    [TestCase("id", "a\nb")]
    public async Task ShouldBeAbleToSwitchToAnInlineFrameByNameOrId(string attribute, string frameName)
    {
        string inner = Urls.CreateInlinePage(new InlinePage()
            .WithBody("<p id='inside'>inside</p>"));
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithBody(string.Format("<iframe {0}=\"{1}\" src='{2}'></iframe>", attribute, frameName, inner))));

        await Driver.SwitchTo().FrameAsync(frameName);

        Assert.That(await (await Driver.FindElementAsync(By.Id("inside"))).GetTextAsync(), Is.EqualTo("inside"));
    }

    [Test]
    public async Task ShouldMatchAFrameIdIgnoringCaseInAQuirksModePage()
    {
        string inner = Urls.CreateInlinePage(new InlinePage()
            .WithBody("<p id='inside'>inside</p>"));
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithBody(string.Format("<iframe id='quirky' src='{0}'></iframe>", inner))));

        await Driver.SwitchTo().FrameAsync("QUIRKY");

        Assert.That(await (await Driver.FindElementAsync(By.Id("inside"))).GetTextAsync(), Is.EqualTo("inside"));
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToFrameWithNameContainingDot()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await Driver.SwitchTo().FrameAsync("sixth.iframe1");
        Assert.That(await (await Driver.FindElementAsync(By.TagName("body"))).GetTextAsync(), Does.Contain("Page number 3"));
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToAFrameUsingAPreviouslyLocatedWebElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        IWebElement frame = await Driver.FindElementAsync(By.TagName("frame"));
        await Driver.SwitchTo().FrameAsync(frame);
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("1"));
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToAnIFrameUsingAPreviouslyLocatedWebElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        IWebElement frame = await Driver.FindElementAsync(By.TagName("iframe"));
        await Driver.SwitchTo().FrameAsync(frame);
        Assert.That(await (await Driver.FindElementAsync(By.Name("id-name1"))).GetAttributeAsync("value"), Is.EqualTo("name"));

    }

    [Test]
    public async Task ShouldEnsureElementIsAFrameBeforeSwitching()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        IWebElement frame = await Driver.FindElementAsync(By.TagName("frameset"));
        Assert.That(async () => await Driver.SwitchTo().FrameAsync(frame), Throws.InstanceOf<NoSuchFrameException>());
    }

    [Test]
    public async Task FrameSearchesShouldBeRelativeToTheCurrentlySelectedFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);

        IWebElement frameElement = await WaitForAsync(async () => await Driver.FindElementAsync(By.Name("second")), "did not find frame");
        await Driver.SwitchTo().FrameAsync(frameElement);
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("2"));

        Assert.That(
            async () => await Driver.SwitchTo().FrameAsync("third"),
            Throws.TypeOf<NoSuchFrameException>());

        await Driver.SwitchTo().DefaultContentAsync();
        await Driver.SwitchTo().FrameAsync("third");

        Assert.That(
            async () => await Driver.SwitchTo().FrameAsync("second"),
            Throws.TypeOf<NoSuchFrameException>());

        await Driver.SwitchTo().DefaultContentAsync();
        await Driver.SwitchTo().FrameAsync("second");
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("2"));
    }

    [Test]
    public async Task ShouldSelectChildFramesByChainedCalls()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await (await Driver.SwitchTo().FrameAsync("fourth")).SwitchTo().FrameAsync("child2");
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("11"));
    }

    [Test]
    public async Task ShouldThrowFrameNotFoundExceptionLookingUpSubFramesWithSuperFrameNames()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await Driver.SwitchTo().FrameAsync("fourth");
        Assert.That(
            async () => await Driver.SwitchTo().FrameAsync("second"),
            Throws.TypeOf<NoSuchFrameException>());

    }

    [Test]
    public async Task ShouldThrowAnExceptionWhenAFrameCannotBeFound()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        Assert.That(
            async () => await Driver.SwitchTo().FrameAsync("Nothing here"),
            Throws.TypeOf<NoSuchFrameException>());
    }

    [Test]
    public async Task ShouldThrowAnExceptionWhenAFrameCannotBeFoundByIndex()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        Assert.That(
            async () => await Driver.SwitchTo().FrameAsync(27),
            Throws.TypeOf<NoSuchFrameException>());
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToParentFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await (await (await Driver.SwitchTo().FrameAsync("fourth")).SwitchTo().ParentFrameAsync()).SwitchTo().FrameAsync("first");
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("1"));
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToParentFrameFromASecondLevelFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);

        await (await (await (await Driver.SwitchTo().FrameAsync("fourth")).SwitchTo().FrameAsync("child1")).SwitchTo().ParentFrameAsync()).SwitchTo().FrameAsync("child2");
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("11"));
    }

    [Test]
    public async Task SwitchingToParentFrameFromDefaultContextIsNoOp()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await Driver.SwitchTo().ParentFrameAsync();
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToParentFromAnIframe()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync(0);

        await Driver.SwitchTo().ParentFrameAsync();
        await Driver.FindElementAsync(By.Id("iframe_page_heading"));
    }

    // ----------------------------------------------------------------------------------------------
    //
    // General frame handling behavior tests
    //
    // ----------------------------------------------------------------------------------------------
    [Test]
    public async Task ShouldContinueToReferToTheSameFrameOnceItHasBeenSelected()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);

        await Driver.SwitchTo().FrameAsync(2);
        IWebElement checkbox = await Driver.FindElementAsync(By.XPath("//input[@name='checky']"));
        await checkbox.ClickAsync();
        await checkbox.SubmitAsync();
        await WaitForAsync(async () => await (await Driver.FindElementAsync(By.XPath("//p"))).GetTextAsync() == "Success!", "result element not found");
    }

    [Test]
    public async Task ShouldFocusOnTheReplacementWhenAFrameFollowsALinkToA_TopTargettedPage()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);

        await Driver.SwitchTo().FrameAsync(0);
        await (await Driver.FindElementAsync(By.LinkText("top"))).ClickAsync();

        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title was not 'XHTML Test Page'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    public async Task ShouldAllowAUserToSwitchFromAnIframeBackToTheMainContentOfThePage()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync(0);

        await Driver.SwitchTo().DefaultContentAsync();
        await Driver.FindElementAsync(By.Id("iframe_page_heading"));
    }

    [Test]
    public async Task ShouldAllowTheUserToSwitchToAnIFrameAndRemainFocusedOnIt()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync(0);

        await (await Driver.FindElementAsync(By.Id("submitButton"))).ClickAsync();

        string hello = await GetTextOfGreetingElement();
        Assert.That(hello, Is.EqualTo("Success!"));
    }

    [Test]
    public async Task ShouldBeAbleToClickInAFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await Driver.SwitchTo().FrameAsync("third");

        // This should replace frame "third" ...
        await (await Driver.FindElementAsync(By.Id("submitButton"))).ClickAsync();

        // driver should still be focused on frame "third" ...
        Assert.That(await GetTextOfGreetingElement(), Is.EqualTo("Success!"));

        // Make sure it was really frame "third" which was replaced ...
        await (await Driver.SwitchTo().DefaultContentAsync()).SwitchTo().FrameAsync("third");
        Assert.That(await GetTextOfGreetingElement(), Is.EqualTo("Success!"));
    }

    [Test]
    public async Task ShouldBeAbleToClickInAFrameThatRewritesTopWindowLocation()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("click_tests/issue5237.html"));
        await Driver.SwitchTo().FrameAsync("search");
        await (await Driver.FindElementAsync(By.Id("submit"))).ClickAsync();
        await Driver.SwitchTo().DefaultContentAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "Target page for issue 5237"; }, "Browser title was not 'Target page for issue 5237'");
    }

    [Test]
    public async Task ShouldBeAbleToClickInASubFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await (await Driver.SwitchTo().FrameAsync("sixth")).SwitchTo().FrameAsync("iframe1");

        // This should replaxe frame "iframe1" inside frame "sixth" ...
        await (await Driver.FindElementAsync(By.Id("submitButton"))).ClickAsync();

        // driver should still be focused on frame "iframe1" inside frame "sixth" ...
        Assert.That(await GetTextOfGreetingElement(), Is.EqualTo("Success!"));

        // Make sure it was really frame "iframe1" inside frame "sixth" which was replaced ...
        await (await (await Driver.SwitchTo().DefaultContentAsync()).SwitchTo().FrameAsync("sixth")).SwitchTo().FrameAsync("iframe1");
        Assert.That(await (await Driver.FindElementAsync(By.Id("greeting"))).GetTextAsync(), Is.EqualTo("Success!"));
    }

    [Test]
    public async Task ShouldBeAbleToFindElementsInIframesByXPath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);

        await Driver.SwitchTo().FrameAsync("iframe1");

        IWebElement element = await Driver.FindElementAsync(By.XPath("//*[@id = 'changeme']"));

        Assert.That(element, Is.Not.Null);
    }

    [Test]
    public async Task GetCurrentUrlShouldReturnTopLevelBrowsingContextUrl()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        Assert.That(await Driver.GetUrlAsync(), Is.EqualTo(Urls.FramesetPage));

        await Driver.SwitchTo().FrameAsync("second");
        Assert.That(await Driver.GetUrlAsync(), Is.EqualTo(Urls.FramesetPage));
    }

    [Test]
    public async Task GetCurrentUrlShouldReturnTopLevelBrowsingContextUrlForIframes()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        Assert.That(await Driver.GetUrlAsync(), Is.EqualTo(Urls.IframesPage));

        await Driver.SwitchTo().FrameAsync("iframe1");
        Assert.That(await Driver.GetUrlAsync(), Is.EqualTo(Urls.IframesPage));
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToTheTopIfTheFrameIsDeletedFromUnderUs()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DeletingFrame);
        await Driver.SwitchTo().FrameAsync("iframe1");

        IWebElement killIframe = await Driver.FindElementAsync(By.Id("killIframe"));
        await killIframe.ClickAsync();
        await Driver.SwitchTo().DefaultContentAsync();

        await AssertFrameNotPresent("iframe1");

        IWebElement addIFrame = await Driver.FindElementAsync(By.Id("addBackFrame"));
        await addIFrame.ClickAsync();

        await WaitForAsync(async () => await Driver.FindElementAsync(By.Id("iframe1")), "Did not find frame element");

        await Driver.SwitchTo().FrameAsync("iframe1");
        await WaitForAsync(async () => await Driver.FindElementAsync(By.Id("success")), "Did not find element in frame");
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Ignored for Safari in the Java tests")]
    public async Task ShouldBeAbleToSwitchToFrameBySelector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DeletingFrame);
        await SwitchToFrameWhenAvailableAsync(By.Id("iframe1"));

        IWebElement killIframe = await Driver.FindElementAsync(By.Id("killIframe"));
        await killIframe.ClickAsync();
        await Driver.SwitchTo().DefaultContentAsync();

        IWebElement addIFrame = await Driver.FindElementAsync(By.Id("addBackFrame"));
        await addIFrame.ClickAsync();

        await SwitchToFrameWhenAvailableAsync(By.Id("iframe1"));
        await WaitForAsync(async () => await Driver.FindElementAsync(By.Id("success")), "Did not find element in frame");
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToAnIframeWhoseIdStartsWithADigit()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithBody("<iframe id='1' srcdoc='<p id=\"inside\">inside</p>'></iframe>")));
        await Driver.SwitchTo().FrameAsync("1");

        IWebElement inside = await WaitForAsync(async () => await Driver.FindElementAsync(By.Id("inside")), "Did not find element in frame");
        Assert.That(await inside.GetTextAsync(), Is.EqualTo("inside"));
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToTheTopIfTheFrameIsDeletedFromUnderUsWithFrameIndex()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DeletingFrame);
        int iframe = 0;
        await WaitForAsync(async () => await FrameExistsAndSwitchedTo(iframe), "Did not switch to frame");

        // we should be in the frame now
        IWebElement killIframe = await Driver.FindElementAsync(By.Id("killIframe"));
        await killIframe.ClickAsync();
        await Driver.SwitchTo().DefaultContentAsync();

        IWebElement addIFrame = await Driver.FindElementAsync(By.Id("addBackFrame"));
        await addIFrame.ClickAsync();
        await WaitForAsync(async () => await FrameExistsAndSwitchedTo(iframe), "Did not switch to frame");

        await WaitForAsync(async () => await Driver.FindElementAsync(By.Id("success")), "Did not find element in frame");
    }

    [Test]
    public async Task ShouldBeAbleToSwitchToTheTopIfTheFrameIsDeletedFromUnderUsWithWebelement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DeletingFrame);
        IWebElement iframe = await Driver.FindElementAsync(By.Id("iframe1"));
        await WaitForAsync(async () => await FrameExistsAndSwitchedTo(iframe), "Did not switch to frame");

        // we should be in the frame now
        IWebElement killIframe = await Driver.FindElementAsync(By.Id("killIframe"));
        await killIframe.ClickAsync();
        await Driver.SwitchTo().DefaultContentAsync();

        IWebElement addIFrame = await Driver.FindElementAsync(By.Id("addBackFrame"));
        await addIFrame.ClickAsync();

        iframe = await Driver.FindElementAsync(By.Id("iframe1"));
        await WaitForAsync(async () => await FrameExistsAndSwitchedTo(iframe), "Did not switch to frame");
        await WaitForAsync(async () => await Driver.FindElementAsync(By.Id("success")), "Did not find element in frame");
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Chrome driver throws NoSuchElementException", OnlyOverClassicHttp = true)]
    [IgnoreBrowser(Browser.Edge, "Edge driver throws NoSuchElementException", OnlyOverClassicHttp = true)]
    [IgnoreBrowser(Browser.IE, "IE driver throws NoSuchElementException")]
    public async Task ShouldNotBeAbleToDoAnythingTheFrameIsDeletedFromUnderUs()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DeletingFrame);
        await Driver.SwitchTo().FrameAsync("iframe1");

        IWebElement killIframe = await Driver.FindElementAsync(By.Id("killIframe"));
        await killIframe.ClickAsync();

        Assert.That(
            async () => await Driver.FindElementAsync(By.Id("killIframe")),
            Throws.TypeOf<NoSuchWindowException>());
    }

    [Test]
    public async Task ShouldReturnWindowTitleInAFrameset()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await Driver.SwitchTo().FrameAsync("third");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Unique title"));
    }

    [Test]
    public async Task JavaScriptShouldExecuteInTheContextOfTheCurrentFrame()
    {
        IJavaScriptExecutor executor = Driver as IJavaScriptExecutor;

        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        Assert.That((bool)await executor.ExecuteScriptAsync("return window == window.top"), Is.True);

        await Driver.SwitchTo().FrameAsync("third");
        Assert.That((bool)await executor.ExecuteScriptAsync("return window != window.top"), Is.True);
    }

    [Test]
    public async Task ShouldNotSwitchMagicallyToTheTopWindow()
    {
        string baseUrl = Urls.WhereIs("frame_switching_tests/");
        await Driver.Navigate().GoToUrlAsync(baseUrl + "bug4876.html");
        await Driver.SwitchTo().FrameAsync(0);
        await WaitForAsync(async () => await Driver.FindElementAsync(By.Id("inputText")), "Could not find element");

        for (int i = 0; i < 20; i++)
        {
            try
            {
                IWebElement input = await WaitForAsync(async () => await Driver.FindElementAsync(By.Id("inputText")), "Did not find element");
                IWebElement submit = await WaitForAsync(async () => await Driver.FindElementAsync(By.Id("submitButton")), "Did not find input element");
                await input.ClearAsync();
                await input.SendKeysAsync("rand" + new Random().Next());
                await submit.ClickAsync();
            }
            finally
            {
                Thread.Sleep(100);
                string url = (string)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return window.location.href");
                // IE6 and Chrome add "?"-symbol to the end of the URL
                if (url.EndsWith("?"))
                {
                    url = url.Substring(0, url.Length - 1);
                }
                Assert.That(url, Is.EqualTo(baseUrl + "bug4876_iframe.html"));
            }
        }
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task GetShouldSwitchToDefaultContext()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync(await Driver.FindElementAsync(By.Id("iframe1")));
        await Driver.FindElementAsync(By.Id("cheese")); // Found on formPage.html but not on iframes.html.

        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage); // This must effectively switchTo().defaultContent(), too.
        await Driver.FindElementAsync(By.Id("iframe1"));
    }

    // ----------------------------------------------------------------------------------------------
    //
    // Frame handling behavior tests not included in Java tests
    //
    // ----------------------------------------------------------------------------------------------

    [Test]
    public async Task ShouldBeAbleToFlipToAFrameIdentifiedByItsId()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);

        await Driver.SwitchTo().FrameAsync("fifth");
        await Driver.FindElementAsync(By.Id("username"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Over classic HTTP, geckodriver scrolls the option to the bottom of the narrow frame, where its horizontal scroll bar intercepts the click (https://github.com/mozilla/geckodriver/issues/2013)", OnlyOverClassicHttp = true)]
    public async Task ShouldBeAbleToSelectAFrameByName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);

        await Driver.SwitchTo().FrameAsync("second");
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("2"));

        await (await Driver.SwitchTo().DefaultContentAsync()).SwitchTo().FrameAsync("third");
        await (await Driver.FindElementAsync(By.Id("changeme"))).ClickAsync();

        await (await Driver.SwitchTo().DefaultContentAsync()).SwitchTo().FrameAsync("second");
        Assert.That(await (await Driver.FindElementAsync(By.Id("pageNumber"))).GetTextAsync(), Is.EqualTo("2"));
    }

    [Test]
    public async Task ShouldBeAbleToFindElementsInIframesByName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);

        await Driver.SwitchTo().FrameAsync("iframe1");
        IWebElement element = await Driver.FindElementAsync(By.Name("id-name1"));

        Assert.That(element, Is.Not.Null);
    }

    private async Task<string> GetTextOfGreetingElement()
    {
        string text = string.Empty;
        Stopwatch timer = Stopwatch.StartNew();
        while (timer.Elapsed < TimeSpan.FromMilliseconds(3000))
        {
            try
            {
                IWebElement element = await Driver.FindElementAsync(By.Id("greeting"));
                text = await element.GetTextAsync();
                break;
            }
            catch (NoSuchElementException)
            {
            }
        }

        return text;
    }

    private async Task SwitchToFrameWhenAvailableAsync(By frameLocator)
    {
        await WaitForAsync(async () =>
        {
            IWebElement frame = await Driver.FindElementAsync(frameLocator);
            await Driver.SwitchTo().FrameAsync(frame);
            return true;
        }, $"Could not switch to the frame found {frameLocator}");
    }

    private async Task AssertFrameNotPresent(string locator)
    {
        await Driver.SwitchTo().DefaultContentAsync();
        await WaitForAsync(async () => !await FrameExistsAndSwitchedTo(locator), "Frame still present after timeout");
        await Driver.SwitchTo().DefaultContentAsync();
    }

    private async Task<bool> FrameExistsAndSwitchedTo(string locator)
    {
        try
        {
            await Driver.SwitchTo().FrameAsync(locator);
            return true;
        }
        catch (NoSuchFrameException)
        {
            return false;
        }
    }

    private async Task<bool> FrameExistsAndSwitchedTo(int index)
    {
        try
        {
            await Driver.SwitchTo().FrameAsync(index);
            return true;
        }
        catch (NoSuchFrameException)
        {
            return false;
        }
    }

    private async Task<bool> FrameExistsAndSwitchedTo(IWebElement frameElement)
    {
        try
        {
            await Driver.SwitchTo().FrameAsync(frameElement);
            return true;
        }
        catch (NoSuchFrameException)
        {
            return false;
        }
    }
}
