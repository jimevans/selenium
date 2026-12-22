// <copyright file="ModernModalTests.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class ModernModalTests : DriverTestFixture
{
    [Test]
    public async Task ButtonOpensModal()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ModernModalPage);
        await (await Driver.FindElementAsync(By.Id("trigger-modal-btn"))).ClickAsync();

        IWebElement modal = await Driver.FindElementAsync(By.Id("modalContent"));
        await WaitForAsync(async () => await modal.IsDisplayedAsync(), "The modal was not shown");
        Assert.That(await modal.IsDisplayedAsync(), Is.True);
    }

    [Test]
    public async Task LinkOpensModal()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ModernModalPage);
        await (await Driver.FindElementAsync(By.Id("trigger-modal-link"))).ClickAsync();

        IWebElement modal = await Driver.FindElementAsync(By.Id("modalContent"));
        await WaitForAsync(async () => await modal.IsDisplayedAsync(), "The modal was not shown");
        Assert.That(await modal.IsDisplayedAsync(), Is.True);
    }

    [Test]
    public async Task CloseModal()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ModernModalPage);
        await (await Driver.FindElementAsync(By.Id("trigger-modal-btn"))).ClickAsync();

        IWebElement modal = await Driver.FindElementAsync(By.Id("modalContent"));
        await WaitForAsync(async () => await modal.IsDisplayedAsync(), "The modal was not shown");

        await (await Driver.FindElementAsync(By.Id("modal-close"))).ClickAsync();
        Assert.That(await modal.IsDisplayedAsync(), Is.False);
    }
}
