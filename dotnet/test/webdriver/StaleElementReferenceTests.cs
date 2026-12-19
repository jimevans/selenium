// <copyright file="StaleElementReferenceTests.cs" company="Selenium Committers">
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

using System.Drawing;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class StaleElementReferenceTests : DriverTestFixture
{
    [Test]
    public async Task OldPage()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement elem = await Driver.FindElementAsync(By.Id("links"));
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await elem.ClickAsync(), Throws.InstanceOf<StaleElementReferenceException>());
    }

    [Test]
    public async Task ShouldNotCrashWhenCallingGetSizeOnAnObsoleteElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement elem = await Driver.FindElementAsync(By.Id("links"));
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => { Size elementSize = await elem.GetSizeAsync(); }, Throws.InstanceOf<StaleElementReferenceException>());
    }

    [Test]
    public async Task ShouldNotCrashWhenQueryingTheAttributeOfAStaleElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement heading = await Driver.FindElementAsync(By.XPath("//h1"));
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(async () => { string className = await heading.GetAttributeAsync("class"); }, Throws.InstanceOf<StaleElementReferenceException>());
    }

    [Test]
    public async Task RemovingAnElementDynamicallyFromTheDomShouldCauseAStaleRefException()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement toBeDeleted = await Driver.FindElementAsync(By.Id("deleted"));
        Assert.That(await toBeDeleted.IsDisplayedAsync(), Is.True);

        await (await Driver.FindElementAsync(By.Id("delete"))).ClickAsync();

        Assert.That(async () =>
        {
            await WaitForAsync(async () =>
            {
                try
                {
                    string tagName = await toBeDeleted.GetTagNameAsync();
                    return false;
                }
                catch (StaleElementReferenceException)
                {
                    return true;
                }
            }, "Element did not become stale.");
        }, Throws.Nothing, "Element should be stale at this point");
    }
}
