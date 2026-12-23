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

using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class FullPageScreenshotTests : BiDiTestFixture
{
    [SetUp]
    public void AnswerCommands()
    {
        RemoteEnd.Answer("browsingContext.captureScreenshot", new JsonObject { ["data"] = "aW1hZ2U=" });
    }

    [Test]
    public async Task ShouldCaptureTheDocumentForAFullPageScreenshot()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        Screenshot screenshot = await driver.GetFullPageScreenshotAsync();

        Assert.That(screenshot.AsBase64EncodedString, Is.EqualTo("aW1hZ2U="));
        JsonObject parameters = RemoteEnd.BiDiCalls.Single(call => call.Method == "browsingContext.captureScreenshot").Parameters;
        Assert.That((string)parameters["origin"], Is.EqualTo("document"));
    }

    [Test]
    public async Task ShouldUseTheFirefoxEndPointForAFullPageScreenshotWithoutBiDi()
    {
        RemoteEnd.HttpValues["/moz/screenshot/full"] = "aW1hZ2U=";
        RemoteEnd.BrowserName = "firefox";
        RemoteWebDriver driver = await CreateDriverAsync(new FirefoxOptions { UseWebSocketUrl = false });

        Screenshot screenshot = await driver.GetFullPageScreenshotAsync();

        Assert.That(screenshot.AsBase64EncodedString, Is.EqualTo("aW1hZ2U="));
    }

    [Test]
    public async Task ShouldNotTakeAFullPageScreenshotWithoutBiDiOutsideFirefox()
    {
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UseWebSocketUrl = false });

        Assert.That(
            async () => await driver.GetFullPageScreenshotAsync(),
            Throws.TypeOf<WebDriverException>());
    }

    [Test]
    public async Task ShouldUseBiDiForACommandTheBrowserDriverAlsoRegisters()
    {
        // Firefox's driver registers this command with an HTTP end point of its own.
        RemoteWebDriver driver = await CreateDriverAsync();
        driver.RegisterCustomDriverCommand(FirefoxDriver.GetFullPageScreenshotCommand, FirefoxDriver.CustomCommandDefinitions[FirefoxDriver.GetFullPageScreenshotCommand]);

        await driver.ExecuteCustomDriverCommandAsync(FirefoxDriver.GetFullPageScreenshotCommand, new());

        JsonObject parameters = RemoteEnd.BiDiCalls.Single(call => call.Method == "browsingContext.captureScreenshot").Parameters;
        Assert.That((string)parameters["origin"], Is.EqualTo("document"));
        Assert.That(RemoteEnd.HttpCalls.Any(call => call.Path.EndsWith("/moz/screenshot/full")), Is.False);
    }
}
