// <copyright file="BasicMouseInterfaceTests.cs" company="Selenium Committers">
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
using System.Drawing;
using OpenQA.Selenium.Interactions;

namespace OpenQA.Selenium.Tests.Interactions;

[TestFixture]
public class BasicMouseInterfaceTests : DriverTestFixture
{
    [SetUp]
    public async Task SetupTest()
    {
        if (Driver is IActionExecutor actionExecutor)
        {
            await actionExecutor.ResetInputStateAsync();
        }
    }

    [Test]
    public void ShouldSetActivePointer()
    {
        Actions actionProvider = new Actions(Driver);
        actionProvider.SetActivePointer(PointerKind.Mouse, "test mouse");

        PointerInputDevice device = actionProvider.GetActivePointer();

        Assert.That(device.DeviceName, Is.EqualTo("test mouse"));
    }

    [Test]
    public async Task ShouldAllowDraggingElementWithMouseMovesItToAnotherList()
    {
        await PerformDragAndDropWithMouse();
        IWebElement dragInto = await Driver.FindElementAsync(By.Id("sortable1"));
        Assert.That(await dragInto.FindElementsAsync(By.TagName("li")), Has.Exactly(6).Items);
    }

    // This test is very similar to DraggingElementWithMouse. The only
    // difference is that this test also verifies the correct events were fired.
    [Test]
    public async Task DraggingElementWithMouseFiresEvents()
    {
        await PerformDragAndDropWithMouse();
        IWebElement dragReporter = await Driver.FindElementAsync(By.Id("dragging_reports"));
        // This is failing under HtmlUnit. A bug was filed.
        Assert.That(await dragReporter.GetTextAsync(), Does.Match("Nothing happened\\. (?:DragOut *)+DropIn RightItem 3"));
    }

    [Test]
    public async Task ShouldAllowDoubleClickThenNavigate()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement toDoubleClick = await Driver.FindElementAsync(By.Id("doubleClickField"));

        Actions actionProvider = new Actions(Driver);
        IAction dblClick = actionProvider.DoubleClick(toDoubleClick).Build();

        await dblClick.PerformAsync();
        await Driver.Navigate().GoToUrlAsync(Urls.DroppableItems);
    }

    [Test]
    public async Task ShouldAllowDragAndDrop()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DroppableItems);

        Stopwatch timer = Stopwatch.StartNew();

        while (!await IsElementAvailable(Driver, By.Id("draggable")) && (timer.Elapsed < TimeSpan.FromSeconds(15)))
        {
            Thread.Sleep(200);
        }

        if (!await IsElementAvailable(Driver, By.Id("draggable")))
        {
            throw new Exception("Could not find draggable element after 15 seconds.");
        }

        IWebElement toDrag = await Driver.FindElementAsync(By.Id("draggable"));
        IWebElement dropInto = await Driver.FindElementAsync(By.Id("droppable"));

        Actions actionProvider = new Actions(Driver);

        IAction holdDrag = actionProvider.ClickAndHold(toDrag).Build();

        IAction move = actionProvider.MoveToElement(dropInto).Build();

        IAction drop = actionProvider.Release(dropInto).Build();

        await holdDrag.PerformAsync();
        await move.PerformAsync();
        await drop.PerformAsync();

        dropInto = await Driver.FindElementAsync(By.Id("droppable"));
        string text = await (await dropInto.FindElementAsync(By.TagName("p"))).GetTextAsync();

        Assert.That(text, Is.EqualTo("Dropped!"));
    }

    [Test]
    public async Task ShouldAllowDoubleClick()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement toDoubleClick = await Driver.FindElementAsync(By.Id("doubleClickField"));

        Actions actionProvider = new Actions(Driver);
        IAction dblClick = actionProvider.DoubleClick(toDoubleClick).Build();

        await dblClick.PerformAsync();
        Assert.That(await toDoubleClick.GetAttributeAsync("value"), Is.EqualTo("DoubleClicked"));
    }

    [Test]
    public async Task ShouldAllowContextClick()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement toContextClick = await Driver.FindElementAsync(By.Id("doubleClickField"));

        Actions actionProvider = new Actions(Driver);
        IAction contextClick = actionProvider.ContextClick(toContextClick).Build();

        await contextClick.PerformAsync();
        Assert.That(await toContextClick.GetAttributeAsync("value"), Is.EqualTo("ContextClicked"));
    }

    [Test]
    [IgnoreBrowser(Browser.Remote, "API not implemented in driver")]
    public async Task ShouldAllowMoveAndClick()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement toClick = await Driver.FindElementAsync(By.Id("clickField"));

        Actions actionProvider = new Actions(Driver);
        IAction contextClick = actionProvider.MoveToElement(toClick).Click().Build();

        await contextClick.PerformAsync();
        Assert.That(await toClick.GetAttributeAsync("value"), Is.EqualTo("Clicked"), "Value should change to Clicked.");
    }

    [Test]
    [IgnoreBrowser(Browser.Remote, "API not implemented in driver")]
    public async Task ShouldAllowMoveAndClickDoubleWrappedElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement toClick = await Driver.FindElementAsync(By.Id("clickField"));

        toClick = new WebElementWrapper(toClick);
        toClick = new WebElementWrapper(toClick);

        Actions actionProvider = new Actions(Driver);
        IAction contextClick = actionProvider.MoveToElement(toClick).Click().Build();

        await contextClick.PerformAsync();
        Assert.That(await toClick.GetAttributeAsync("value"), Is.EqualTo("Clicked"), "Value should change to Clicked.");
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Not working properly in RBE, works locally with pinned browsers", OnlyInRemoteBuilds = true)]
    [IgnoreBrowser(Browser.Edge, "Not working properly in RBE, works locally with pinned browsers", OnlyInRemoteBuilds = true)]
    [IgnoreBrowser(Browser.Firefox, "Not working properly in RBE, works locally with pinned browsers", OnlyInRemoteBuilds = true)]
    public async Task ShouldMoveToLocation()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MouseInteractionPage);

        Actions actionProvider = new Actions(Driver);
        await actionProvider.MoveToLocation(100, 200).Build().PerformAsync();

        IWebElement location = await Driver.FindElementAsync(By.Id("absolute-location"));
        var coordinates = (await location.GetTextAsync()).Split(',');
        Assert.That(coordinates[0].Trim(), Is.EqualTo("100"));
        Assert.That(coordinates[1].Trim(), Is.EqualTo("200"));
    }

    [Test]
    public async Task ShouldNotMoveToANullLocator()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        Assert.That(async () => await new Actions(Driver).MoveToElement(null).PerformAsync(), Throws.InstanceOf<ArgumentException>());
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Drivers correctly click at current mouse position without another move, preserving mouse position.")]
    [IgnoreBrowser(Browser.Edge, "Drivers correctly click at current mouse position without another move, preserving mouse position.")]
    [IgnoreBrowser(Browser.Firefox, "Drivers correctly click at current mouse position without another move, preserving mouse position.")]
    [IgnoreBrowser(Browser.IE, "Drivers correctly click at current mouse position without another move, preserving mouse position.")]
    [IgnoreBrowser(Browser.Safari, "Drivers correctly click at current mouse position without another move, preserving mouse position.")]
    public async Task MousePositionIsNotPreservedInActionsChain()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement toMoveTo = await Driver.FindElementAsync(By.Id("clickField"));

        await new Actions(Driver).MoveToElement(toMoveTo).PerformAsync();
        Assert.That(async () => await new Actions(Driver).Click().PerformAsync(), Throws.InstanceOf<WebDriverException>());
    }

    [Test]
    [IgnoreBrowser(Browser.All, "Behaviour not finalized yet regarding linked images.")]
    public async Task MovingIntoAnImageEnclosedInALink()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.LinkedImage);

        // Note: For some reason, the Accessibility API in Firefox will not be available before we
        // click on something. As a work-around, click on a different element just to get going.
        await (await Driver.FindElementAsync(By.Id("linkToAnchorOnThisPage"))).ClickAsync();

        IWebElement linkElement = await Driver.FindElementAsync(By.Id("linkWithEnclosedImage"));

        // Image is 644 x 41 - move towards the end.
        // Note: The width of the link element itself is correct - 644 pixels. However,
        // the height is 17 pixels and the rectangle containing it is *underneath* the image.
        // For this reason, this action will fail.
        await new Actions(Driver).MoveToElement(linkElement, 500, 30).Click().PerformAsync();

        await WaitForAsync(TitleToBe("We Arrive Here"), "Title was not expected value");
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Moving outside of view port throws exception in spec-compliant driver")]
    [IgnoreBrowser(Browser.Edge, "Moving outside of view port throws exception in spec-compliant driver")]
    [IgnoreBrowser(Browser.Firefox, "Moving outside of view port throws exception in spec-compliant driver")]
    [IgnoreBrowser(Browser.IE, "Moving outside of view port throws exception in spec-compliant driver")]
    [IgnoreBrowser(Browser.Safari, "Moving outside of view port throws exception in spec-compliant driver")]
    public async Task MovingMouseBackAndForthPastViewPort()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("veryLargeCanvas.html"));

        IWebElement firstTarget = await Driver.FindElementAsync(By.Id("r1"));
        await new Actions(Driver).MoveToElement(firstTarget).Click().PerformAsync();

        IWebElement resultArea = await Driver.FindElementAsync(By.Id("result"));
        String expectedEvents = "First";
        await WaitForAsync(ElementTextToEqual(resultArea, expectedEvents), "Element text did not equal " + expectedEvents);

        // Move to element with id 'r2', at (2500, 50) to (2580, 100)
        await new Actions(Driver).MoveByOffset(2540 - 150, 75 - 125).Click().PerformAsync();
        expectedEvents += " Second";
        await WaitForAsync(ElementTextToEqual(resultArea, expectedEvents), "Element text did not equal " + expectedEvents);

        // Move to element with id 'r3' at (60, 1500) to (140, 1550)
        await new Actions(Driver).MoveByOffset(100 - 2540, 1525 - 75).Click().PerformAsync();
        expectedEvents += " Third";
        await WaitForAsync(ElementTextToEqual(resultArea, expectedEvents), "Element text did not equal " + expectedEvents);

        // Move to element with id 'r4' at (220,180) to (320, 230)
        await new Actions(Driver).MoveByOffset(270 - 100, 205 - 1525).Click().PerformAsync();
        expectedEvents += " Fourth";
        await WaitForAsync(ElementTextToEqual(resultArea, expectedEvents), "Element text did not equal " + expectedEvents);
    }

    [Test]
    public async Task ShouldClickElementInIFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClicksPage);
        try
        {
            await Driver.SwitchTo().FrameAsync("source");
            IWebElement element = await Driver.FindElementAsync(By.Id("otherframe"));
            await new Actions(Driver).MoveToElement(element).Click().PerformAsync();
            await (await Driver.SwitchTo().DefaultContentAsync()).SwitchTo().FrameAsync("target");
            await WaitForAsync(async () => { return await (await Driver.FindElementAsync(By.Id("span"))).GetTextAsync() == "An inline element"; }, "Could not find element with text 'An inline element'");
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    public async Task ShouldAllowUsersToHoverOverElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("menu1"));

        IWebElement item = await Driver.FindElementAsync(By.Id("item1"));
        Assert.That(await item.GetTextAsync(), Is.EqualTo(""));

        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("arguments[0].style.background = 'green'", element);
        Actions actionBuilder = new Actions(Driver);
        await actionBuilder.MoveToElement(element).PerformAsync();

        item = await Driver.FindElementAsync(By.Id("item1"));
        Assert.That(await item.GetTextAsync(), Is.EqualTo("Item 1"));
    }

    [Test]
    public async Task HoverPersists()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        // Move to a different element to make sure the mouse is not over the
        // element with id 'item1' (from a previous test).
        await new Actions(Driver).MoveToElement(await Driver.FindElementAsync(By.Id("dynamo"))).PerformAsync();

        IWebElement element = await Driver.FindElementAsync(By.Id("menu1"));

        IWebElement item = await Driver.FindElementAsync(By.Id("item1"));
        Assert.That(await item.GetTextAsync(), Is.Empty);

        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("arguments[0].style.background = 'green'", element);
        await new Actions(Driver).MoveToElement(element).PerformAsync();

        // Intentionally wait to make sure hover persists.
        Thread.Sleep(2000);

        await WaitForAsync(ElementTextToNotEqual(item, ""), "Element text was empty after timeout");

        Assert.That(await item.GetTextAsync(), Is.EqualTo("Item 1"));
    }

    [Test]
    public async Task MovingMouseByRelativeOffset()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MouseTrackerPage);

        IWebElement trackerDiv = await Driver.FindElementAsync(By.Id("mousetracker"));
        await new Actions(Driver).MoveToElement(trackerDiv).Build().PerformAsync();

        IWebElement reporter = await Driver.FindElementAsync(By.Id("status"));

        await WaitForAsync(FuzzyMatchingOfCoordinates(reporter, 50, 200), "Coordinate matching was not within tolerance");

        await new Actions(Driver).MoveByOffset(10, 20).Build().PerformAsync();

        await WaitForAsync(FuzzyMatchingOfCoordinates(reporter, 60, 220), "Coordinate matching was not within tolerance");
    }

    [Test]
    public async Task MovingMouseToRelativeElementOffset()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MouseTrackerPage);

        IWebElement trackerDiv = await Driver.FindElementAsync(By.Id("mousetracker"));
        Size size = await trackerDiv.GetSizeAsync();

        await new Actions(Driver).MoveToElement(trackerDiv, 95 - size.Width / 2, 195 - size.Height / 2).Build().PerformAsync();

        IWebElement reporter = await Driver.FindElementAsync(By.Id("status"));

        await WaitForAsync(FuzzyMatchingOfCoordinates(reporter, 95, 195), "Coordinate matching was not within tolerance");
    }

    [Test]
    public async Task MovingMouseToRelativeZeroElementOffset()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MouseTrackerPage);

        IWebElement trackerDiv = await Driver.FindElementAsync(By.Id("mousetracker"));
        Size size = await trackerDiv.GetSizeAsync();

        await new Actions(Driver).MoveToElement(trackerDiv, -size.Width / 2, -size.Height / 2).PerformAsync();

        IWebElement reporter = await Driver.FindElementAsync(By.Id("status"));

        await WaitForAsync(FuzzyMatchingOfCoordinates(reporter, 0, 0), "Coordinate matching was not within tolerance");
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true)]
    public async Task MoveRelativeToBody()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MouseTrackerPage);

        await new Actions(Driver).MoveByOffset(50, 100).Build().PerformAsync();

        IWebElement reporter = await Driver.FindElementAsync(By.Id("status"));

        await WaitForAsync(FuzzyMatchingOfCoordinates(reporter, 50, 100), "Coordinate matching was not within tolerance");
    }

    [Test]
    public async Task MoveMouseByOffsetOverAndOutOfAnElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MouseOverPage);

        IWebElement greenbox = await Driver.FindElementAsync(By.Id("greenbox"));
        IWebElement redbox = await Driver.FindElementAsync(By.Id("redbox"));
        Point greenboxPosition = await greenbox.GetLocationAsync();
        Point redboxPosition = await redbox.GetLocationAsync();
        int shiftX = redboxPosition.X - greenboxPosition.X;
        int shiftY = redboxPosition.Y - greenboxPosition.Y;

        Size greenBoxSize = await greenbox.GetSizeAsync();
        int xOffset = 2 - greenBoxSize.Width / 2;
        int yOffset = 2 - greenBoxSize.Height / 2;

        await new Actions(Driver).MoveToElement(greenbox, xOffset, yOffset).PerformAsync();
        await WaitForAsync(ElementColorToBe(redbox, Color.Green), "element color was not green");

        await new Actions(Driver).MoveToElement(greenbox, xOffset, yOffset).MoveByOffset(shiftX, shiftY).PerformAsync();
        await WaitForAsync(ElementColorToBe(redbox, Color.Red), "element color was not red");

        await new Actions(Driver).MoveToElement(greenbox, xOffset, yOffset).MoveByOffset(shiftX, shiftY).MoveByOffset(-shiftX, -shiftY).PerformAsync();
        await WaitForAsync(ElementColorToBe(redbox, Color.Green), "element color was not red");
    }

    [Test]
    public async Task CanMouseOverAndOutOfAnElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MouseOverPage);

        IWebElement greenbox = await Driver.FindElementAsync(By.Id("greenbox"));
        IWebElement redbox = await Driver.FindElementAsync(By.Id("redbox"));
        Size greenSize = await greenbox.GetSizeAsync();
        Size redSize = await redbox.GetSizeAsync();

        await new Actions(Driver).MoveToElement(greenbox, 1 - greenSize.Width / 2, 1 - greenSize.Height / 2).PerformAsync();
        Assert.That(await redbox.GetCssValueAsync("background-color"), Is.EqualTo("rgba(0, 128, 0, 1)").Or.EqualTo("rgb(0, 128, 0)"));

        await new Actions(Driver).MoveToElement(redbox).PerformAsync();
        Assert.That(await redbox.GetCssValueAsync("background-color"), Is.EqualTo("rgba(255, 0, 0, 1)").Or.EqualTo("rgb(255, 0, 0)"));

        await new Actions(Driver).MoveToElement(redbox, redSize.Width / 2 + 2, redSize.Height / 2 + 2).PerformAsync();
        Assert.That(await redbox.GetCssValueAsync("background-color"), Is.EqualTo("rgba(0, 128, 0, 1)").Or.EqualTo("rgb(0, 128, 0)"));
    }

    private Func<Task<bool>> FuzzyMatchingOfCoordinates(IWebElement element, int x, int y)
    {
        return async () =>
        {
            return FuzzyPositionMatching(x, y, await element.GetTextAsync());
        };
    }

    private bool FuzzyPositionMatching(int expectedX, int expectedY, String locationTuple)
    {
        string[] splitString = locationTuple.Split(',');
        int gotX = Convert.ToInt16(Math.Round(Convert.ToDouble(splitString[0].Trim())));
        int gotY = Convert.ToInt16(Math.Round(Convert.ToDouble(splitString[1].Trim())));

        // Everything within 5 pixels range is OK
        const int ALLOWED_DEVIATION = 5;
        return Math.Abs(expectedX - gotX) < ALLOWED_DEVIATION && Math.Abs(expectedY - gotY) < ALLOWED_DEVIATION;
    }

    private async Task PerformDragAndDropWithMouse()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DraggableLists);

        IWebElement dragReporter = await Driver.FindElementAsync(By.Id("dragging_reports"));

        IWebElement toDrag = await Driver.FindElementAsync(By.Id("rightitem-3"));
        IWebElement dragInto = await Driver.FindElementAsync(By.Id("sortable1"));

        IAction holdItem = new Actions(Driver).ClickAndHold(toDrag).Build();

        IAction moveToSpecificItem = new Actions(Driver).MoveToElement(await Driver.FindElementAsync(By.Id("leftitem-4"))).Build();

        IAction moveToOtherList = new Actions(Driver).MoveToElement(dragInto).Build();

        IAction drop = new Actions(Driver).Release(dragInto).Build();

        Assert.That(await dragReporter.GetTextAsync(), Is.EqualTo("Nothing happened."));

        await holdItem.PerformAsync();
        await moveToSpecificItem.PerformAsync();
        await moveToOtherList.PerformAsync();

        Assert.That(await dragReporter.GetTextAsync(), Does.Match("Nothing happened\\. (?:DragOut *)+"));
        await drop.PerformAsync();
    }

    private async Task<bool> IsElementAvailable(IWebDriver driver, By locator)
    {
        try
        {
            await driver.FindElementAsync(locator);
            return true;
        }
        catch (NoSuchElementException)
        {
            return false;
        }
    }

    private Func<Task<bool>> TitleToBe(string desiredTitle)
    {
        return async () => await Driver.GetTitleAsync() == desiredTitle;
    }

    private Func<Task<bool>> ValueToBe(IWebElement element, string desiredValue)
    {
        return async () => await element.GetDomPropertyAsync("value") == desiredValue;
    }

    private Func<Task<bool>> ElementTextToEqual(IWebElement element, string text)
    {
        return async () => await element.GetTextAsync() == text;
    }

    private Func<Task<bool>> ElementTextToNotEqual(IWebElement element, string text)
    {
        return async () => await element.GetTextAsync() != text;
    }

    private Func<Task<bool>> ElementColorToBe(IWebElement element, Color color)
    {
        return async () =>
        {
            string rgb = string.Format("rgb({0}, {1}, {2})", color.R, color.G, color.B);
            string rgba = string.Format("rgba({0}, {1}, {2}, 1)", color.R, color.G, color.B);
            string value = await element.GetCssValueAsync("background-color");
            return value == rgb || value == rgba;
        };
    }

    [Test]
    public async Task MovingPastViewPortThrowsException()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        Assert.That(
            async () => await new Actions(Driver).MoveByOffset(-1000, -1000).Build().PerformAsync(),
            Throws.InstanceOf<MoveTargetOutOfBoundsException>());
    }
}
