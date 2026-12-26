// <copyright file="VendorModuleTests.cs" company="Selenium Committers">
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
using OpenQA.Selenium.BiDi;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Remote;
using WebDriverBiDi;
using WebDriverBiDi.Chromium.BrowsingContext;
using WebDriverBiDi.Chromium.Cdp;
using WebDriverBiDi.Firefox.Debugging;
using WebDriverBiDi.Firefox.Profiler;
using WebDriverBiDi.Firefox.WebExtension;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class VendorModuleTests : BiDiTestFixture
{
    private static readonly string[] chromiumModules = [CdpModule.CdpModuleName, ChromiumBrowsingContextModule.ChromiumBrowsingContextModuleName];

    private static readonly string[] firefoxModules = [DebuggingModule.DebuggingModuleName, FirefoxWebExtensionModule.FirefoxWebExtensionModuleName, ProfilerModule.ProfilerModuleName];

    [Test]
    public async Task ShouldOfferOnlyTheModulesOfChromium([Values("chrome", "MicrosoftEdge")] string browserName)
    {
        RemoteEnd.BrowserName = browserName;
        BiDiDriver connection = BiDiConnection.For(await CreateDriverAsync());

        AssertModules(connection, chromiumModules, firefoxModules);
    }

    [Test]
    public async Task ShouldOfferOnlyTheModulesOfFirefox()
    {
        BiDiDriver connection = BiDiConnection.For(await CreateFirefoxDriverAsync());

        AssertModules(connection, firefoxModules, chromiumModules);
    }

    [Test]
    public async Task ShouldSendChromeDevToolsProtocolCommands()
    {
        RemoteEnd.Answer("goog:cdp.sendCommand", new JsonObject { ["result"] = new JsonObject { ["product"] = "Chrome/159" } });
        CdpModule cdp = BiDiConnection.For(await CreateDriverAsync()).GetModule<CdpModule>(CdpModule.CdpModuleName);

        SendCommandCommandResult version = await cdp.SendCommandAsync(new SendCommandCommandParameters("Browser.getVersion"));

        Assert.That(version.Result["product"], Is.EqualTo("Chrome/159"));
        Assert.That((string)RemoteEnd.BiDiCalls.Single(call => call.Method == "goog:cdp.sendCommand").Parameters["method"], Is.EqualTo("Browser.getVersion"));
    }

    [Test]
    public async Task ShouldReceiveChromeDevToolsProtocolEvents()
    {
        CdpModule cdp = BiDiConnection.For(await CreateDriverAsync()).GetModule<CdpModule>(CdpModule.CdpModuleName);
        TaskCompletionSource<CdpEventReceivedEventArgs> received = new(TaskCreationOptions.RunContinuationsAsynchronously);
        cdp.OnEventReceived.AddObserver(e => { received.TrySetResult(e); });

        await RemoteEnd.SendEventAsync("goog:cdp.Page.frameNavigated", new JsonObject
        {
            ["event"] = "Page.frameNavigated",
            ["params"] = new JsonObject { ["type"] = "Navigation" },
            ["session"] = "session-1",
        });

        CdpEventReceivedEventArgs e = await received.Task.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.That(e.CdpEventName, Is.EqualTo("Page.frameNavigated"));
        Assert.That(e.CdpParameters["type"], Is.EqualTo("Navigation"));
    }

    [Test]
    public async Task ShouldListTheExtensionsOfFirefox()
    {
        RemoteEnd.Answer("webExtension.moz:listExtensions", new JsonObject { ["extensions"] = new JsonArray() });
        FirefoxWebExtensionModule extensions = BiDiConnection.For(await CreateFirefoxDriverAsync()).GetModule<FirefoxWebExtensionModule>(FirefoxWebExtensionModule.FirefoxWebExtensionModuleName);

        ListExtensionsCommandResult installed = await extensions.ListExtensionsAsync();

        Assert.That(installed.Extensions, Is.Empty);
    }

    private static void AssertModules(BiDiDriver connection, string[] offered, string[] missing)
    {
        foreach (string name in offered)
        {
            Assert.That(connection.GetModule<Module>(name).ModuleName, Is.EqualTo(name));
        }

        foreach (string name in missing)
        {
            Assert.That(() => connection.GetModule<Module>(name), Throws.ArgumentException, name);
        }
    }

    private Task<RemoteWebDriver> CreateFirefoxDriverAsync()
    {
        RemoteEnd.BrowserName = "firefox";
        return CreateDriverAsync(new FirefoxOptions());
    }
}
