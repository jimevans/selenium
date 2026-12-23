// <copyright file="FullPageScreenshotTests.cs" company="Selenium Committers">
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

using System.Globalization;
using OpenQA.Selenium.Testing.NUnit.Environment;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class FullPageScreenshotTests : DriverTestFixture
{
    [Test]
    public async Task ShouldCaptureTheWholePage()
    {
        RequireFullPageScreenshots();
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IJavaScriptExecutor executor = (IJavaScriptExecutor)Driver;
        await executor.ExecuteScriptAsync("document.body.style.height = '3000px';");
        double pageHeight = Convert.ToDouble(await executor.ExecuteScriptAsync("return document.documentElement.scrollHeight * window.devicePixelRatio;"), CultureInfo.InvariantCulture);
        double viewportHeight = Convert.ToDouble(await executor.ExecuteScriptAsync("return window.innerHeight * window.devicePixelRatio;"), CultureInfo.InvariantCulture);

        Screenshot screenshot = await ((ITakesFullPageScreenshot)Driver).GetFullPageScreenshotAsync();

        PngImage image = PngImage.FromBytes(screenshot.AsByteArray);
        Assert.That(pageHeight, Is.GreaterThan(viewportHeight), "the page must be taller than the window for this test to mean anything");
        Assert.That(image.Height, Is.EqualTo(pageHeight).Within(1));
    }

    [Test]
    public async Task ShouldMatchTheViewportScreenshotWhenThePageFits()
    {
        RequireFullPageScreenshots();
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("document.body.innerHTML = '<p>Short</p>';");

        PngImage page = PngImage.FromBytes((await ((ITakesFullPageScreenshot)Driver).GetFullPageScreenshotAsync()).AsByteArray);
        PngImage viewport = PngImage.FromBytes((await ((ITakesScreenshot)Driver).GetScreenshotAsync()).AsByteArray);

        Assert.That(page.Height, Is.LessThanOrEqualTo(viewport.Height));
        Assert.That(page.Width, Is.LessThanOrEqualTo(viewport.Width));
    }

    [Test]
    public async Task ShouldNotCaptureTheWholePageWithoutBiDiOutsideFirefox()
    {
        if (CanTakeFullPageScreenshots)
        {
            Assert.Ignore("Firefox, and sessions that use WebDriver BiDi, capture the whole page");
        }

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(
            async () => await ((ITakesFullPageScreenshot)Driver).GetFullPageScreenshotAsync(),
            Throws.TypeOf<WebDriverException>());
    }

    // Firefox's driver has an end point for these screenshots; other browsers need BiDi.
    private static bool CanTakeFullPageScreenshots
    {
        get { return !EnvironmentManager.UsesClassicHttp || EnvironmentManager.Instance.Browser == Browser.Firefox; }
    }

    private static void RequireFullPageScreenshots()
    {
        if (!CanTakeFullPageScreenshots)
        {
            Assert.Ignore("Only Firefox takes full-page screenshots without WebDriver BiDi");
        }
    }
}
