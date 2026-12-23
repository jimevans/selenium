// <copyright file="ActionDurationTests.cs" company="Selenium Committers">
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
using OpenQA.Selenium.Interactions;

namespace OpenQA.Selenium.Tests.Interactions;

// Ported from the Java bindings' ActionDurationTest.
[TestFixture]
[IgnoreBrowser(Browser.IE, "IE does not support scrolling")]
public class ActionDurationTests : DriverTestFixture
{
    private static readonly TimeSpan CustomDuration = TimeSpan.FromMilliseconds(1000);

    [SetUp]
    public async Task SetupTest()
    {
        if (Driver is IActionExecutor actionExecutor)
        {
            await actionExecutor.ResetInputStateAsync();
        }

        await Driver.SwitchTo().DefaultContentAsync();
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Incorrectly throws out of bounds exception", OnlyOverClassicHttp = true)]
    public async Task ShouldScrollToElementWithCustomDuration()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ScrollFrameOutOfViewport);
        IWebElement iframe = await Driver.FindElementAsync(By.TagName("iframe"));
        Assert.That(await IsInViewportAsync(iframe), Is.False);

        Stopwatch watch = Stopwatch.StartNew();
        await new Actions(Driver, CustomDuration).ScrollToElement(iframe).Build().PerformAsync();
        Assert.That(watch.Elapsed, Is.GreaterThanOrEqualTo(CustomDuration));

        await WaitForAsync(async () => await IsInViewportAsync(iframe), "The frame did not scroll into view");
    }

    [Test]
    public async Task ShouldScrollFromViewportByGivenAmountWithCustomDuration()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ScrollFrameOutOfViewport);
        IWebElement footer = await Driver.FindElementAsync(By.TagName("footer"));
        int deltaY = (await footer.GetLocationAsync()).Y;

        Stopwatch watch = Stopwatch.StartNew();
        await new Actions(Driver, CustomDuration).ScrollByAmount(0, deltaY).Build().PerformAsync();
        Assert.That(watch.Elapsed, Is.GreaterThanOrEqualTo(CustomDuration));

        await WaitForAsync(async () => await IsInViewportAsync(footer), "The footer did not scroll into view");
    }

    private async Task<bool> IsInViewportAsync(IWebElement element)
    {
        string script =
            "for(var e=arguments[0],f=e.offsetTop,t=e.offsetLeft,o=e.offsetWidth,n=e.offsetHeight;\n"
            + "e.offsetParent;)f+=(e=e.offsetParent).offsetTop,t+=e.offsetLeft;\n"
            + "return f<window.pageYOffset+window.innerHeight&&t<window.pageXOffset+window.innerWidth&&f+n>\n"
            + "window.pageYOffset&&t+o>window.pageXOffset";
        return (bool)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(script, element);
    }

    [Test]
    public void ShouldBeDefaultActionDuration250ms()
    {
        Actions actions = new Actions(Driver);
        Assert.That(actions.ActionDuration, Is.EqualTo(TimeSpan.FromMilliseconds(250)));
    }

    [Test]
    public void ShouldBeCustomDuration110ms()
    {
        Actions actions = new Actions(Driver, TimeSpan.FromMilliseconds(110));
        Assert.That(actions.ActionDuration, Is.EqualTo(TimeSpan.FromMilliseconds(110)));
    }
}
