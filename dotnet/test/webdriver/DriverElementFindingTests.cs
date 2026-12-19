// <copyright file="DriverElementFindingTests.cs" company="Selenium Committers">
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
public class DriverElementFindingTests : DriverTestFixture
{

    #region FindElemement Tests

    [Test]
    public async Task ShouldFindElementById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement e = await Driver.FindElementAsync(By.Id("oneline"));
        Assert.That(await e.GetTextAsync(), Is.EqualTo("A single line of text"));
    }

    [Test]
    public async Task ShouldFindElementByLinkText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement e = await Driver.FindElementAsync(By.LinkText("link with leading space"));
        Assert.That(await e.GetTextAsync(), Is.EqualTo("link with leading space"));
    }

    [Test]
    public async Task ShouldFindElementByName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement e = await Driver.FindElementAsync(By.Name("div1"));
        Assert.That(await e.GetTextAsync(), Is.EqualTo("hello world hello world"));
    }

    [Test]
    public async Task ShouldFindElementByXPath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement e = await Driver.FindElementAsync(By.XPath("/html/body/p[1]"));
        Assert.That(await e.GetTextAsync(), Is.EqualTo("A single line of text"));
    }

    [Test]
    public async Task ShouldFindElementByClassName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement e = await Driver.FindElementAsync(By.ClassName("one"));
        Assert.That(await e.GetTextAsync(), Is.EqualTo("Span with class of one"));
    }

    [Test]
    public async Task ShouldFindElementByPartialLinkText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement e = await Driver.FindElementAsync(By.PartialLinkText("leading space"));
        Assert.That(await e.GetTextAsync(), Is.EqualTo("link with leading space"));
    }

    [Test]
    public async Task ShouldFindElementByTagName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement e = await Driver.FindElementAsync(By.TagName("H1"));
        Assert.That(await e.GetTextAsync(), Is.EqualTo("Heading"));
    }
    #endregion

    //TODO(andre.nogueira): We're not checking the right elements are being returned!
    #region FindElemements Tests

    [Test]
    public async Task ShouldFindElementsById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.Id("test_id"));
        Assert.That(elements, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task ShouldFindElementsByLinkText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.LinkText("hello world"));
        Assert.That(elements, Has.Count.EqualTo(12));
    }

    [Test]
    public async Task ShouldFindElementsByName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.Name("form1"));
        Assert.That(elements, Has.Count.EqualTo(4));
    }

    [Test]
    public async Task ShouldFindElementsByXPath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.XPath("//a"));
        Assert.That(elements, Has.Count.EqualTo(12));
    }

    [Test]
    public async Task ShouldFindElementsByClassName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.ClassName("one"));
        Assert.That(elements, Has.Count.EqualTo(3));
    }

    [Test]
    public async Task ShouldFindElementsByPartialLinkText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.PartialLinkText("world"));
        Assert.That(elements, Has.Count.EqualTo(12));
    }

    [Test]
    public async Task ShouldFindElementsByTagName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.TagName("a"));
        Assert.That(elements, Has.Count.EqualTo(12));
    }
    #endregion
}
