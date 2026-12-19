// <copyright file="PopupWindowFinderTests.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Support.UI;

namespace OpenQA.Selenium.Support.Tests.UI;

[TestFixture]
public class PopupWindowFinderTests : DriverTestFixture
{
    [Test]
    public async Task ShouldFindPopupWindowUsingAction()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        string current = await Driver.GetCurrentWindowHandleAsync();

        PopupWindowFinder finder = new PopupWindowFinder(Driver);
        string newHandle = await finder.InvokeAsync(async () => { await (await Driver.FindElementAsync(By.LinkText("Open new window"))).ClickAsync(); });

        Assert.That(newHandle, Is.Not.Null.And.Not.Empty);
        Assert.That(newHandle, Is.Not.EqualTo(current));

        await Driver.SwitchTo().WindowAsync(newHandle);
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
        await Driver.CloseAsync();

        await Driver.SwitchTo().WindowAsync(current);
    }

    [Test]
    public async Task ShouldFindPopupWindowUsingElementClick()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        string current = await Driver.GetCurrentWindowHandleAsync();

        PopupWindowFinder finder = new PopupWindowFinder(Driver);
        string newHandle = await finder.ClickAsync(await Driver.FindElementAsync(By.LinkText("Open new window")));

        Assert.That(newHandle, Is.Not.Null.And.Not.Empty);
        Assert.That(newHandle, Is.Not.EqualTo(current));

        await Driver.SwitchTo().WindowAsync(newHandle);
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
        await Driver.CloseAsync();

        await Driver.SwitchTo().WindowAsync(current);
    }

    [Test]
    public async Task ShouldFindMultiplePopupWindowsInSuccession()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        string first = await Driver.GetCurrentWindowHandleAsync();

        PopupWindowFinder finder = new PopupWindowFinder(Driver);
        string second = await finder.ClickAsync(await Driver.FindElementAsync(By.Name("windowOne")));
        Assert.That(second, Is.Not.Null.And.Not.Empty);
        Assert.That(second, Is.Not.EqualTo(first));

        finder = new PopupWindowFinder(Driver);
        string third = await finder.ClickAsync(await Driver.FindElementAsync(By.Name("windowTwo")));
        Assert.That(third, Is.Not.Null.And.Not.Empty);
        Assert.That(third, Is.Not.EqualTo(first));
        Assert.That(third, Is.Not.EqualTo(second));

        await Driver.SwitchTo().WindowAsync(second);
        await Driver.CloseAsync();

        await Driver.SwitchTo().WindowAsync(third);
        await Driver.CloseAsync();

        await Driver.SwitchTo().WindowAsync(first);
    }

    [Test]
    public async Task ShouldNotFindPopupWindowWhenNoneExists()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        PopupWindowFinder finder = new PopupWindowFinder(Driver);
        Assert.That(
            async () => await finder.ClickAsync(await Driver.FindElementAsync(By.Id("linkId"))),
            Throws.TypeOf<WebDriverTimeoutException>());
    }
}
