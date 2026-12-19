// <copyright file="ShadowRootHandlingTests.cs" company="Selenium Committers">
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

[IgnoreBrowser(Browser.IE, "IE does not support Shadow DOM natively")]
[IgnoreBrowser(Browser.Safari, "Safari driver does not support Shadow DOM end points")]
[TestFixture]
public class ShadowRootHandlingTests : DriverTestFixture
{
    [Test]
    public async Task ShouldReturnShadowRoot()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ShadowRootPage);
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("custom-checkbox-element"));
        ISearchContext shadowRoot = await element.GetShadowRootAsync();
        Assert.That(shadowRoot, Is.Not.Null, "Did not find shadow root");
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support finding Shadow DOM elements")]
    public async Task ShouldFindElementUnderShadowRoot()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ShadowRootPage);
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("custom-checkbox-element"));
        ISearchContext shadowRoot = await element.GetShadowRootAsync();
        IWebElement elementInShadow = await shadowRoot.FindElementAsync(By.CssSelector("input"));
        Assert.That(await elementInShadow.GetAttributeAsync("type"), Is.EqualTo("checkbox"), "Did not find element in shadow root");
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "https://issues.chromium.org/issues/375892677")]
    [IgnoreBrowser(Browser.Edge, "https://issues.chromium.org/issues/375892677")]
    public async Task ShouldThrowGettingShadowRootWithElementNotHavingShadowRoot()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ShadowRootPage);
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("#noShadowRoot"));
        Assert.That(async () => await element.GetShadowRootAsync(), Throws.InstanceOf(typeof(NoSuchShadowRootException)));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Firefox does not support finding Shadow DOM elements")]
    public async Task ShouldGetShadowRootReferenceFromJavaScript()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ShadowRootPage);
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("custom-checkbox-element"));
        object shadowRoot = await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return arguments[0].shadowRoot;", element);
        Assert.That(shadowRoot, Is.InstanceOf<ISearchContext>(), "Did not find shadow root");
    }

    [Test]
    public async Task ShouldAllowShadowRootReferenceAsArgumentToJavaScript()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.ShadowRootPage);
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("custom-checkbox-element"));
        ISearchContext shadowRoot = await element.GetShadowRootAsync();
        object elementInShadow = await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return arguments[0].querySelector('input');", shadowRoot);
        Assert.That(elementInShadow, Is.InstanceOf<IWebElement>(), "Did not find shadow root");
    }
}
