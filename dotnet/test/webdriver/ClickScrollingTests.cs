// <copyright file="ClickScrollingTests.cs" company="Selenium Committers">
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

using System.Drawing;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class ClickScrollingTests : DriverTestFixture
{
    [Test]
    public async Task ClickingOnAnchorScrollsPage()
    {
        string scrollScript = "var pageY;";
        scrollScript += "if (typeof(window.pageYOffset) == 'number') {";
        scrollScript += "pageY = window.pageYOffset;";
        scrollScript += "} else {";
        scrollScript += "pageY = document.documentElement.scrollTop;";
        scrollScript += "}";
        scrollScript += "return pageY;";

        await Driver.Navigate().GoToUrlAsync(Urls.MacbethPage);

        await (await Driver.FindElementAsync(By.PartialLinkText("last speech"))).ClickAsync();

        // Sometimes JS is returning a double
        object result = await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(scrollScript);
        var yOffset = Convert.ToInt64(result);

        //Focusing on to click, but not actually following,
        //the link will scroll it in to view, which is a few pixels further than 0
        Assert.That(yOffset, Is.GreaterThan(300), "Did not scroll");
    }

    [Test]
    public async Task ShouldScrollToClickOnAnElementHiddenByOverflow()
    {
        string url = Urls.WhereIs("click_out_of_bounds_overflow.html");
        await Driver.Navigate().GoToUrlAsync(url);

        IWebElement link = await Driver.FindElementAsync(By.Id("link"));
        await link.ClickAsync();
    }

    [Test]
    public async Task ShouldBeAbleToClickOnAnElementHiddenByOverflow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scroll.html"));

        IWebElement link = await Driver.FindElementAsync(By.Id("line8"));
        // This used to throw a MoveTargetOutOfBoundsException - we don't expect it to
        await link.ClickAsync();

        Assert.That(await (await Driver.FindElementAsync(By.Id("clicked"))).GetTextAsync(), Is.EqualTo("line8"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://github.com/mozilla/geckodriver/issues/2013", OnlyOverClassicHttp = true)]
    public async Task ShouldBeAbleToClickOnAnElementHiddenByDoubleOverflow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scrolling_tests/page_with_double_overflow_auto.html"));

        await (await Driver.FindElementAsync(By.Id("link"))).ClickAsync();
        await WaitForAsync(TitleToBe("Clicked Successfully!"), "Browser title was not 'Clicked Successfully'");
    }

    [Test]
    public async Task ShouldBeAbleToClickOnAnElementHiddenByYOverflow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scrolling_tests/page_with_y_overflow_auto.html"));

        await (await Driver.FindElementAsync(By.Id("link"))).ClickAsync();
        await WaitForAsync(TitleToBe("Clicked Successfully!"), "Browser title was not 'Clicked Successfully'");
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Scroll bar gets in they way of clicking center element")]
    [IgnoreBrowser(Browser.Firefox, "https://github.com/mozilla/geckodriver/issues/2013", OnlyOverClassicHttp = true)]
    public async Task ShouldBeAbleToClickOnAnElementPartiallyHiddenByOverflow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scrolling_tests/page_with_partially_hidden_element.html"));
        await (await Driver.FindElementAsync(By.Id("btn"))).ClickAsync();
        await WaitForAsync(TitleToBe("Clicked Successfully!"), "Browser title was not 'Clicked Successfully'");
    }

    [Test]
    public async Task ShouldNotScrollOverflowElementsWhichAreVisible()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scroll2.html"));
        IWebElement list = await Driver.FindElementAsync(By.TagName("ul"));
        IWebElement item = await list.FindElementAsync(By.Id("desired"));
        await item.ClickAsync();
        long yOffset = (long)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return arguments[0].scrollTop;", list);
        Assert.That(yOffset, Is.Zero, "Should not have scrolled");
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE is scrolling Button2 to top of screen instead of bottom of screen as per spec")]
    [IgnoreBrowser(Browser.Firefox, "https://github.com/mozilla/geckodriver/issues/2013", OnlyOverClassicHttp = true)]
    public async Task ShouldNotScrollIfAlreadyScrolledAndElementIsInView()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scroll3.html"));
        await (await Driver.FindElementAsync(By.Id("button2"))).ClickAsync();
        double scrollTop = await GetScrollTop();
        await (await Driver.FindElementAsync(By.Id("button1"))).ClickAsync();
        Assert.That(await GetScrollTop(), Is.EqualTo(scrollTop));
    }

    [Test]
    public async Task ShouldBeAbleToClickRadioButtonScrolledIntoView()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scroll4.html"));
        await (await Driver.FindElementAsync(By.Id("radio"))).ClickAsync();
        // If we don't throw, we're good
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE has special overflow handling")]
    public async Task ShouldScrollOverflowElementsIfClickPointIsOutOfViewButElementIsInView()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scroll5.html"));
        await (await Driver.FindElementAsync(By.Id("inner"))).ClickAsync();
        Assert.That(await (await Driver.FindElementAsync(By.Id("clicked"))).GetTextAsync(), Is.EqualTo("clicked"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://bugzilla.mozilla.org/show_bug.cgi?id=1314462", OnlyOverClassicHttp = true)]
    public async Task ShouldBeAbleToClickElementInAFrameThatIsOutOfView()
    {
        try
        {
            await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scrolling_tests/page_with_frame_out_of_view.html"));
            await Driver.SwitchTo().FrameAsync("frame");
            IWebElement element = await Driver.FindElementAsync(By.Name("checkbox"));
            await element.ClickAsync();
            Assert.That(await element.IsSelectedAsync(), "Element is not selected");
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    public async Task ShouldBeAbleToClickElementThatIsOutOfViewInAFrame()
    {
        try
        {
            await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scrolling_tests/page_with_scrolling_frame.html"));
            await Driver.SwitchTo().FrameAsync("scrolling_frame");
            IWebElement element = await Driver.FindElementAsync(By.Name("scroll_checkbox"));
            await element.ClickAsync();
            Assert.That(await element.IsSelectedAsync(), "Element is not selected");
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    public async Task ShouldBeAbleToClickElementThatIsOutOfViewInAFrameThatIsOutOfView()
    {
        try
        {
            await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scrolling_tests/page_with_scrolling_frame_out_of_view.html"));
            await Driver.SwitchTo().FrameAsync("scrolling_frame");
            IWebElement element = await Driver.FindElementAsync(By.Name("scroll_checkbox"));
            await element.ClickAsync();
            Assert.That(await element.IsSelectedAsync(), "Element is not selected");
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://github.com/mozilla/geckodriver/issues/2013", OnlyOverClassicHttp = true)]
    public async Task ShouldBeAbleToClickElementThatIsOutOfViewInANestedFrame()
    {
        try
        {
            await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scrolling_tests/page_with_nested_scrolling_frames.html"));
            await Driver.SwitchTo().FrameAsync("scrolling_frame");
            await Driver.SwitchTo().FrameAsync("nested_scrolling_frame");
            IWebElement element = await Driver.FindElementAsync(By.Name("scroll_checkbox"));
            await element.ClickAsync();
            Assert.That(await element.IsSelectedAsync(), "Element is not selected");
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://github.com/mozilla/geckodriver/issues/2013", OnlyOverClassicHttp = true)]
    public async Task ShouldBeAbleToClickElementThatIsOutOfViewInANestedFrameThatIsOutOfView()
    {
        try
        {
            await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scrolling_tests/page_with_nested_scrolling_frames_out_of_view.html"));
            await Driver.SwitchTo().FrameAsync("scrolling_frame");
            await Driver.SwitchTo().FrameAsync("nested_scrolling_frame");
            IWebElement element = await Driver.FindElementAsync(By.Name("scroll_checkbox"));
            await element.ClickAsync();
            Assert.That(await element.IsSelectedAsync(), "Element is not selected");
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    public async Task ShouldNotScrollWhenGettingElementSize()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scroll3.html"));
        double scrollTop = await GetScrollTop();
        Size ignoredSize = await (await Driver.FindElementAsync(By.Id("button1"))).GetSizeAsync();
        Assert.That(await GetScrollTop(), Is.EqualTo(scrollTop));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "https://bugzilla.mozilla.org/show_bug.cgi?id=1314462", OnlyOverClassicHttp = true)]
    public async Task ShouldBeAbleToClickElementInATallFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("scrolling_tests/page_with_tall_frame.html"));
        await Driver.SwitchTo().FrameAsync("tall_frame");
        IWebElement element = await Driver.FindElementAsync(By.Name("checkbox"));
        await element.ClickAsync();
        Assert.That(await element.IsSelectedAsync(), "Element is not selected");
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    [IgnoreBrowser(Browser.IE, "Clicking label is not changing checkbox")]
    [IgnoreTarget("net48", "Cannot create inline page with UrlBuilder")]
    public async Task ShouldBeAbleToClickInlineTextElementWithChildElementAfterScrolling()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithBody(
                "<div style='height: 2000px;'>Force scroll needed</div><label id='wrapper'>wraps a checkbox <input id='check' type='checkbox' checked='checked'/></label>")));
        IWebElement label = await Driver.FindElementAsync(By.Id("wrapper"));
        await label.ClickAsync();
        IWebElement checkbox = await Driver.FindElementAsync(By.Id("check"));
        Assert.That(await checkbox.IsSelectedAsync(), Is.False, "Checkbox should not be selected after click");
    }

    private async Task<double> GetScrollTop()
    {
        return double.Parse((await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return document.body.scrollTop;")).ToString());
    }

    private Func<Task<bool>> TitleToBe(string desiredTitle)
    {
        return async () =>
        {
            return await Driver.GetTitleAsync() == desiredTitle;
        };
    }
}
