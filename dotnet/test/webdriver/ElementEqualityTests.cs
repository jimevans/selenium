// <copyright file="ElementEqualityTests.cs" company="Selenium Committers">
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

using System.Collections.ObjectModel;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class ElementEqualityTests : DriverTestFixture
{
    [Test]
    public async Task SameElementLookedUpDifferentWaysShouldBeEqual()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        IWebElement body = await Driver.FindElementAsync(By.TagName("body"));
        IWebElement xbody = await Driver.FindElementAsync(By.XPath("//body"));

        Assert.That(xbody, Is.EqualTo(body));
    }

    [Test]
    public async Task DifferentElementsShouldNotBeEqual()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        ReadOnlyCollection<IWebElement> ps = await Driver.FindElementsAsync(By.TagName("p"));

        Assert.That(ps[1], Is.Not.EqualTo(ps[0]));
    }

    [Test]
    public async Task SameElementLookedUpDifferentWaysUsingFindElementShouldHaveSameHashCode()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement body = await Driver.FindElementAsync(By.TagName("body"));
        IWebElement xbody = await Driver.FindElementAsync(By.XPath("//body"));

        Assert.That(xbody.GetHashCode(), Is.EqualTo(body.GetHashCode()));
    }

    [Test]
    public async Task SameElementLookedUpDifferentWaysUsingFindElementsShouldHaveSameHashCode()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        ReadOnlyCollection<IWebElement> body = await Driver.FindElementsAsync(By.TagName("body"));
        ReadOnlyCollection<IWebElement> xbody = await Driver.FindElementsAsync(By.XPath("//body"));

        Assert.That(xbody[0].GetHashCode(), Is.EqualTo(body[0].GetHashCode()));
    }

    [Test]
    public async Task AnElementFoundInViaJsShouldHaveSameId()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MissedJsReferencePage);

        await Driver.SwitchTo().FrameAsync("inner");
        IWebElement first = await Driver.FindElementAsync(By.Id("oneline"));

        IWebElement element = (IWebElement)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return document.getElementById('oneline');");

        Assert.That(element, Is.EqualTo(first));
    }
}
