// <copyright file="ChildrenFindingTests.cs" company="Selenium Committers">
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
public class ChildrenFindingTests : DriverTestFixture
{
    [Test]
    public async Task FindElementByXPath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("form2"));
        IWebElement child = await element.FindElementAsync(By.XPath("select"));
        Assert.That(await child.GetAttributeAsync("id"), Is.EqualTo("2"));
    }

    [Test]
    public async Task FindingElementsOnElementByXPathShouldFindTopLevelElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement parent = await Driver.FindElementAsync(By.Id("multiline"));
        ReadOnlyCollection<IWebElement> allParaElements = await Driver.FindElementsAsync(By.XPath("//p"));
        ReadOnlyCollection<IWebElement> children = await parent.FindElementsAsync(By.XPath("//p"));
        Assert.That(children, Has.Exactly(allParaElements.Count).Items);
    }

    [Test]
    public async Task FindingDotSlashElementsOnElementByXPathShouldFindNotTopLevelElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement parent = await Driver.FindElementAsync(By.Id("multiline"));

        ReadOnlyCollection<IWebElement> children = await parent.FindElementsAsync(By.XPath("./p"));
        Assert.That(children, Has.One.Items);
        Assert.That(await children[0].GetTextAsync(), Is.EqualTo("A div containing"));
    }

    [Test]
    public async Task FindElementByXPathWhenNoMatch()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("form2"));

        Assert.That(
            async () => await element.FindElementAsync(By.XPath("select/x")),
            Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task FindElementsByXPath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("form2"));

        ReadOnlyCollection<IWebElement> children = await element.FindElementsAsync(By.XPath("select/option"));
        Assert.That(children, Has.Exactly(8).Items);
        Assert.That(await children[0].GetTextAsync(), Is.EqualTo("One"));
        Assert.That(await children[1].GetTextAsync(), Is.EqualTo("Two"));
    }

    [Test]
    public async Task FindElementsByXPathWhenNoMatch()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("form2"));
        ReadOnlyCollection<IWebElement> children = await element.FindElementsAsync(By.XPath("select/x"));
        Assert.That(children, Is.Empty);
    }

    [Test]
    public async Task FindElementByName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("form2"));
        IWebElement child = await element.FindElementAsync(By.Name("selectomatic"));
        Assert.That(await child.GetAttributeAsync("id"), Is.EqualTo("2"));
    }

    [Test]
    public async Task FindElementsByName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("form2"));

        ReadOnlyCollection<IWebElement> children = await element.FindElementsAsync(By.Name("selectomatic"));
        Assert.That(children, Has.Exactly(2).Items);
    }

    [Test]
    public async Task FindElementById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("form2"));

        IWebElement child = await element.FindElementAsync(By.Id("2"));
        Assert.That(await child.GetAttributeAsync("name"), Is.EqualTo("selectomatic"));
    }

    [Test]
    public async Task FindElementByIdWhenMultipleMatchesExist()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("test_id_div"));

        IWebElement child = await element.FindElementAsync(By.Id("test_id"));
        Assert.That(await child.GetTextAsync(), Is.EqualTo("inside"));
    }

    [Test]
    public async Task FindElementByIdWhenIdContainsNonAlphanumericCharacters()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("test_special_chars"));

        IWebElement childWithSpaces = await element.FindElementAsync(By.Id("white space"));
        Assert.That(await childWithSpaces.GetTextAsync(), Does.Contain("space"));
        IWebElement childWithCssChars = await element.FindElementAsync(By.Id("css#.chars"));
        Assert.That(await childWithCssChars.GetTextAsync(), Is.EqualTo("css escapes"));
    }

    [Test]
    public async Task FindElementByIdWhenNoMatchInContext()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("test_id_div"));

        Assert.That(
            async () => await element.FindElementAsync(By.Id("test_id_out")),
            Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task FindElementsById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("form2"));
        ReadOnlyCollection<IWebElement> children = await element.FindElementsAsync(By.Id("2"));
        Assert.That(children, Has.Exactly(2).Items);
    }

    [Test]
    public async Task FindElementsByIdWithNonAlphanumericCharacters()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("test_special_chars"));
        ReadOnlyCollection<IWebElement> children = await element.FindElementsAsync(By.Id("white space"));
        Assert.That(children, Has.One.Items);
        ReadOnlyCollection<IWebElement> children2 = await element.FindElementsAsync(By.Id("css#.chars"));
        Assert.That(children2, Has.One.Items);
    }

    [Test]
    public async Task FindElementByLinkText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("div1"));

        IWebElement child = await element.FindElementAsync(By.LinkText("hello world"));
        Assert.That(await child.GetAttributeAsync("name"), Is.EqualTo("link1"));
    }

    [Test]
    public async Task FindElementsByLinkText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("div1"));
        ReadOnlyCollection<IWebElement> elements = await element.FindElementsAsync(By.LinkText("hello world"));

        Assert.That(elements, Has.Exactly(2).Items);
        Assert.That(await elements[0].GetAttributeAsync("name"), Is.EqualTo("link1"));
        Assert.That(await elements[1].GetAttributeAsync("name"), Is.EqualTo("link2"));
    }

    [Test]
    public async Task ShouldFindChildElementsById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Id("test_id_div"));

        IWebElement element = await parent.FindElementAsync(By.Id("test_id"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("inside"));
    }

    [Test]
    public async Task ShouldNotReturnRootElementWhenFindingChildrenById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Id("test_id"));

        Assert.That(await parent.FindElementsAsync(By.Id("test_id")), Is.Empty);
        Assert.That(
            async () => await parent.FindElementAsync(By.Id("test_id")),
            Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldFindChildElementsByClassName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("classes"));

        IWebElement element = await parent.FindElementAsync(By.ClassName("one"));

        Assert.That(await element.GetTextAsync(), Is.EqualTo("Find me"));
    }

    [Test]
    public async Task ShouldFindChildrenByClassName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("classes"));

        ReadOnlyCollection<IWebElement> elements = await parent.FindElementsAsync(By.ClassName("one"));

        Assert.That(elements, Has.Exactly(2).Items);
    }

    [Test]
    public async Task ShouldFindChildElementsByTagName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("div1"));

        IWebElement element = await parent.FindElementAsync(By.TagName("a"));

        Assert.That(await element.GetAttributeAsync("name"), Is.EqualTo("link1"));
    }

    [Test]
    public async Task ShouldFindChildrenByTagName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("div1"));

        ReadOnlyCollection<IWebElement> elements = await parent.FindElementsAsync(By.TagName("a"));

        Assert.That(elements, Has.Exactly(2).Items);
    }

    [Test]
    public async Task ShouldBeAbleToFindAnElementByCssSelector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("form2"));

        IWebElement element = await parent.FindElementAsync(By.CssSelector("*[name=\"selectomatic\"]"));

        Assert.That(await element.GetAttributeAsync("id"), Is.EqualTo("2"));
    }

    [Test]
    public async Task ShouldBeAbleToFindAnElementByCss3Selector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("form2"));

        IWebElement element = await parent.FindElementAsync(By.CssSelector("*[name^=\"selecto\"]"));

        Assert.That(await element.GetAttributeAsync("id"), Is.EqualTo("2"));
    }

    [Test]
    public async Task ShouldBeAbleToFindElementsByCssSelector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement parent = await Driver.FindElementAsync(By.Name("form2"));

        ReadOnlyCollection<IWebElement> elements = await parent.FindElementsAsync(By.CssSelector("*[name=\"selectomatic\"]"));

        Assert.That(elements, Has.Exactly(2).Items);
    }

    [Test]
    public async Task ShouldBeAbleToFindChildrenOfANode()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectableItemsPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.XPath("/html/head"));
        IWebElement head = elements[0];

        ReadOnlyCollection<IWebElement> importedScripts = await head.FindElementsAsync(By.TagName("script"));
        Assert.That(importedScripts, Has.Exactly(3).Items);
    }

    [Test]
    public async Task ReturnAnEmptyListWhenThereAreNoChildrenOfANode()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement table = await Driver.FindElementAsync(By.Id("table"));

        ReadOnlyCollection<IWebElement> rows = await table.FindElementsAsync(By.TagName("tr"));
        Assert.That(rows, Is.Empty);
    }

    [Test]
    public async Task ShouldFindGrandChildren()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement form = await Driver.FindElementAsync(By.Id("nested_form"));
        await form.FindElementAsync(By.Name("x"));
    }

    [Test]
    public async Task ShouldNotFindElementOutSideTree()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("login"));
        Assert.That(
            async () => await element.FindElementAsync(By.Name("x")),
            Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task FindingByTagNameShouldNotIncludeParentElementIfSameTagType()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement parent = await Driver.FindElementAsync(By.Id("my_span"));

        Assert.That(await parent.FindElementsAsync(By.TagName("div")), Has.Exactly(2).Items);
        Assert.That(await parent.FindElementsAsync(By.TagName("span")), Has.Exactly(2).Items);
    }

    [Test]
    public async Task FindingByCssShouldNotIncludeParentElementIfSameTagType()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement parent = await Driver.FindElementAsync(By.CssSelector("div#parent"));
        IWebElement child = await parent.FindElementAsync(By.CssSelector("div"));

        Assert.That(await child.GetAttributeAsync("id"), Is.EqualTo("child"));
    }

    [Test]
    public async Task FindMultipleElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement elem = await Driver.FindElementAsync(By.Id("links"));

        ReadOnlyCollection<IWebElement> elements = await elem.FindElementsAsync(By.PartialLinkText("link"));
        Assert.That(elements, Is.Not.Null);
        Assert.That(elements, Has.Exactly(6).Items);
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Safari does not trim")]
    public async Task LinkWithLeadingSpaces()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement elem = await Driver.FindElementAsync(By.Id("links"));

        IWebElement res = await elem.FindElementAsync(By.PartialLinkText("link with leading space"));
        Assert.That(await res.GetTextAsync(), Is.EqualTo("link with leading space"));
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Safari does not trim")]
    public async Task LinkWithTrailingSpace()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement elem = await Driver.FindElementAsync(By.Id("links"));

        IWebElement res = await elem.FindElementAsync(By.PartialLinkText("link with trailing space"));
        Assert.That(await res.GetTextAsync(), Is.EqualTo("link with trailing space"));
    }

    [Test]
    public async Task ElementCanGetLinkByLinkTestIgnoringTrailingWhitespace()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement elem = await Driver.FindElementAsync(By.Id("links"));

        IWebElement link = await elem.FindElementAsync(By.LinkText("link with trailing space"));
        Assert.That(await link.GetAttributeAsync("id"), Is.EqualTo("linkWithTrailingSpace"));
    }
}
