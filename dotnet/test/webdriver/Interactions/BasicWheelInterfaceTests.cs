// <copyright file="BasicWheelInterfaceTests.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Interactions;

namespace OpenQA.Selenium.Tests.Interactions;

[TestFixture]
[IgnoreBrowser(Browser.IE, "IE does not support scrolling")]
public class BasicWheelInterfaceTests : DriverTestFixture
{
    [SetUp]
    public async Task SetupTest()
    {
        if (Driver is IActionExecutor actionExecutor)
        {
            await actionExecutor.ResetInputStateAsync();
        }
        await Driver.SwitchTo().DefaultContentAsync();
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("window.scrollTo(0, 0)");
    }

    [Test]
    public void ShouldSetActiveWheel()
    {
        Actions actionProvider = new Actions(Driver);
        actionProvider.SetActiveWheel("test wheel");

        WheelInputDevice device = actionProvider.GetActiveWheel();

        Assert.That(device.DeviceName, Is.EqualTo("test wheel"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Incorrectly throws out of bounds exception", OnlyOverClassicHttp = true)]
    public async Task ShouldAllowScrollingToAnElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ScrollFrameOutOfViewport);
        IWebElement iframe = await Driver.FindElementAsync(By.TagName("iframe"));

        Assert.That(await IsInViewport(iframe), Is.False);

        await new Actions(Driver).ScrollToElement(iframe).Build().PerformAsync();

        Assert.That(await IsInViewport(iframe), Is.True);
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Incorrectly throws out of bounds exception", OnlyOverClassicHttp = true)]
    public async Task ShouldScrollFromElementByGivenAmount()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ScrollFrameOutOfViewport);
        IWebElement iframe = await Driver.FindElementAsync(By.TagName("iframe"));
        WheelInputDevice.ScrollOrigin scrollOrigin = new WheelInputDevice.ScrollOrigin
        {
            Element = iframe
        };

        await new Actions(Driver).ScrollFromOrigin(scrollOrigin, 0, 200).Build().PerformAsync();

        await Driver.SwitchTo().FrameAsync(iframe);
        IWebElement checkbox = await Driver.FindElementAsync(By.Name("scroll_checkbox"));
        Assert.That(await IsInViewport(checkbox), Is.True);
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Incorrectly throws out of bounds exception", OnlyOverClassicHttp = true)]
    public async Task ShouldAllowScrollingFromElementByGivenAmountWithOffset()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ScrollFrameOutOfViewport);
        IWebElement footer = await Driver.FindElementAsync(By.TagName("footer"));
        var scrollOrigin = new WheelInputDevice.ScrollOrigin
        {
            Element = footer,
            XOffset = 0,
            YOffset = -50
        };

        await new Actions(Driver).ScrollFromOrigin(scrollOrigin, 0, 200).Build().PerformAsync();

        IWebElement iframe = await Driver.FindElementAsync(By.TagName("iframe"));
        await Driver.SwitchTo().FrameAsync(iframe);
        IWebElement checkbox = await Driver.FindElementAsync(By.Name("scroll_checkbox"));
        Assert.That(await IsInViewport(checkbox), Is.True);
    }

    [Test]
    public async Task ShouldNotAllowScrollingWhenElementOriginOutOfViewport()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ScrollFrameOutOfViewport);
        IWebElement footer = await Driver.FindElementAsync(By.TagName("footer"));
        var scrollOrigin = new WheelInputDevice.ScrollOrigin
        {
            Element = footer,
            XOffset = 0,
            YOffset = 50
        };

        Assert.That(async () => await new Actions(Driver).ScrollFromOrigin(scrollOrigin, 0, 200).Build().PerformAsync(),
            Throws.InstanceOf<MoveTargetOutOfBoundsException>());
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Does not work on Mac for some reason")]
    public async Task ShouldAllowScrollingFromViewportByGivenAmount()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ScrollFrameOutOfViewport);
        IWebElement footer = await Driver.FindElementAsync(By.TagName("footer"));
        int deltaY = (await footer.GetLocationAsync()).Y;

        await new Actions(Driver).ScrollByAmount(0, deltaY).Build().PerformAsync();

        Assert.That(await IsInViewport(footer), Is.True);
    }

    [Test]
    public async Task ShouldAllowScrollingFromViewportByGivenAmountFromOrigin()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ScrollFrameInViewport);
        var scrollOrigin = new WheelInputDevice.ScrollOrigin
        {
            Viewport = true,
            XOffset = 10,
            YOffset = 10
        };

        await new Actions(Driver).ScrollFromOrigin(scrollOrigin, 0, 200).Build().PerformAsync();

        IWebElement iframe = await Driver.FindElementAsync(By.TagName("iframe"));
        await Driver.SwitchTo().FrameAsync(iframe);
        IWebElement checkbox = await Driver.FindElementAsync(By.Name("scroll_checkbox"));
        Assert.That(await IsInViewport(checkbox), Is.True);
    }

    [Test]
    public async Task ShouldNotAllowScrollingWhenOriginOffsetIsOutOfViewport()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ScrollFrameInViewport);
        var scrollOrigin = new WheelInputDevice.ScrollOrigin
        {
            Viewport = true,
            XOffset = -10,
            YOffset = -10
        };

        Assert.That(async () => await new Actions(Driver).ScrollFromOrigin(scrollOrigin, 0, 200).Build().PerformAsync(),
            Throws.InstanceOf<MoveTargetOutOfBoundsException>());
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Incorrectly throws out of bounds exception", OnlyOverClassicHttp = true)]
    public async Task ShouldAllowScrollingToADoubleWrappedElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ScrollFrameOutOfViewport);
        IWebElement iframe = await Driver.FindElementAsync(By.TagName("iframe"));

        Assert.That(await IsInViewport(iframe), Is.False);

        var wrappedFrame = new WebElementWrapper(iframe);
        wrappedFrame = new WebElementWrapper(wrappedFrame);

        await new Actions(Driver).ScrollToElement(wrappedFrame).Build().PerformAsync();

        Assert.That(await IsInViewport(iframe), Is.True);
    }

    private async Task<bool> IsInViewport(IWebElement element)
    {
        String script =
            "for(var e=arguments[0],f=e.offsetTop,t=e.offsetLeft,o=e.offsetWidth,n=e.offsetHeight;\n"
            + "e.offsetParent;)f+=(e=e.offsetParent).offsetTop,t+=e.offsetLeft;\n"
            + "return f<window.pageYOffset+window.innerHeight&&t<window.pageXOffset+window.innerWidth&&f+n>\n"
            + "window.pageYOffset&&t+o>window.pageXOffset";
        IJavaScriptExecutor javascriptDriver = this.Driver as IJavaScriptExecutor;

        return (bool)await javascriptDriver.ExecuteScriptAsync(script, element);
    }
}
