// <copyright file="DevToolsSecurityTests.cs" company="Selenium Committers">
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

using OpenQA.Selenium.DevTools;
using CurrentCdpVersion = OpenQA.Selenium.DevTools.V159;

namespace OpenQA.Selenium.Tests.DevTools;

[TestFixture]
public class DevToolsSecurityTests : DevToolsTestFixture
{
    [Test]
    [IgnoreBrowser(Browser.IE, "IE does not support Chrome DevTools Protocol")]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support Chrome DevTools Protocol")]
    [IgnoreBrowser(Browser.Safari, "Safari does not support Chrome DevTools Protocol")]
    public async Task LoadInsecureWebsite()
    {
        var domains = session.GetVersionSpecificDomains<CurrentCdpVersion.DevToolsSessionDomains>();
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("devToolsSecurityTest"));

        // Chrome no longer sends the deprecated securityStateChanged event. Enabling the domain
        // after the page has loaded makes it report the state of that page, and of no other.
        var stateReported = new TaskCompletionSource<CurrentCdpVersion.Security.VisibleSecurityState>(TaskCreationOptions.RunContinuationsAsynchronously);
        domains.Security.VisibleSecurityStateChanged += (sender, e) => stateReported.TrySetResult(e.VisibleSecurityState);
        await domains.Security.Enable();

        Task reported = await Task.WhenAny(stateReported.Task, Task.Delay(TimeSpan.FromSeconds(30)));
        await domains.Security.Disable();

        Assert.That(reported, Is.SameAs(stateReported.Task), "Chrome did not report the security state of the page");
        CurrentCdpVersion.Security.VisibleSecurityState state = await stateReported.Task;
        Assert.That(await Driver.GetPageSourceAsync(), Contains.Substring("Security Test"));
        Assert.That(state.SecurityState, Is.EqualTo(CurrentCdpVersion.Security.SecurityState.Neutral));
        Assert.That(state.SecurityStateIssueIds, Does.Contain("scheme-is-not-cryptographic"));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE does not support Chrome DevTools Protocol")]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support Chrome DevTools Protocol")]
    [IgnoreBrowser(Browser.Safari, "Safari does not support Chrome DevTools Protocol")]
    public async Task LoadSecureWebsite()
    {
        // The test server's certificate is self-signed, and the test drivers accept such
        // certificates, so only a driver that refuses them shows what the DevTools command does.
        IWebDriver strictDriver = await CreateDriverInstanceAsync(configureOptions: options => options.AcceptInsecureCertificates = false);
        try
        {
            using IDevToolsSession strictSession = ((IDevTools)strictDriver).GetDevToolsSession();
            var domains = strictSession.GetVersionSpecificDomains<CurrentCdpVersion.DevToolsSessionDomains>();
            await domains.Security.Enable();

            await domains.Security.SetIgnoreCertificateErrors(new CurrentCdpVersion.Security.SetIgnoreCertificateErrorsCommandSettings()
            {
                Ignore = true
            });

            await strictDriver.Navigate().GoToUrlAsync(Urls.WhereIsSecure("devToolsSecurityTest"));
            Assert.That(await strictDriver.GetUrlAsync(), Does.StartWith("https://"));
            Assert.That(await strictDriver.GetPageSourceAsync(), Contains.Substring("Security Test"));
        }
        finally
        {
            await strictDriver.QuitAsync();
        }
    }
}
