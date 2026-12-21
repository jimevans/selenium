// <copyright file="PenPointerTests.cs" company="Selenium Committers">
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
using OpenQA.Selenium.Interactions;

namespace OpenQA.Selenium.Tests.Interactions;

// Ported from the Java bindings' PenPointerTest.
[TestFixture]
public class PenPointerTests : DriverTestFixture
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
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    public async Task ShouldAllowDraggingElementWithPenMovesItToAnotherList()
    {
        await PerformDragAndDropWithPenAsync();
        IWebElement dragInto = await Driver.FindElementAsync(By.Id("sortable1"));
        Assert.That(await dragInto.FindElementsAsync(By.TagName("li")), Has.Count.EqualTo(6));
    }

    // Like the test above, but also checks that the right events were fired.
    [Test]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    public async Task DraggingElementWithPenFiresEvents()
    {
        await PerformDragAndDropWithPenAsync();
        IWebElement dragReporter = await Driver.FindElementAsync(By.Id("dragging_reports"));
        Assert.That(await dragReporter.GetTextAsync(), Does.Match("Nothing happened\\. (?:DragOut *)+DropIn RightItem 3"));
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    public async Task ShouldAllowDragAndDropWithPen()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DroppableItems);
        IWebElement toDrag = await Driver.FindElementAsync(By.Id("draggable"));
        IWebElement dropInto = await Driver.FindElementAsync(By.Id("droppable"));

        await Pen().ClickAndHold(toDrag).Build().PerformAsync();
        await Pen().MoveToElement(dropInto).Build().PerformAsync();
        await Pen().Release(dropInto).Build().PerformAsync();

        IWebElement dropText = await dropInto.FindElementAsync(By.TagName("p"));
        await WaitForAsync(ElementTextToEqual(dropText, "Dropped!"), "The element was not dropped");
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    public async Task ShouldAllowMoveAndClickWithPen()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement toClick = await Driver.FindElementAsync(By.Id("clickField"));

        await Pen().MoveToElement(toClick).Click().Build().PerformAsync();

        await WaitForAsync(async () => await toClick.GetDomPropertyAsync("value") == "Clicked", "The field was not clicked");
    }

    [Test]
    public async Task ShouldNotMovePenToANullLocator()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        Assert.That(() => Pen().MoveToElement(null), Throws.InstanceOf<ArgumentException>());
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    public async Task MovingPenPastViewPortThrowsException()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        Assert.That(
            async () => await Pen().MoveByOffset(-1000, -1000).Build().PerformAsync(),
            Throws.InstanceOf<MoveTargetOutOfBoundsException>());
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    public async Task ShouldClickElementInIFrameWithPen()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClicksPage);
        try
        {
            await Driver.SwitchTo().FrameAsync("source");
            IWebElement element = await Driver.FindElementAsync(By.Id("otherframe"));
            await Pen().MoveToElement(element).Click().Build().PerformAsync();

            await (await Driver.SwitchTo().DefaultContentAsync()).SwitchTo().FrameAsync("target");
            IWebElement span = await Driver.FindElementAsync(By.Id("span"));
            await WaitForAsync(ElementTextToEqual(span, "An inline element"), "The frame did not show the inline element");
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    [IgnoreBrowser(Browser.Chrome, "Chrome sends no events over BiDi while a pen hovers", OnlyOverBiDi = true)]
    public async Task ShouldAllowUsersToHoverOverElementsWithPen()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("menu1"));
        IWebElement item = await Driver.FindElementAsync(By.Id("item1"));
        Assert.That(await item.GetTextAsync(), Is.Empty);

        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("arguments[0].style.background = 'green'", element);
        await Pen().MoveToElement(element).Build().PerformAsync();

        await WaitForAsync(ElementTextToNotEqual(item, string.Empty), "The menu item did not appear");
        Assert.That(await item.GetTextAsync(), Is.EqualTo("Item 1"));
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    [IgnoreBrowser(Browser.Chrome, "Chrome sends no events over BiDi while a pen hovers", OnlyOverBiDi = true)]
    public async Task PenHoverPersists()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        // Move away from the menu, in case the pen is still over it.
        await Pen().MoveToElement(await Driver.FindElementAsync(By.Id("dynamo"))).Build().PerformAsync();

        IWebElement menu = await Driver.FindElementAsync(By.Id("menu1"));
        IWebElement menuItem = await Driver.FindElementAsync(By.Id("item1"));
        Assert.That(await menuItem.IsDisplayedAsync(), Is.False);
        Assert.That(await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync(), Is.Empty.Or.Matches<string>(string.IsNullOrWhiteSpace));

        await Pen().MoveToElement(menu).Build().PerformAsync();
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("arguments[0].style.background = 'green'", menu);

        await WaitForAsync(async () => await menuItem.IsDisplayedAsync(), "The menu item did not appear");
        Assert.That(await menuItem.GetTextAsync(), Is.EqualTo("Item 1"));

        await menuItem.ClickAsync();
        IWebElement result = await Driver.FindElementAsync(By.Id("result"));
        await WaitForAsync(ElementTextToEqual(result, "item 1"), "The menu item was not clicked");
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    [IgnoreBrowser(Browser.Chrome, "Chrome sends no events over BiDi while a pen hovers", OnlyOverBiDi = true)]
    public async Task MovingPenByRelativeOffset()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MouseTrackerPage);
        IWebElement trackerDiv = await Driver.FindElementAsync(By.Id("mousetracker"));
        await Pen().MoveToElement(trackerDiv).Build().PerformAsync();

        IWebElement reporter = await Driver.FindElementAsync(By.Id("status"));
        await WaitForAsync(FuzzyMatchingOfCoordinates(reporter, 50, 200), "Coordinate matching was not within tolerance");

        await Pen().MoveByOffset(10, 20).Build().PerformAsync();
        await WaitForAsync(FuzzyMatchingOfCoordinates(reporter, 60, 220), "Coordinate matching was not within tolerance");
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    [IgnoreBrowser(Browser.Chrome, "Chrome sends no events over BiDi while a pen hovers", OnlyOverBiDi = true)]
    public async Task MovingPenToRelativeElementOffset()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MouseTrackerPage);
        IWebElement trackerDiv = await Driver.FindElementAsync(By.Id("mousetracker"));
        Size size = await trackerDiv.GetSizeAsync();

        await Pen().MoveToElement(trackerDiv, 95 - size.Width / 2, 195 - size.Height / 2).Build().PerformAsync();

        IWebElement reporter = await Driver.FindElementAsync(By.Id("status"));
        await WaitForAsync(FuzzyMatchingOfCoordinates(reporter, 95, 195), "Coordinate matching was not within tolerance");
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    [IgnoreBrowser(Browser.Chrome, "Chrome sends no events over BiDi while a pen hovers", OnlyOverBiDi = true)]
    public async Task MovingPenToRelativeZeroElementOffset()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MouseTrackerPage);
        IWebElement trackerDiv = await Driver.FindElementAsync(By.Id("mousetracker"));
        await Pen().MoveToElement(trackerDiv, 0, 0).Build().PerformAsync();

        IWebElement reporter = await Driver.FindElementAsync(By.Id("status"));
        Size size = await trackerDiv.GetSizeAsync();
        await WaitForAsync(FuzzyMatchingOfCoordinates(reporter, size.Width / 2, size.Height / 2), "Coordinate matching was not within tolerance");
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    [IgnoreBrowser(Browser.Chrome, "Chrome sends no events over BiDi while a pen hovers", OnlyOverBiDi = true)]
    public async Task MovePenRelativeToBody()
    {
        // The set-up releases the input state, so the pen starts at the top left of the page.
        await Driver.Navigate().GoToUrlAsync(Urls.MouseTrackerPage);
        await Pen().MoveByOffset(70, 180).Build().PerformAsync();

        IWebElement reporter = await Driver.FindElementAsync(By.Id("status"));
        await WaitForAsync(FuzzyMatchingOfCoordinates(reporter, 70, 180), "Coordinate matching was not within tolerance");
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    [IgnoreBrowser(Browser.Chrome, "Chrome sends no events over BiDi while a pen hovers", OnlyOverBiDi = true)]
    public async Task MovePenByOffsetOverAndOutOfAnElement()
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

        await Pen().MoveToElement(greenbox, xOffset, yOffset).Build().PerformAsync();
        await WaitForAsync(ElementColorToBe(redbox, Color.Green), "The red box did not turn green");

        await Pen().MoveToElement(greenbox, xOffset, yOffset).MoveByOffset(shiftX, shiftY).Build().PerformAsync();
        await WaitForAsync(ElementColorToBe(redbox, Color.Red), "The red box did not turn red");

        await Pen().MoveToElement(greenbox, xOffset, yOffset).MoveByOffset(shiftX, shiftY).MoveByOffset(-shiftX, -shiftY).Build().PerformAsync();
        await WaitForAsync(ElementColorToBe(redbox, Color.Green), "The red box did not turn green again");
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    [IgnoreBrowser(Browser.Chrome, "Chrome sends no events over BiDi while a pen hovers", OnlyOverBiDi = true)]
    public async Task CanMovePenOverAndOutOfAnElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MouseOverPage);
        IWebElement greenbox = await Driver.FindElementAsync(By.Id("greenbox"));
        IWebElement redbox = await Driver.FindElementAsync(By.Id("redbox"));
        Size greenSize = await greenbox.GetSizeAsync();
        Size redSize = await redbox.GetSizeAsync();

        await Pen().MoveToElement(greenbox, 1 - greenSize.Width / 2, 1 - greenSize.Height / 2).Build().PerformAsync();
        await WaitForAsync(ElementColorToBe(redbox, Color.Green), "The red box did not turn green");

        await Pen().MoveToElement(redbox).Build().PerformAsync();
        await WaitForAsync(ElementColorToBe(redbox, Color.Red), "The red box did not turn red");

        await Pen().MoveToElement(redbox, redSize.Width + 1, redSize.Height + 1).Build().PerformAsync();
        await WaitForAsync(ElementColorToBe(redbox, Color.Green), "The red box did not turn green again");
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support pen pointers")]
    [IgnoreBrowser(Browser.Chrome, "Chrome reports pen positions over BiDi that are off by up to two pixels", OnlyOverBiDi = true)]
    public async Task ShouldSetPointerEventProperties()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("pointerActionsPage.html"));
        IWebElement pointerArea = await Driver.FindElementAsync(By.Id("pointerArea"));

        PointerInputDevice pen = new PointerInputDevice(PointerKind.Pen, "default pen");
        PointerInputDevice.PointerEventProperties properties = new PointerInputDevice.PointerEventProperties { TiltX = -72, TiltY = 9, Twist = 86 };
        TimeSpan moveDuration = TimeSpan.FromMilliseconds(800);
        ActionSequence sequence = new ActionSequence(pen)
            .AddAction(pen.CreatePointerMove(pointerArea, 0, 0, TimeSpan.Zero))
            .AddAction(pen.CreatePointerDown(MouseButton.Left))
            .AddAction(pen.CreatePointerMove(pointerArea, 2, 2, moveDuration, properties))
            .AddAction(pen.CreatePointerUp(MouseButton.Left));

        Stopwatch watch = Stopwatch.StartNew();
        await ((IActionExecutor)Driver).PerformActionsAsync([sequence]);
        Assert.That(watch.Elapsed, Is.GreaterThanOrEqualTo(moveDuration));

        ReadOnlyCollection<IWebElement> moves = await Driver.FindElementsAsync(By.ClassName("pointermove"));
        Dictionary<string, string> moveTo = await ReadPropertiesAsync(moves[0]);
        Dictionary<string, string> down = await ReadPropertiesAsync(await Driver.FindElementAsync(By.ClassName("pointerdown")));
        Dictionary<string, string> moveBy = await ReadPropertiesAsync(moves[1]);
        Dictionary<string, string> up = await ReadPropertiesAsync(await Driver.FindElementAsync(By.ClassName("pointerup")));

        // The pointer goes to the element's in-view center point, which the spec rounds down.
        Dictionary<string, object> center = (Dictionary<string, object>)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(
            "const r = arguments[0].getBoundingClientRect(); return { x: Math.floor((r.left + r.right) / 2) + scrollX, y: Math.floor((r.top + r.bottom) / 2) + scrollY };",
            pointerArea);
        int centerX = Convert.ToInt32(center["x"]);
        int centerY = Convert.ToInt32(center["y"]);

        Assert.Multiple(() =>
        {
            Assert.That(moveTo["button"], Is.EqualTo("-1"));
            Assert.That(moveTo["pageX"], Is.EqualTo(centerX.ToString()));
            Assert.That(moveTo["pageY"], Is.EqualTo(centerY.ToString()));
            Assert.That(down["button"], Is.EqualTo("0"));
            Assert.That(down["pageX"], Is.EqualTo(centerX.ToString()));
            Assert.That(down["pageY"], Is.EqualTo(centerY.ToString()));
            Assert.That(moveBy["button"], Is.EqualTo("-1"));
            Assert.That(moveBy["pageX"], Is.EqualTo((centerX + 2).ToString()));
            Assert.That(moveBy["pageY"], Is.EqualTo((centerY + 2).ToString()));
            Assert.That(moveBy["tiltX"], Is.EqualTo("-72"));
            Assert.That(moveBy["tiltY"], Is.EqualTo("9"));
            Assert.That(moveBy["twist"], Is.EqualTo("86"));
            Assert.That(up["button"], Is.EqualTo("0"));
            Assert.That(up["pageX"], Is.EqualTo((centerX + 2).ToString()));
            Assert.That(up["pageY"], Is.EqualTo((centerY + 2).ToString()));
        });
    }

    private Actions Pen()
    {
        return new Actions(Driver).SetActivePointer(PointerKind.Pen, "default pen");
    }

    private async Task PerformDragAndDropWithPenAsync()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DraggableLists);
        IWebElement dragReporter = await Driver.FindElementAsync(By.Id("dragging_reports"));
        IWebElement toDrag = await Driver.FindElementAsync(By.Id("rightitem-3"));
        IWebElement dragInto = await Driver.FindElementAsync(By.Id("sortable1"));
        IWebElement leftItem = await Driver.FindElementAsync(By.Id("leftitem-4"));

        try
        {
            await Pen().ClickAndHold(toDrag).Build().PerformAsync();
            await Pen().MoveToElement(leftItem).Build().PerformAsync();
            await Pen().MoveToElement(dragInto).Build().PerformAsync();

            Assert.That(await dragReporter.GetTextAsync(), Does.Match("Nothing happened\\. (?:DragOut *)+"));
        }
        finally
        {
            await Pen().Release(dragInto).Build().PerformAsync();
        }
    }

    private static async Task<Dictionary<string, string>> ReadPropertiesAsync(IWebElement element)
    {
        // The text is the event's type, then "name: value" pairs separated by commas.
        string text = await element.GetTextAsync();
        Dictionary<string, string> properties = [];
        foreach (string pair in text.Substring(text.IndexOf(' ') + 1).Split([", "], StringSplitOptions.None))
        {
            string[] parts = pair.Split([": "], 2, StringSplitOptions.None);
            properties[parts[0]] = parts.Length > 1 ? parts[1] : string.Empty;
        }

        return properties;
    }

    private Func<Task<bool>> FuzzyMatchingOfCoordinates(IWebElement element, int x, int y)
    {
        return async () =>
        {
            string[] coordinates = (await element.GetTextAsync()).Split(',');
            int gotX = (int)Math.Round(double.Parse(coordinates[0].Trim(), System.Globalization.CultureInfo.InvariantCulture));
            int gotY = (int)Math.Round(double.Parse(coordinates[1].Trim(), System.Globalization.CultureInfo.InvariantCulture));

            // Everything within 5 pixels is close enough.
            return Math.Abs(x - gotX) < 5 && Math.Abs(y - gotY) < 5;
        };
    }

    private static Func<Task<bool>> ElementTextToEqual(IWebElement element, string text)
    {
        return async () => await element.GetTextAsync() == text;
    }

    private static Func<Task<bool>> ElementTextToNotEqual(IWebElement element, string text)
    {
        return async () => await element.GetTextAsync() != text;
    }

    private static Func<Task<bool>> ElementColorToBe(IWebElement element, Color color)
    {
        return async () =>
        {
            string value = await element.GetCssValueAsync("background-color");
            return value == $"rgb({color.R}, {color.G}, {color.B})" || value == $"rgba({color.R}, {color.G}, {color.B}, 1)";
        };
    }
}
