// <copyright file="WindowTests.cs" company="Selenium Committers">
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
public class WindowTests : DriverTestFixture
{
    private Size originalWindowSize;

    [SetUp]
    public async Task GetBrowserWindowSize()
    {
        await Driver.Manage().Window.SetPositionAsync(new Point(50, 50));
        this.originalWindowSize = await Driver.Manage().Window.GetSizeAsync();
    }

    [TearDown]
    public async Task RestoreBrowserWindow()
    {
        await Driver.Manage().Window.SetSizeAsync(originalWindowSize);
    }

    [Test]
    public async Task ShouldBeAbleToGetTheSizeOfTheCurrentWindow()
    {
        Size size = await Driver.Manage().Window.GetSizeAsync();
        Assert.That(size.Width, Is.GreaterThan(0));
        Assert.That(size.Height, Is.GreaterThan(0));
    }

    [Test]
    public async Task ShouldBeAbleToSetTheSizeOfTheCurrentWindow()
    {
        IWindow window = Driver.Manage().Window;
        Size size = await window.GetSizeAsync();

        // resize relative to the initial size, since we don't know what it is
        Size targetSize = new Size(size.Width - 20, size.Height - 20);
        await ChangeSizeBy(-20, -20);

        Size newSize = await window.GetSizeAsync();
        Assert.That(newSize.Width, Is.EqualTo(targetSize.Width));
        Assert.That(newSize.Height, Is.EqualTo(targetSize.Height));
    }

    [Test]
    public async Task ShouldBeAbleToSetTheSizeOfTheCurrentWindowFromFrame()
    {
        IWindow window = Driver.Manage().Window;
        Size size = await window.GetSizeAsync();
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await Driver.SwitchTo().FrameAsync("fourth");

        try
        {
            // resize relative to the initial size, since we don't know what it is
            Size targetSize = new Size(size.Width - 20, size.Height - 20);
            await window.SetSizeAsync(targetSize);

            Size newSize = await window.GetSizeAsync();
            Assert.That(newSize.Width, Is.EqualTo(targetSize.Width));
            Assert.That(newSize.Height, Is.EqualTo(targetSize.Height));
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    public async Task ShouldBeAbleToSetTheSizeOfTheCurrentWindowFromIFrame()
    {
        IWindow window = Driver.Manage().Window;
        Size size = await window.GetSizeAsync();
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync("iframe1-name");

        try
        {
            // resize relative to the initial size, since we don't know what it is
            Size targetSize = new Size(size.Width - 20, size.Height - 20);
            await window.SetSizeAsync(targetSize);

            Size newSize = await window.GetSizeAsync();
            Assert.That(newSize.Width, Is.EqualTo(targetSize.Width));
            Assert.That(newSize.Height, Is.EqualTo(targetSize.Height));
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    public async Task ShouldBeAbleToGetThePositionOfTheCurrentWindow()
    {
        Point position = await Driver.Manage().Window.GetPositionAsync();
        Assert.That(position.X, Is.GreaterThan(0));
        Assert.That(position.Y, Is.GreaterThan(0));
    }

    [Test]
    public async Task ShouldBeAbleToSetThePositionOfTheCurrentWindow()
    {
        IWindow window = Driver.Manage().Window;
        await window.SetSizeAsync(new Size(200, 200));
        Point position = await window.GetPositionAsync();

        Point targetPosition = new Point(position.X + 10, position.Y + 10);
        await window.SetPositionAsync(targetPosition);

        Point newLocation = await window.GetPositionAsync();

        Assert.That(newLocation.X, Is.EqualTo(targetPosition.X));
        Assert.That(newLocation.Y, Is.EqualTo(targetPosition.Y));
    }

    [Test]
    public async Task ShouldBeAbleToMaximizeTheCurrentWindow()
    {
        Size targetSize = new Size(640, 400);

        await ChangeSizeTo(targetSize);

        await Maximize();

        IWindow window = Driver.Manage().Window;
        Assert.That((await window.GetSizeAsync()).Height, Is.GreaterThan(targetSize.Height));
        Assert.That((await window.GetSizeAsync()).Width, Is.GreaterThan(targetSize.Width));
    }

    [Test]
    public async Task ShouldBeAbleToMaximizeTheWindowFromFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await ChangeSizeTo(new Size(640, 400));

        await Driver.SwitchTo().FrameAsync("fourth");
        try
        {
            await Maximize();
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    public async Task ShouldBeAbleToMaximizeTheWindowFromIframe()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await ChangeSizeTo(new Size(640, 400));

        await Driver.SwitchTo().FrameAsync("iframe1-name");
        try
        {
            await Maximize();
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not support full screen")]
    [IgnoreBrowser(Browser.Safari, "Ignored for Safari in the Java tests")]
    public async Task ShouldBeAbleToFullScreenTheWindowFromFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FramesetPage);
        await ChangeSizeTo(new Size(640, 400));

        await Driver.SwitchTo().FrameAsync("fourth");
        try
        {
            await FullScreen();
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not support full screen")]
    [IgnoreBrowser(Browser.Safari, "Ignored for Safari in the Java tests")]
    public async Task ShouldBeAbleToFullScreenTheWindowFromIframe()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await ChangeSizeTo(new Size(640, 400));

        await Driver.SwitchTo().FrameAsync("iframe1-name");
        try
        {
            await FullScreen();
        }
        finally
        {
            await Driver.SwitchTo().DefaultContentAsync();
        }
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------

    [Test]
    [IgnoreBrowser(Browser.IE, "Edge in IE Mode does not support full screen")]
    public async Task ShouldBeAbleToFullScreenTheCurrentWindow()
    {
        // Headless Chrome will not make its initial about:blank page full screen.
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWindow window = Driver.Manage().Window;
        Size origSize = await window.GetSizeAsync();

        Size targetSize = new Size(640, 400);

        await ChangeSizeTo(targetSize);

        await FullScreen();

        Size windowSize = await window.GetSizeAsync();

        Assert.That(windowSize.Height, Is.GreaterThan(targetSize.Height));
        Assert.That(windowSize.Width, Is.GreaterThan(targetSize.Width));
    }

    [Test]
    public async Task ShouldBeAbleToMinimizeTheCurrentWindow()
    {
        Size targetSize = new Size(640, 400);

        await ChangeSizeTo(targetSize);

        await Driver.Manage().Window.MinimizeAsync();

        Assert.That(await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return document.hidden;"), Is.True);
    }

    private async Task FullScreen()
    {
        IWindow window = Driver.Manage().Window;
        Size currentSize = await window.GetSizeAsync();
        await window.FullScreenAsync();
        await WaitForAsync(WindowHeightToBeGreaterThan(currentSize.Height), "Window height was not greater than " + currentSize.Height.ToString());
        await WaitForAsync(WindowWidthToBeGreaterThan(currentSize.Width), "Window width was not greater than " + currentSize.Width.ToString());
    }

    private async Task Maximize()
    {
        IWindow window = Driver.Manage().Window;
        Size currentSize = await window.GetSizeAsync();
        await window.MaximizeAsync();
        await WaitForAsync(WindowHeightToBeGreaterThan(currentSize.Height), "Window height was not greater than " + currentSize.Height.ToString());
        await WaitForAsync(WindowWidthToBeGreaterThan(currentSize.Width), "Window width was not greater than " + currentSize.Width.ToString());
    }

    private async Task ChangeSizeTo(Size targetSize)
    {
        IWindow window = Driver.Manage().Window;
        await window.SetSizeAsync(targetSize);
        await WaitForAsync(WindowHeightToBeEqualTo(targetSize.Height), "Window height was " + (await window.GetSizeAsync()).Height + " not " + targetSize.Height.ToString());
        await WaitForAsync(WindowWidthToBeEqualTo(targetSize.Width), "Window width was not " + targetSize.Width.ToString());
    }

    private async Task ChangeSizeBy(int deltaX, int deltaY)
    {
        IWindow window = Driver.Manage().Window;
        Size size = await window.GetSizeAsync();
        await ChangeSizeTo(new Size(size.Width + deltaX, size.Height + deltaY));
    }

    private Func<Task<bool>> WindowHeightToBeEqualTo(int height)
    {
        return async () => { return (await Driver.Manage().Window.GetSizeAsync()).Height == height; };
    }

    private Func<Task<bool>> WindowWidthToBeEqualTo(int width)
    {
        return async () => { return (await Driver.Manage().Window.GetSizeAsync()).Width == width; };
    }

    private Func<Task<bool>> WindowHeightToBeGreaterThan(int height)
    {
        return async () => { return (await Driver.Manage().Window.GetSizeAsync()).Height > height; };
    }

    private Func<Task<bool>> WindowWidthToBeGreaterThan(int width)
    {
        return async () => { return (await Driver.Manage().Window.GetSizeAsync()).Width > width; };
    }

    private Func<Task<bool>> WindowHeightToBeLessThan(int height)
    {
        return async () => { return (await Driver.Manage().Window.GetSizeAsync()).Height < height; };
    }

    private Func<Task<bool>> WindowWidthToBeLessThan(int width)
    {
        return async () => { return (await Driver.Manage().Window.GetSizeAsync()).Width < width; };
    }
}
