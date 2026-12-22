// <copyright file="CombinedInputActionsTests.cs" company="Selenium Committers">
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
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using OpenQA.Selenium.Interactions;

namespace OpenQA.Selenium.Tests.Interactions;

// :hover behavior affected by other session's windows in a shared display
[TestFixture]
[NonParallelizable]
public class CombinedInputActionsTests : DriverTestFixture
{
    [SetUp]
    public async Task Setup()
    {
        // new Actions(driver).SendKeys(Keys.Null).Perform();
        if (Driver is IActionExecutor actionExecutor)
        {
            await actionExecutor.ResetInputStateAsync();
        }
    }

    [TearDown]
    public async Task ReleaseModifierKeys()
    {
        // new Actions(driver).SendKeys(Keys.Null).Perform();
        if (Driver is IActionExecutor actionExecutor)
        {
            await actionExecutor.ResetInputStateAsync();
        }
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE reports [0,0] as location for <option> elements")]
    public async Task PlainClickingOnMultiSelectionList()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormSelectionPage);

        ReadOnlyCollection<IWebElement> options = await Driver.FindElementsAsync(By.TagName("option"));

        Actions actionBuider = new Actions(Driver);
        IAction selectThreeOptions = actionBuider.Click(options[1])
            .Click(options[2])
            .Click(options[3]).Build();

        await selectThreeOptions.PerformAsync();

        IWebElement showButton = await Driver.FindElementAsync(By.Name("showselected"));
        await showButton.ClickAsync();

        IWebElement resultElement = await Driver.FindElementAsync(By.Id("result"));
        Assert.That(await resultElement.GetTextAsync(), Is.EqualTo("cheddar"), "Should have picked the third option only.");
    }

    [Test]
    public async Task ShouldAllowSettingActivePointerWithKeyBoardActions()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.LoginPage);

        IWebElement username = await Driver.FindElementAsync(By.Id("username-field"));
        IWebElement password = await Driver.FindElementAsync(By.Id("password-field"));
        IWebElement login = await Driver.FindElementAsync(By.Id("login-form-submit"));

        Actions actionProvider = new Actions(Driver);
        IAction loginAction = actionProvider
        .SendKeys(username, "username")
        .SendKeys(password, "password")
        .SetActivePointer(PointerKind.Mouse, "test")
        .MoveToElement(login)
        .Click()
        .Build();

        await loginAction.PerformAsync();

        IAlert alert = await Driver.SwitchTo().AlertAsync();
        Assert.That(await alert.GetTextAsync(), Is.EqualTo("You have successfully logged in."));

        await alert.AcceptAsync();
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE reports [0,0] as location for <option> elements")]
    public async Task ShiftClickingOnMultiSelectionList()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormSelectionPage);

        ReadOnlyCollection<IWebElement> options = await Driver.FindElementsAsync(By.TagName("option"));

        Actions actionBuider = new Actions(Driver);
        IAction selectThreeOptions = actionBuider.Click(options[1])
            .KeyDown(Keys.Shift)
            .Click(options[2])
            .Click(options[3])
            .KeyUp(Keys.Shift).Build();

        await selectThreeOptions.PerformAsync();

        IWebElement showButton = await Driver.FindElementAsync(By.Name("showselected"));
        await showButton.ClickAsync();

        IWebElement resultElement = await Driver.FindElementAsync(By.Id("result"));
        Assert.That(await resultElement.GetTextAsync(), Is.EqualTo("roquefort parmigiano cheddar"), "Should have picked the last three options.");
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE reports [0,0] as location for <option> elements")]
    public async Task ControlClickingOnMultiSelectionList()
    {
        string controlModifier = Keys.Control;
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            controlModifier = Keys.Command;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.FormSelectionPage);

        ReadOnlyCollection<IWebElement> options = await Driver.FindElementsAsync(By.TagName("option"));

        Actions actionBuider = new Actions(Driver);
        IAction selectThreeOptions = actionBuider.Click(options[1])
            .KeyDown(controlModifier)
            .Click(options[3])
            .KeyUp(controlModifier).Build();

        await selectThreeOptions.PerformAsync();

        IWebElement showButton = await Driver.FindElementAsync(By.Name("showselected"));
        await showButton.ClickAsync();

        IWebElement resultElement = await Driver.FindElementAsync(By.Id("result"));
        Assert.That(await resultElement.GetTextAsync(), Is.EqualTo("roquefort cheddar"), "Should have picked the first and third options.");
    }

    [Test]
    public async Task ControlClickingOnCustomMultiSelectionList()
    {
        string controlModifier = Keys.Control;
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            controlModifier = Keys.Command;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.SelectableItemsPage);

        IWebElement reportingElement = await Driver.FindElementAsync(By.Id("infodiv"));

        Assert.That(await reportingElement.GetTextAsync(), Is.EqualTo("no info"));

        ReadOnlyCollection<IWebElement> listItems = await Driver.FindElementsAsync(By.TagName("li"));

        IAction selectThreeItems = new Actions(Driver).KeyDown(controlModifier)
            .Click(listItems[1])
            .Click(listItems[3])
            .Click(listItems[5])
            .KeyUp(controlModifier).Build();

        await selectThreeItems.PerformAsync();

        Assert.That(await reportingElement.GetTextAsync(), Is.EqualTo("#item2 #item4 #item6"));

        // Now click on another element, make sure that's the only one selected.
        await new Actions(Driver).Click(listItems[6]).Build().PerformAsync();
        Assert.That(await reportingElement.GetTextAsync(), Is.EqualTo("#item7"));
    }

    [Test]
    public async Task CanMoveMouseToAnElementInAnIframeAndClick()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("click_tests/click_in_iframe.html"));

        await WaitForAsync<IWebElement>(async () => await Driver.FindElementAsync(By.Id("ifr")), "Did not find element");
        await Driver.SwitchTo().FrameAsync("ifr");

        try
        {
            IWebElement link = await Driver.FindElementAsync(By.Id("link"));

            await new Actions(Driver)
                .MoveToElement(link)
                .Click().PerformAsync();

            await WaitForAsync(async () => await Driver.GetTitleAsync() == "Submitted Successfully!", "Browser title not correct");
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    public async Task CanClickOnLinks()
    {
        await this.NavigateToClicksPageAndClickLink();
    }

    [Test]
    public async Task CanClickOnLinksWithAnOffset()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClicksPage);

        await WaitForAsync(async () => { return await Driver.FindElementAsync(By.Id("normal")); }, "Could not find element with id 'normal'");
        IWebElement link = await Driver.FindElementAsync(By.Id("normal"));

        await new Actions(Driver)
            .MoveToElement(link, 1, 1)
            .Click().PerformAsync();

        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title is not 'XHTML Test Page'");
    }

    [Test]
    public async Task ClickAfterMoveToAnElementWithAnOffsetShouldUseLastMousePosition()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClickEventPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("eventish"));
        Point location = await element.GetLocationAsync();
        Size size = await element.GetSizeAsync();

        await new Actions(Driver)
            .MoveToElement(element, 20 - size.Width / 2, 10 - size.Height / 2)
            .Click().PerformAsync();

        await WaitForAsync<IWebElement>(async () => await Driver.FindElementAsync(By.Id("pageX")), "Did not find element with ID pageX");

        int x = Convert.ToInt16(Math.Round(Convert.ToDouble(await (await Driver.FindElementAsync(By.Id("pageX"))).GetTextAsync())));
        int y = Convert.ToInt16(Math.Round(Convert.ToDouble(await (await Driver.FindElementAsync(By.Id("pageY"))).GetTextAsync())));

        Assert.That(FuzzyPositionMatching(location.X + 20, location.Y + 10, string.Format("{0},{1}", x, y)), Is.True);
    }

    /**
     * This test demonstrates the following problem: When the representation of
     * the mouse in the driver keeps the wrong state, mouse movement will end
     * up at the wrong coordinates.
     */
    [Test]
    public async Task MouseMovementWorksWhenNavigatingToAnotherPage()
    {
        await NavigateToClicksPageAndClickLink();

        IWebElement linkId = await Driver.FindElementAsync(By.Id("linkId"));
        await new Actions(Driver)
            .MoveToElement(linkId, 1, 1)
            .Click().PerformAsync();

        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "We Arrive Here"; }, "Browser title is not 'We Arrive Here'");
    }

    [Test]
    public async Task ChordControlCutAndPaste()
    {
        string controlModifier = Keys.Control;
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            controlModifier = Keys.Command;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("keyReporter"));

        // Must scroll element into view for W3C-compliant drivers.
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("arguments[0].scrollIntoView()", element);

        await new Actions(Driver)
            .SendKeys(element, "abc def").PerformAsync();

        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("abc def"));

        //TODO: Figure out why calling sendKey(Key.CONTROL + "a") and then
        //sendKeys("x") does not work on Linux.
        await new Actions(Driver).KeyDown(controlModifier)
            .SendKeys("a" + "x").PerformAsync();

        // Release keys before next step.
        await new Actions(Driver).SendKeys(Keys.Null).PerformAsync();

        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);

        await new Actions(Driver).KeyDown(controlModifier)
            .SendKeys("v")
            .SendKeys("v").PerformAsync();

        await new Actions(Driver).SendKeys(Keys.Null).PerformAsync();

        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("abc defabc def"));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    [NeedsFreshDriver(IsCreatedBeforeTest = true)]
    public async Task CombiningShiftAndClickResultsInANewWindow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.LinkedImage);
        IWebElement link = await Driver.FindElementAsync(By.Id("link"));
        string originalTitle = await Driver.GetTitleAsync();

        await new Actions(Driver)
            .MoveToElement(link)
            .KeyDown(Keys.Shift)
            .Click()
            .KeyUp(Keys.Shift).PerformAsync();
        await WaitForAsync(async () => { return (await Driver.GetWindowHandlesAsync()).Count > 1; }, "Did not receive new window");
        Assert.That(await Driver.GetWindowHandlesAsync(), Has.Exactly(2).Items, "Should have opened a new window.");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo(originalTitle), "Should not have navigated away.");

        string originalHandle = await Driver.GetCurrentWindowHandleAsync();
        foreach (string newHandle in await Driver.GetWindowHandlesAsync())
        {
            if (newHandle != originalHandle)
            {
                await Driver.SwitchTo().WindowAsync(newHandle);
                await Driver.CloseAsync();
            }
        }

        await Driver.SwitchTo().WindowAsync(originalHandle);
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not properly handle multiple windows")]
    public async Task HoldingDownShiftKeyWhileClicking()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClickEventPage);

        IWebElement toClick = await Driver.FindElementAsync(By.Id("eventish"));

        await new Actions(Driver).MoveToElement(toClick).KeyDown(Keys.Shift).Click().KeyUp(Keys.Shift).PerformAsync();

        IWebElement shiftInfo = await WaitForAsync(async () => { return await Driver.FindElementAsync(By.Id("shiftKey")); }, "Could not find element with id 'shiftKey'");
        Assert.That(await shiftInfo.GetTextAsync(), Is.EqualTo("true"));
    }

    [Test]
    public async Task CanClickOnSuckerFishStyleMenu()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        // Move to a different element to make sure the mouse is not over the
        // element with id 'item1' (from a previous test).
        await new Actions(Driver).MoveToElement(await Driver.FindElementAsync(By.Id("dynamo"))).Build().PerformAsync();

        IWebElement element = await Driver.FindElementAsync(By.Id("menu1"));

        IWebElement target = await Driver.FindElementAsync(By.Id("item1"));
        Assert.That(await target.GetTextAsync(), Is.Empty);
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("arguments[0].style.background = 'green'", element);
        await new Actions(Driver).MoveToElement(element).Build().PerformAsync();

        // Intentionally wait to make sure hover persists.
        Thread.Sleep(2000);

        await target.ClickAsync();

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        await WaitForAsync(async () => { return (await result.GetTextAsync()).Contains("item 1"); }, "Result element does not contain text 'item 1'");
    }

    [Test]
    public async Task CanClickOnSuckerFishMenuItem()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        // Move to a different element to make sure the mouse is not over the
        // element with id 'item1' (from a previous test).
        await new Actions(Driver).MoveToElement(await Driver.FindElementAsync(By.Id("dynamo"))).Build().PerformAsync();

        IWebElement element = await Driver.FindElementAsync(By.Id("menu1"));

        await new Actions(Driver).MoveToElement(element).Build().PerformAsync();

        IWebElement target = await Driver.FindElementAsync(By.Id("item1"));

        Assert.That(await target.IsDisplayedAsync(), "Target element was not displayed");
        await target.ClickAsync();

        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        await WaitForAsync(async () => { return (await result.GetTextAsync()).Contains("item 1"); }, "Result element does not contain text 'item 1'");
    }

    [Test]
    public async Task PerformsPause()
    {
        Stopwatch timer = Stopwatch.StartNew();
        await new Actions(Driver).Pause(TimeSpan.FromMilliseconds(1200)).Build().PerformAsync();
        Assert.That(timer.Elapsed, Is.GreaterThanOrEqualTo(TimeSpan.FromMilliseconds(1200)));
    }

    [Test]
    public void ShouldHandleClashingDeviceNamesGracefully()
    {
        var actionsWithPointer = new Actions(Driver)
            .SetActivePointer(PointerKind.Mouse, "test")
            .Click();

        Assert.That(() =>
        {
            actionsWithPointer.SetActiveWheel("test");
        }, Throws.InvalidOperationException.With.Message.EqualTo("Device under the name \"test\" is not a wheel. Actual input type: Pointer"));

        var actionsWithKeyboard = new Actions(Driver)
            .SetActiveKeyboard("test")
            .KeyDown(Keys.Shift).KeyUp(Keys.Shift);

        Assert.That(() =>
        {
            actionsWithKeyboard.SetActivePointer(PointerKind.Pen, "test");
        }, Throws.InvalidOperationException.With.Message.EqualTo("Device under the name \"test\" is not a pointer. Actual input type: Key"));

        var actionsWithWheel = new Actions(Driver)
           .SetActiveWheel("test")
           .ScrollByAmount(0, 0);

        Assert.That(() =>
        {
            actionsWithWheel.SetActiveKeyboard("test");
        }, Throws.InvalidOperationException.With.Message.EqualTo("Device under the name \"test\" is not a keyboard. Actual input type: Wheel"));
    }

    private bool FuzzyPositionMatching(int expectedX, int expectedY, string locationTuple)
    {
        string[] splitString = locationTuple.Split(',');
        int gotX = int.Parse(splitString[0].Trim());
        int gotY = int.Parse(splitString[1].Trim());

        // Everything within 5 pixels range is OK
        const int ALLOWED_DEVIATION = 5;
        return Math.Abs(expectedX - gotX) < ALLOWED_DEVIATION && Math.Abs(expectedY - gotY) < ALLOWED_DEVIATION;
    }

    private async Task NavigateToClicksPageAndClickLink()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClicksPage);

        await WaitForAsync(async () => { return await Driver.FindElementAsync(By.Id("normal")); }, "Could not find element with id 'normal'");
        IWebElement link = await Driver.FindElementAsync(By.Id("normal"));

        await new Actions(Driver)
            .Click(link).PerformAsync();

        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "XHTML Test Page"; }, "Browser title is not 'XHTML Test Page'");
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE does not support pen input")]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    public async Task ShouldSelectOptionsWithBothAPenAndAMouse()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormSelectionPage);
        ReadOnlyCollection<IWebElement> options = await Driver.FindElementsAsync(By.TagName("option"));

        IAction selectThreeOptions = new Actions(Driver)
            .SetActivePointer(PointerKind.Pen, "default pen")
            .Click(options[1])
            .KeyDown(Keys.Shift)
            .Click(options[1])
            .SetActivePointer(PointerKind.Mouse, "default mouse")
            .Click(options[3])
            .KeyUp(Keys.Shift)
            .Build();
        await selectThreeOptions.PerformAsync();

        await (await Driver.FindElementAsync(By.Name("showselected"))).ClickAsync();

        IWebElement resultElement = await Driver.FindElementAsync(By.Id("result"));
        Assert.That(await resultElement.GetTextAsync(), Is.EqualTo("roquefort parmigiano cheddar"), "Should have picked the last three options");
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE does not support pen input")]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    public async Task ControlClickingWithMultiplePointers()
    {
        string controlModifier = RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? Keys.Command : Keys.Control;

        await Driver.Navigate().GoToUrlAsync(Urls.SelectableItemsPage);
        IWebElement reportingElement = await Driver.FindElementAsync(By.Id("infodiv"));
        Assert.That(await reportingElement.GetTextAsync(), Is.EqualTo("no info"));

        ReadOnlyCollection<IWebElement> listItems = await Driver.FindElementsAsync(By.TagName("li"));
        IAction selectThreeItems = new Actions(Driver)
            .KeyDown(controlModifier)
            .SetActivePointer(PointerKind.Pen, "default pen")
            .Click(listItems[1])
            .SetActivePointer(PointerKind.Mouse, "default mouse")
            .Click(listItems[3])
            .SetActivePointer(PointerKind.Pen, "default pen")
            .Click(listItems[5])
            .KeyUp(controlModifier)
            .Build();
        await selectThreeItems.PerformAsync();

        Assert.That(await reportingElement.GetTextAsync(), Is.EqualTo("#item2 #item4 #item6"));
    }
}
