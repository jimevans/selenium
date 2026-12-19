// <copyright file="VisibilityTests.cs" company="Selenium Committers">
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
using System.Drawing;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class VisibilityTests : DriverTestFixture
{
    [Test]
    public async Task ShouldAllowTheUserToTellIfAnElementIsDisplayedOrNot()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        Assert.That(await (await Driver.FindElementAsync(By.Id("displayed"))).IsDisplayedAsync(), Is.True, "Element with ID 'displayed' should be displayed");
        Assert.That(await (await Driver.FindElementAsync(By.Id("none"))).IsDisplayedAsync(), Is.False, "Element with ID 'none' should not be displayed");
        Assert.That(await (await Driver.FindElementAsync(By.Id("suppressedParagraph"))).IsDisplayedAsync(), Is.False, "Element with ID 'suppressedParagraph' should not be displayed");
        Assert.That(await (await Driver.FindElementAsync(By.Id("hidden"))).IsDisplayedAsync(), Is.False, "Element with ID 'hidden' should not be displayed");
    }

    [Test]
    public async Task VisibilityShouldTakeIntoAccountParentVisibility()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement childDiv = await Driver.FindElementAsync(By.Id("hiddenchild"));
        IWebElement hiddenLink = await Driver.FindElementAsync(By.Id("hiddenlink"));

        Assert.That(await childDiv.IsDisplayedAsync(), Is.False, "Child div should not be displayed");
        Assert.That(await hiddenLink.IsDisplayedAsync(), Is.False, "Hidden link should not be displayed");
    }

    [Test]
    public async Task ShouldCountElementsAsVisibleIfStylePropertyHasBeenSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement shown = await Driver.FindElementAsync(By.Id("visibleSubElement"));

        Assert.That(await shown.IsDisplayedAsync(), Is.True);
    }

    [Test]
    public async Task ShouldModifyTheVisibilityOfAnElementDynamically()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("hideMe"));

        Assert.That(await element.IsDisplayedAsync(), Is.True);

        await element.ClickAsync();

        Assert.That(await element.IsDisplayedAsync(), Is.False);
    }

    [Test]
    public async Task HiddenInputElementsAreNeverVisible()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement shown = await Driver.FindElementAsync(By.Name("hidden"));

        Assert.That(await shown.IsDisplayedAsync(), Is.False);
    }

    [Test]
    public async Task ShouldNotBeAbleToClickOnAnElementThatIsNotDisplayed()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("unclickable"));
        Assert.That(async () => await element.ClickAsync(), Throws.InstanceOf<ElementNotInteractableException>());
    }

    [Test]
    public async Task ShouldNotBeAbleToTypeAnElementThatIsNotDisplayed()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("unclickable"));
        Assert.That(async () => await element.SendKeysAsync("You don't see me"), Throws.InstanceOf<ElementNotInteractableException>());

        Assert.That(await element.GetAttributeAsync("value"), Is.Not.EqualTo("You don't see me"));
    }

    [Test]
    public async Task ZeroSizedDivIsShownIfDescendantHasSize()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("zero"));
        Size size = await element.GetSizeAsync();

        Assert.That(size.Width, Is.Zero, "Should have 0 width");
        Assert.That(size.Height, Is.Zero, "Should have 0 height");
        Assert.That(await element.IsDisplayedAsync(), Is.True);
    }

    [Test]
    public async Task ParentNodeVisibleWhenAllChildrenAreAbsolutelyPositionedAndOverflowIsHidden()
    {
        String url = Urls.WhereIs("visibility-css.html");
        await Driver.Navigate().GoToUrlAsync(url);

        IWebElement element = await Driver.FindElementAsync(By.Id("suggest"));
        Assert.That(await element.IsDisplayedAsync(), Is.True);
    }

    [Test]
    public async Task ElementHiddenByOverflowXIsNotVisible()
    {
        string[] pages = new string[]{
            "overflow/x_hidden_y_hidden.html",
            "overflow/x_hidden_y_scroll.html",
            "overflow/x_hidden_y_auto.html",
        };
        foreach (string page in pages)
        {
            await Driver.Navigate().GoToUrlAsync(Urls.WhereIs(page));
            IWebElement right = await Driver.FindElementAsync(By.Id("right"));
            Assert.That(await right.IsDisplayedAsync(), Is.False, "Failed for " + page);
            IWebElement bottomRight = await Driver.FindElementAsync(By.Id("bottom-right"));
            Assert.That(await bottomRight.IsDisplayedAsync(), Is.False, "Failed for " + page);
        }
    }

    [Test]
    public async Task ElementHiddenByOverflowYIsNotVisible()
    {
        string[] pages = new string[]{
            "overflow/x_hidden_y_hidden.html",
            "overflow/x_scroll_y_hidden.html",
            "overflow/x_auto_y_hidden.html",
        };
        foreach (string page in pages)
        {
            await Driver.Navigate().GoToUrlAsync(Urls.WhereIs(page));
            IWebElement bottom = await Driver.FindElementAsync(By.Id("bottom"));
            Assert.That(await bottom.IsDisplayedAsync(), Is.False, "Failed for " + page);
            IWebElement bottomRight = await Driver.FindElementAsync(By.Id("bottom-right"));
            Assert.That(await bottomRight.IsDisplayedAsync(), Is.False, "Failed for " + page);
        }
    }

    [Test]
    public async Task ElementScrollableByOverflowXIsVisible()
    {
        string[] pages = new string[]{
            "overflow/x_scroll_y_hidden.html",
            "overflow/x_scroll_y_scroll.html",
            "overflow/x_scroll_y_auto.html",
            "overflow/x_auto_y_hidden.html",
            "overflow/x_auto_y_scroll.html",
            "overflow/x_auto_y_auto.html",
        };
        foreach (string page in pages)
        {
            await Driver.Navigate().GoToUrlAsync(Urls.WhereIs(page));
            IWebElement right = await Driver.FindElementAsync(By.Id("right"));
            Assert.That(await right.IsDisplayedAsync(), Is.True, "Failed for " + page);
        }
    }

    [Test]
    public async Task ElementScrollableByOverflowYIsVisible()
    {
        string[] pages = new string[]{
            "overflow/x_hidden_y_scroll.html",
            "overflow/x_scroll_y_scroll.html",
            "overflow/x_auto_y_scroll.html",
            "overflow/x_hidden_y_auto.html",
            "overflow/x_scroll_y_auto.html",
            "overflow/x_auto_y_auto.html",
        };
        foreach (string page in pages)
        {
            await Driver.Navigate().GoToUrlAsync(Urls.WhereIs(page));
            IWebElement bottom = await Driver.FindElementAsync(By.Id("bottom"));
            Assert.That(await bottom.IsDisplayedAsync(), Is.True, "Failed for " + page);
        }
    }

    [Test]
    public async Task ElementScrollableByOverflowXAndYIsVisible()
    {
        string[] pages = new string[]{
            "overflow/x_scroll_y_scroll.html",
            "overflow/x_scroll_y_auto.html",
            "overflow/x_auto_y_scroll.html",
            "overflow/x_auto_y_auto.html",
        };
        foreach (string page in pages)
        {
            await Driver.Navigate().GoToUrlAsync(Urls.WhereIs(page));
            IWebElement bottomRight = await Driver.FindElementAsync(By.Id("bottom-right"));
            Assert.That(await bottomRight.IsDisplayedAsync(), Is.True, "Failed for " + page);
        }
    }

    [Test]
    public async Task TooSmallAWindowWithOverflowHiddenIsNotAProblem()
    {
        IWindow window = Driver.Manage().Window;
        Size originalSize = await window.GetSizeAsync();

        try
        {
            // Short in the Y dimension
            await window.SetSizeAsync(new Size(1024, 500));

            await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("overflow-body.html"));

            IWebElement element = await Driver.FindElementAsync(By.Name("resultsFrame"));
            Assert.That(await element.IsDisplayedAsync(), Is.True);
        }
        finally
        {
            await window.SetSizeAsync(originalSize);
        }
    }

    [Test]
    public async Task ShouldShowElementNotVisibleWithHiddenAttribute()
    {
        string url = Urls.WhereIs("hidden.html");
        await Driver.Navigate().GoToUrlAsync(url);
        IWebElement element = await Driver.FindElementAsync(By.Id("singleHidden"));
        Assert.That(await element.IsDisplayedAsync(), Is.False);
    }

    [Test]
    public async Task ShouldShowElementNotVisibleWhenParentElementHasHiddenAttribute()
    {
        string url = Urls.WhereIs("hidden.html");
        await Driver.Navigate().GoToUrlAsync(url);

        IWebElement element = await Driver.FindElementAsync(By.Id("child"));
        Assert.That(await element.IsDisplayedAsync(), Is.False);
    }

    [Test]
    public async Task ShouldBeAbleToClickOnElementsWithOpacityZero()
    {
        if (await TestUtilities.IsOldIE(Driver))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.ClickJackerPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("clickJacker"));
        Assert.That(await element.GetCssValueAsync("opacity"), Is.EqualTo("0"), "Precondition failed: clickJacker should be transparent");
        await element.ClickAsync();
        Assert.That(await element.GetCssValueAsync("opacity"), Is.EqualTo("1"));
    }

    [Test]
    public async Task ShouldBeAbleToSelectOptionsFromAnInvisibleSelect()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement select = await Driver.FindElementAsync(By.Id("invisi_select"));

        ReadOnlyCollection<IWebElement> options = await select.FindElementsAsync(By.TagName("option"));
        IWebElement apples = options[0];
        IWebElement oranges = options[1];

        Assert.That(await apples.IsSelectedAsync(), Is.True, "Apples should be selected");
        Assert.That(await oranges.IsSelectedAsync(), Is.False, "Oranges should be selected");

        await oranges.ClickAsync();
        Assert.That(await apples.IsSelectedAsync(), Is.False, "Apples should not be selected");
        Assert.That(await oranges.IsSelectedAsync(), Is.True, "Oranges should be selected");
    }

    [Test]
    public async Task CorrectlyDetectMapElementsAreShown()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MapVisibilityPage);

        IWebElement area = await Driver.FindElementAsync(By.Id("mtgt_unnamed_0"));

        bool isShown = await area.IsDisplayedAsync();
        Assert.That(isShown, Is.True, "The element and the enclosing map should be considered shown.");
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    public async Task ShouldNotBeAbleToSelectAnElementThatIsNotDisplayed()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("untogglable"));
        Assert.That(async () => await element.ClickAsync(), Throws.InstanceOf<ElementNotInteractableException>());
    }

    [Test]
    public async Task ElementsWithOpacityZeroShouldNotBeVisible()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClickJackerPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("clickJacker"));
        Assert.That(await element.IsDisplayedAsync(), Is.False);
    }
}
