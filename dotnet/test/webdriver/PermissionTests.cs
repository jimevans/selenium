// <copyright file="PermissionTests.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Chromium;
using OpenQA.Selenium.Testing.NUnit.Environment;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class PermissionTests : DriverTestFixture
{
    private const string Geolocation = "geolocation";

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldSetPermissionForTheCurrentPage()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClicksPage);
        IHasPermissions permissions = (IHasPermissions)Driver;

        await permissions.SetPermissionAsync(Geolocation, PermissionState.Denied);
        Assert.That(await QueryPermissionAsync(Geolocation), Is.EqualTo("denied"));

        await permissions.SetPermissionAsync(Geolocation, PermissionState.Granted);
        Assert.That(await QueryPermissionAsync(Geolocation), Is.EqualTo("granted"));

        await permissions.SetPermissionAsync(Geolocation, PermissionState.Prompt);
        Assert.That(await QueryPermissionAsync(Geolocation), Is.EqualTo("prompt"));
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldSetPermissionForAnotherOrigin()
    {
        RequireBiDi();
        string otherPage = Urls.WhereElseIs("clicks.html");
        await Driver.Navigate().GoToUrlAsync(Urls.ClicksPage);

        await ((IHasPermissions)Driver).SetPermissionAsync(Geolocation, PermissionState.Granted, new Uri(otherPage).GetLeftPart(UriPartial.Authority));

        Assert.That(await QueryPermissionAsync(Geolocation), Is.EqualTo("prompt"));
        await Driver.Navigate().GoToUrlAsync(otherPage);
        Assert.That(await QueryPermissionAsync(Geolocation), Is.EqualTo("granted"));
    }

    [Test]
    public async Task ShouldNotSetPermissionForAnotherOriginWithoutBiDi()
    {
        if (!EnvironmentManager.UsesClassicHttp)
        {
            Assert.Ignore("Sessions that use WebDriver BiDi can name an origin");
        }

        await Driver.Navigate().GoToUrlAsync(Urls.ClicksPage);
        Assert.That(
            async () => await ((IHasPermissions)Driver).SetPermissionAsync(Geolocation, PermissionState.Granted, "http://example.com"),
            Throws.TypeOf<WebDriverException>());
    }

    [Test]
    public async Task ShouldNotSetAPermissionTheBrowserDoesNotKnow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ClicksPage);
        Assert.That(
            async () => await ((IHasPermissions)Driver).SetPermissionAsync("no-such-permission", PermissionState.Granted),
            Throws.InstanceOf<WebDriverException>());
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldSetPermissionWithTheObsoleteChromiumMethod()
    {
        if (Driver is not ChromiumDriver chromium)
        {
            Assert.Ignore("Only Chromium drivers have this method");
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.ClicksPage);

#pragma warning disable CS0618 // The method is obsolete; this checks that it still works.
        await chromium.SetPermissionAsync(Geolocation, "Denied");
        Assert.That(await QueryPermissionAsync(Geolocation), Is.EqualTo("denied"));

        Assert.That(async () => await chromium.SetPermissionAsync(Geolocation, "allow"), Throws.ArgumentException);
#pragma warning restore CS0618
        Assert.That(await QueryPermissionAsync(Geolocation), Is.EqualTo("denied"));
    }

    private async Task<object?> QueryPermissionAsync(string name)
    {
        return await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(
            "return navigator.permissions.query({ name: arguments[0] }).then(status => status.state);",
            name);
    }
}
