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

using OpenQA.Selenium.BiDi;
using WebDriverBiDi.Chromium.Cdp;
using WebDriverBiDi.Firefox.Profiler;
using WebDriverBiDi.Firefox.WebExtension;
using WebDriverBiDi.Session;

namespace OpenQA.Selenium.Tests;

[TestFixture]
[IgnoreBrowser(Browser.IE, "IE does not support WebDriver BiDi")]
[IgnoreBrowser(Browser.Safari, "Safari does not support WebDriver BiDi")]
public class VendorModuleTests : DriverTestFixture
{
    [SetUp]
    public void RequireConnection()
    {
        RequireBiDi();
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support the Chrome DevTools Protocol")]
    public async Task ShouldUseTheChromeDevToolsProtocol()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        CdpModule cdp = BiDiConnection.For(Driver).GetModule<CdpModule>(CdpModule.CdpModuleName);
        GetSessionCommandResult session = await cdp.GetSessionAsync(new GetSessionCommandParameters(await Driver.GetCurrentWindowHandleAsync()));

        SendCommandCommandParameters evaluate = new("Runtime.evaluate") { SessionId = session.SessionId };
        evaluate.CdpParameters["expression"] = "document.title";
        evaluate.CdpParameters["returnByValue"] = true;
        SendCommandCommandResult title = await cdp.SendCommandAsync(evaluate);

        Assert.That(((IReadOnlyDictionary<string, object>)title.Result["result"])["value"], Is.EqualTo("Hello WebDriver"));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support the Chrome DevTools Protocol")]
    public async Task ShouldReceiveChromeDevToolsProtocolEvents()
    {
        const string EventName = "goog:cdp.Page.frameNavigated";
        CdpModule cdp = BiDiConnection.For(Driver).GetModule<CdpModule>(CdpModule.CdpModuleName);
        TaskCompletionSource<string> received = new(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var observer = cdp.OnEventReceived.AddObserver(e => { received.TrySetResult(e.CdpEventName); });
        SessionModule session = BiDiConnection.For(Driver).Session;
        SubscribeCommandResult subscription = await session.SubscribeAsync(new SubscribeCommandParameters(EventName));
        try
        {
            await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

            Assert.That(await received.Task.WaitAsync(TimeSpan.FromSeconds(30)), Is.EqualTo("Page.frameNavigated"));
        }
        finally
        {
            await session.UnsubscribeAsync(new UnsubscribeByIdsCommandParameters(subscription.SubscriptionId));
        }
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    [IgnoreBrowser(Browser.Chrome, "Only Firefox can list extensions")]
    [IgnoreBrowser(Browser.Edge, "Only Firefox can list extensions")]
    public async Task ShouldListAnInstalledExtension()
    {
        FirefoxWebExtensionModule extensions = BiDiConnection.For(Driver).GetModule<FirefoxWebExtensionModule>(FirefoxWebExtensionModule.FirefoxWebExtensionModuleName);
        WebExtension extension = await ((WebDriver)Driver).InstallWebExtensionAsync(TestExtension.GetPath(TestExtension.Name + ".xpi"));

        ListExtensionsCommandResult installed = await extensions.ListExtensionsAsync();

        Assert.That(installed.Extensions.Select(item => item.ExtensionId), Does.Contain(extension.Id));
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Only Firefox has this profiler")]
    [IgnoreBrowser(Browser.Edge, "Only Firefox has this profiler")]
    public async Task ShouldReachTheFirefoxProfiler()
    {
        ProfilerModule profiler = BiDiConnection.For(Driver).GetModule<ProfilerModule>(ProfilerModule.ProfilerModuleName);

        Assert.That((await profiler.IsActiveAsync()).IsActive, Is.False);
    }
}
