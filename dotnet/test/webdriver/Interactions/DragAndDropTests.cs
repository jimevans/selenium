// <copyright file="DragAndDropTests.cs" company="Selenium Committers">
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
using System.Text.RegularExpressions;
using OpenQA.Selenium.Interactions;

namespace OpenQA.Selenium.Tests.Interactions;

[TestFixture]
public class DragAndDropTests : DriverTestFixture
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
    public async Task DragAndDropRelative()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DragAndDropPage);
        IWebElement img = await Driver.FindElementAsync(By.Id("test1"));
        Point expectedLocation = await Drag(img, await img.GetLocationAsync(), 150, 200);
        Assert.That(await img.GetLocationAsync(), Is.EqualTo(expectedLocation));
        expectedLocation = await Drag(img, await img.GetLocationAsync(), -50, -25);
        Assert.That(await img.GetLocationAsync(), Is.EqualTo(expectedLocation));
        expectedLocation = await Drag(img, await img.GetLocationAsync(), 0, 0);
        Assert.That(await img.GetLocationAsync(), Is.EqualTo(expectedLocation));
        expectedLocation = await Drag(img, await img.GetLocationAsync(), 1, -1);
        Assert.That(await img.GetLocationAsync(), Is.EqualTo(expectedLocation));
    }

    [Test]
    public async Task DragAndDropToElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DragAndDropPage);
        IWebElement img1 = await Driver.FindElementAsync(By.Id("test1"));
        IWebElement img2 = await Driver.FindElementAsync(By.Id("test2"));
        Actions actionProvider = new Actions(Driver);
        await actionProvider.DragAndDrop(img2, img1).PerformAsync();
        Assert.That(await img2.GetLocationAsync(), Is.EqualTo(await img1.GetLocationAsync()));
    }

    [Test]
    public async Task DragAndDropToElementInIframe()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        IWebElement iframe = await Driver.FindElementAsync(By.TagName("iframe"));
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("arguments[0].src = arguments[1]", iframe,
                                                    Urls.DragAndDropPage);
        await Driver.SwitchTo().FrameAsync(0);
        IWebElement img1 = await WaitForAsync<IWebElement>(async () =>
            {
                try
                {
                    IWebElement element1 = await Driver.FindElementAsync(By.Id("test1"));
                    return element1;
                }
                catch (NoSuchElementException)
                {
                    return null;
                }
            }, "Element with ID 'test1' not found");

        IWebElement img2 = await Driver.FindElementAsync(By.Id("test2"));
        await new Actions(Driver).DragAndDrop(img2, img1).PerformAsync();
        Assert.That(await img2.GetLocationAsync(), Is.EqualTo(await img1.GetLocationAsync()));
    }

    [Test]
    public async Task DragAndDropElementWithOffsetInIframeAtBottom()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("iframeAtBottom.html"));

        IWebElement iframe = await Driver.FindElementAsync(By.TagName("iframe"));
        await Driver.SwitchTo().FrameAsync(iframe);

        IWebElement img1 = await Driver.FindElementAsync(By.Id("test1"));
        Point initial = await img1.GetLocationAsync();

        await new Actions(Driver).DragAndDropToOffset(img1, 20, 20).PerformAsync();
        initial.Offset(20, 20);
        Assert.That(await img1.GetLocationAsync(), Is.EqualTo(initial));
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Moving outside of view port throws exception in spec-compliant driver")]
    [IgnoreBrowser(Browser.Edge, "Moving outside of view port throws exception in spec-compliant driver")]
    [IgnoreBrowser(Browser.Firefox, "Moving outside of view port throws exception in spec-compliant driver")]
    [IgnoreBrowser(Browser.IE, "Moving outside of view port throws exception in spec-compliant driver")]
    [IgnoreBrowser(Browser.Safari, "Moving outside of view port throws exception in spec-compliant driver")]
    public async Task DragAndDropElementWithOffsetInScrolledDiv()
    {
        if (await TestUtilities.IsFirefox(Driver) && IsNativeEventsEnabled)
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("dragAndDropInsideScrolledDiv.html"));

        IWebElement el = await Driver.FindElementAsync(By.Id("test1"));
        Point initial = await el.GetLocationAsync();

        await new Actions(Driver).DragAndDropToOffset(el, 3700, 3700).PerformAsync();
        initial.Offset(3700, 3700);
        Assert.That(await el.GetLocationAsync(), Is.EqualTo(initial));
    }

    [Test]
    public async Task ElementInDiv()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DragAndDropPage);
        IWebElement img = await Driver.FindElementAsync(By.Id("test3"));
        Point startLocation = await img.GetLocationAsync();
        Point expectedLocation = await Drag(img, startLocation, 100, 100);
        Point endLocation = await img.GetLocationAsync();
        Assert.That(endLocation, Is.EqualTo(expectedLocation));
    }

    [Test]
    public async Task DragTooFar()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DragAndDropPage);
        IWebElement img = await Driver.FindElementAsync(By.Id("test1"));

        // Dragging too far left and up does not move the element. It will be at
        // its original location after the drag.
        Point originalLocation = new Point(0, 0);
        Actions actionProvider = new Actions(Driver);
        Assert.That(async () => await actionProvider.DragAndDropToOffset(img, 2147480000, 2147400000).PerformAsync(), Throws.InstanceOf<MoveTargetOutOfBoundsException>());
        await new Actions(Driver).Release().PerformAsync();
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Moving outside of view port throws exception in spec-compliant driver")]
    [IgnoreBrowser(Browser.Edge, "Moving outside of view port throws exception in spec-compliant driver")]
    [IgnoreBrowser(Browser.Firefox, "Moving outside of view port throws exception in spec-compliant driver")]
    [IgnoreBrowser(Browser.IE, "Moving outside of view port throws exception in spec-compliant driver")]
    [IgnoreBrowser(Browser.Safari, "Moving outside of view port throws exception in spec-compliant driver")]
    public async Task ShouldAllowUsersToDragAndDropToElementsOffTheCurrentViewPort()
    {
        Size originalSize = await Driver.Manage().Window.GetSizeAsync();
        Size testSize = new Size(300, 300);
        await Driver.Navigate().GoToUrlAsync(Urls.DragAndDropPage);

        await Driver.Manage().Window.SetSizeAsync(testSize);
        try
        {
            await Driver.Navigate().GoToUrlAsync(Urls.DragAndDropPage);
            IWebElement img = await Driver.FindElementAsync(By.Id("test3"));
            Point expectedLocation = await Drag(img, await img.GetLocationAsync(), 100, 100);
            Assert.That(await img.GetLocationAsync(), Is.EqualTo(expectedLocation));
        }
        finally
        {
            await Driver.Manage().Window.SetSizeAsync(originalSize);
        }
    }

    [Test]
    public async Task DragAndDropOnJQueryItems()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DroppableItems);

        IWebElement toDrag = await Driver.FindElementAsync(By.Id("draggable"));
        IWebElement dropInto = await Driver.FindElementAsync(By.Id("droppable"));

        // Wait until all event handlers are installed.
        Thread.Sleep(500);

        Actions actionProvider = new Actions(Driver);
        await actionProvider.DragAndDrop(toDrag, dropInto).PerformAsync();

        string text = await (await dropInto.FindElementAsync(By.TagName("p"))).GetTextAsync();

        Stopwatch timer = Stopwatch.StartNew();

        while (text != "Dropped!" && (timer.Elapsed < TimeSpan.FromSeconds(15)))
        {
            Thread.Sleep(200);
            text = await (await dropInto.FindElementAsync(By.TagName("p"))).GetTextAsync();
        }

        Assert.That(text, Is.EqualTo("Dropped!"));

        IWebElement reporter = await Driver.FindElementAsync(By.Id("drop_reports"));
        // Assert that only one mouse click took place and the mouse was moved
        // during it.
        string reporterText = await reporter.GetTextAsync();
        Assert.That(reporterText, Does.Match("start( move)* down( move)+ up"));
        Assert.That(Regex.Matches(reporterText, "down"), Has.Count.EqualTo(1), "Reporter text:" + reporterText);
        Assert.That(Regex.Matches(reporterText, "up"), Has.Count.EqualTo(1), "Reporter text:" + reporterText);
        Assert.That(reporterText, Does.Contain("move"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Geckodriver does not scroll an element a pointer moves to into view, so the pointer lands on the parent that hides it", OnlyOverClassicHttp = true)]
    [IgnoreBrowser(Browser.IE, "Moving outside of view port throws exception in spec-compliant driver")]
    public async Task CanDragAnElementNotVisibleInTheCurrentViewportDueToAParentOverflow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DragDropOverflowPage);

        IWebElement toDrag = await Driver.FindElementAsync(By.Id("time-marker"));
        IWebElement dragTo = await Driver.FindElementAsync(By.Id("11am"));

        Point srcLocation = await toDrag.GetLocationAsync();
        Point targetLocation = await dragTo.GetLocationAsync();

        int yOffset = targetLocation.Y - srcLocation.Y;
        Assert.That(yOffset, Is.Not.Zero);

        await new Actions(Driver).DragAndDropToOffset(toDrag, 0, yOffset).PerformAsync();

        Assert.That(await toDrag.GetLocationAsync(), Is.EqualTo(await dragTo.GetLocationAsync()));
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    public async Task DragAndDropRelativeAndToElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.DragAndDropPage);
        IWebElement img1 = await Driver.FindElementAsync(By.Id("test1"));
        IWebElement img2 = await Driver.FindElementAsync(By.Id("test2"));
        Actions actionProvider = new Actions(Driver);
        await actionProvider.DragAndDropToOffset(img1, 100, 100).PerformAsync();
        actionProvider.Reset();
        await actionProvider.DragAndDrop(img2, img1).PerformAsync();
        Assert.That(await img2.GetLocationAsync(), Is.EqualTo(await img1.GetLocationAsync()));
    }

    private async Task<Point> Drag(IWebElement elem, Point initialLocation, int moveRightBy, int moveDownBy)
    {
        Point expectedLocation = new Point(initialLocation.X, initialLocation.Y);
        expectedLocation.Offset(moveRightBy, moveDownBy);

        Actions actionProvider = new Actions(Driver);
        await actionProvider.DragAndDropToOffset(elem, moveRightBy, moveDownBy).PerformAsync();

        return expectedLocation;
    }
}
