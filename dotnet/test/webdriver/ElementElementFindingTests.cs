// <copyright file="ElementElementFindingTests.cs" company="Selenium Committers">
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

// TODO(andre.nogueira): Find better name. This class is to distinguish
// finding elements in the driver (whole page), and inside other elements
[TestFixture]
public class ElementElementFindingTests : DriverTestFixture
{
    #region FindElemement Tests

    [Test]
    public async Task ShouldFindElementById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Id("test_id_div"));
        IWebElement child = await parent.FindElementAsync(By.Id("test_id"));
        Assert.That(await child.GetTextAsync(), Is.EqualTo("inside"));
    }

    [Test]
    public async Task ShouldFindElementByLinkText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("div1"));
        IWebElement child = await parent.FindElementAsync(By.PartialLinkText("hello world"));
        Assert.That(await child.GetTextAsync(), Is.EqualTo("hello world"));
    }

    [Test]
    public async Task ShouldFindElementByName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("div1"));
        IWebElement child = await parent.FindElementAsync(By.Name("link1"));
        Assert.That(await child.GetTextAsync(), Is.EqualTo("hello world"));
    }

    [Test]
    public async Task ShouldFindElementByXPath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Id("test_id_div"));
        IWebElement child = await parent.FindElementAsync(By.XPath("p"));
        Assert.That(await child.GetTextAsync(), Is.EqualTo("inside"));
    }

    [Test]
    public async Task ShouldFindElementByClassName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("classes"));
        IWebElement child = await parent.FindElementAsync(By.ClassName("oneother"));
        Assert.That(await child.GetTextAsync(), Is.EqualTo("But not me"));
    }

    [Test]
    public async Task ShouldFindElementByPartialLinkText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("div1"));
        IWebElement child = await parent.FindElementAsync(By.PartialLinkText(" world"));
        Assert.That(await child.GetTextAsync(), Is.EqualTo("hello world"));
    }

    [Test]
    public async Task ShouldFindElementByTagName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Id("test_id_div"));
        IWebElement child = await parent.FindElementAsync(By.TagName("p"));
        Assert.That(await child.GetTextAsync(), Is.EqualTo("inside"));
    }
    #endregion

    #region FindElemements Tests

    [Test]
    public async Task ShouldFindElementsById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("form2"));
        ReadOnlyCollection<IWebElement> children = await parent.FindElementsAsync(By.Id("2"));
        Assert.That(children, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task ShouldFindElementsByLinkText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("div1"));
        ReadOnlyCollection<IWebElement> children = await parent.FindElementsAsync(By.PartialLinkText("hello world"));
        Assert.That(children, Has.Count.EqualTo(2));
        Assert.That(await children[0].GetTextAsync(), Is.EqualTo("hello world"));
        Assert.That(await children[1].GetTextAsync(), Is.EqualTo("hello world"));
    }

    [Test]
    public async Task ShouldFindElementsByName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("form2"));
        ReadOnlyCollection<IWebElement> children = await parent.FindElementsAsync(By.Name("selectomatic"));
        Assert.That(children, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task ShouldFindElementsByXPath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("classes"));
        ReadOnlyCollection<IWebElement> children = await parent.FindElementsAsync(By.XPath("span"));
        Assert.That(children, Has.Count.EqualTo(3));
        Assert.That(await children[0].GetTextAsync(), Is.EqualTo("Find me"));
        Assert.That(await children[1].GetTextAsync(), Is.EqualTo("Also me"));
        Assert.That(await children[2].GetTextAsync(), Is.EqualTo("But not me"));
    }

    [Test]
    public async Task ShouldFindElementsByClassName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("classes"));
        ReadOnlyCollection<IWebElement> children = await parent.FindElementsAsync(By.ClassName("one"));
        Assert.That(children, Has.Count.EqualTo(2));
        Assert.That(await children[0].GetTextAsync(), Is.EqualTo("Find me"));
        Assert.That(await children[1].GetTextAsync(), Is.EqualTo("Also me"));
    }

    [Test]
    public async Task ShouldFindElementsByPartialLinkText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("div1"));
        ReadOnlyCollection<IWebElement> children = await parent.FindElementsAsync(By.PartialLinkText("hello "));
        Assert.That(children, Has.Count.EqualTo(2));
        Assert.That(await children[0].GetTextAsync(), Is.EqualTo("hello world"));
        Assert.That(await children[1].GetTextAsync(), Is.EqualTo("hello world"));
    }

    [Test]
    public async Task ShouldFindElementsByTagName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("classes"));
        ReadOnlyCollection<IWebElement> children = await parent.FindElementsAsync(By.TagName("span"));
        Assert.That(children, Has.Count.EqualTo(3));
        Assert.That(await children[0].GetTextAsync(), Is.EqualTo("Find me"));
        Assert.That(await children[1].GetTextAsync(), Is.EqualTo("Also me"));
        Assert.That(await children[2].GetTextAsync(), Is.EqualTo("But not me"));
    }

    #endregion
}
