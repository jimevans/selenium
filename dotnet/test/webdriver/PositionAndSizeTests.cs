// <copyright file="PositionAndSizeTests.cs" company="Selenium Committers">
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
public class PositionAndSizeTests : DriverTestFixture
{
    [Test]
    public async Task ShouldBeAbleToDetermineTheLocationOfAnElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("username"));
        Point location = await element.GetLocationAsync();

        Assert.That(location.X, Is.GreaterThan(0));
        Assert.That(location.Y, Is.GreaterThan(0));
    }

    [Test]
    public async Task ShouldGetCoordinatesOfAnElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("coordinates_tests/simple_page.html"));
        Assert.That(await GetLocationInViewPort(By.Id("box")), Is.EqualTo(new Point(10, 10)));
        Assert.That(await GetLocationOnPage(By.Id("box")), Is.EqualTo(new Point(10, 10)));
    }

    [Test]
    public async Task ShouldGetCoordinatesOfAnEmptyElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("coordinates_tests/page_with_empty_element.html"));
        Assert.That(await GetLocationInViewPort(By.Id("box")), Is.EqualTo(new Point(10, 10)));
        Assert.That(await GetLocationOnPage(By.Id("box")), Is.EqualTo(new Point(10, 10)));
    }

    [Test]
    public async Task ShouldGetCoordinatesOfATransparentElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("coordinates_tests/page_with_transparent_element.html"));
        Assert.That(await GetLocationInViewPort(By.Id("box")), Is.EqualTo(new Point(10, 10)));
        Assert.That(await GetLocationOnPage(By.Id("box")), Is.EqualTo(new Point(10, 10)));
    }

    [Test]
    public async Task ShouldGetCoordinatesOfAHiddenElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("coordinates_tests/page_with_hidden_element.html"));
        Assert.That(await GetLocationInViewPort(By.Id("box")), Is.EqualTo(new Point(10, 10)));
        Assert.That(await GetLocationOnPage(By.Id("box")), Is.EqualTo(new Point(10, 10)));
    }

    [Test]
    public async Task ShouldGetCoordinatesOfAnInvisibleElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("coordinates_tests/page_with_invisible_element.html"));
        Assert.That(await GetLocationInViewPort(By.Id("box")), Is.EqualTo(new Point(0, 0)));
        Assert.That(await GetLocationOnPage(By.Id("box")), Is.EqualTo(new Point(0, 0)));
    }

    [Test]
    public async Task ShouldScrollPageAndGetCoordinatesOfAnElementThatIsOutOfViewPort()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("coordinates_tests/page_with_element_out_of_view.html"));
        int windowHeight = (await Driver.Manage().Window.GetSizeAsync()).Height;
        Point location = await GetLocationInViewPort(By.Id("box"));
        Assert.That(location.X, Is.EqualTo(10));
        Assert.That(location.Y, Is.GreaterThanOrEqualTo(0));
        Assert.That(await GetLocationOnPage(By.Id("box")), Is.EqualTo(new Point(10, 5010)));
        // GetLocationInViewPort only works within the context of a single frame
        // for W3C-spec compliant remote ends.
        // Assert.That(location.Y, Is.LessThanOrEqualTo(windowHeight - 100));
    }

    [Test]
    public async Task ShouldGetCoordinatesOfAnElementInAFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("coordinates_tests/element_in_frame.html"));
        await Driver.SwitchTo().FrameAsync("ifr");
        IWebElement box = await Driver.FindElementAsync(By.Id("box"));
        Assert.That(await box.GetLocationAsync(), Is.EqualTo(new Point(10, 10)));
        Assert.That(await GetLocationOnPage(By.Id("box")), Is.EqualTo(new Point(10, 10)));
    }

    [Test]
    public async Task ShouldGetCoordinatesInViewPortOfAnElementInAFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("coordinates_tests/element_in_frame.html"));
        await Driver.SwitchTo().FrameAsync("ifr");
        Assert.That(await GetLocationOnPage(By.Id("box")), Is.EqualTo(new Point(10, 10)));
        // GetLocationInViewPort only works within the context of a single frame
        // for W3C-spec compliant remote ends.
        // Assert.That(GetLocationInViewPort(By.Id("box")), Is.EqualTo(new Point(25, 25)));
    }

    [Test]
    public async Task ShouldGetCoordinatesInViewPortOfAnElementInANestedFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("coordinates_tests/element_in_nested_frame.html"));
        await Driver.SwitchTo().FrameAsync("ifr");
        await Driver.SwitchTo().FrameAsync("ifr");
        Assert.That(await GetLocationOnPage(By.Id("box")), Is.EqualTo(new Point(10, 10)));
        // GetLocationInViewPort only works within the context of a single frame
        // for W3C-spec compliant remote ends.
        // Assert.That(GetLocationInViewPort(By.Id("box")), Is.EqualTo(new Point(40, 40)));
    }

    [Test]
    public async Task ShouldGetCoordinatesOfAnElementWithFixedPosition()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("coordinates_tests/page_with_fixed_element.html"));
        Assert.That((await GetLocationInViewPort(By.Id("fixed"))).Y, Is.EqualTo(0));
        Assert.That((await GetLocationOnPage(By.Id("fixed"))).Y, Is.EqualTo(0));

        await (await Driver.FindElementAsync(By.Id("bottom"))).ClickAsync();
        Assert.That((await GetLocationInViewPort(By.Id("fixed"))).Y, Is.EqualTo(0));
        Assert.That((await GetLocationOnPage(By.Id("fixed"))).Y, Is.GreaterThan(0));
    }

    [Test]
    public async Task ShouldCorrectlyIdentifyThatAnElementHasWidthAndHeight()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        IWebElement shrinko = await Driver.FindElementAsync(By.Id("linkId"));
        Size size = await shrinko.GetSizeAsync();
        Assert.That(size.Width, Is.GreaterThan(0), "Width expected to be greater than 0");
        Assert.That(size.Height, Is.GreaterThan(0), "Height expected to be greater than 0");
    }

    [Test]
    public async Task ShouldHandleNonIntegerPositionAndSize()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.RectanglesPage);

        IWebElement r2 = await Driver.FindElementAsync(By.Id("r2"));
        string left = await r2.GetCssValueAsync("left");
        Assert.That(Math.Round(decimal.Parse(left.Replace("px", ""), System.Globalization.CultureInfo.InvariantCulture), 1), Is.EqualTo(10.9));
        string top = await r2.GetCssValueAsync("top");
        Assert.That(Math.Round(decimal.Parse(top.Replace("px", ""), System.Globalization.CultureInfo.InvariantCulture), 1), Is.EqualTo(10.1));
        Assert.That(await r2.GetLocationAsync(), Is.EqualTo(new Point(11, 10)));
        string width = await r2.GetCssValueAsync("width");
        Assert.That(Math.Round(decimal.Parse(width.Replace("px", ""), System.Globalization.CultureInfo.InvariantCulture), 1), Is.EqualTo(48.7));
        string height = await r2.GetCssValueAsync("height");
        Assert.That(Math.Round(decimal.Parse(height.Replace("px", ""), System.Globalization.CultureInfo.InvariantCulture), 1), Is.EqualTo(49.3));
        Assert.That(await r2.GetSizeAsync(), Is.EqualTo(new Size(49, 49)));
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    public async Task ShouldBeAbleToDetermineTheSizeOfAnElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("username"));
        Size size = await element.GetSizeAsync();

        Assert.That(size.Width, Is.GreaterThan(0));
        Assert.That(size.Height, Is.GreaterThan(0));
    }

    private async Task<Point> GetLocationInViewPort(By locator)
    {
        IWebElement element = await Driver.FindElementAsync(locator);
        return await ((ILocatable)element).Coordinates.GetLocationInViewportAsync();
    }

    private async Task<Point> GetLocationOnPage(By locator)
    {
        IWebElement element = await Driver.FindElementAsync(locator);
        return await ((ILocatable)element).Coordinates.GetLocationInDomAsync();
    }
}
