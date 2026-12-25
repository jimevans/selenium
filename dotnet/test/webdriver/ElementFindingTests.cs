// <copyright file="ElementFindingTests.cs" company="Selenium Committers">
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
public class ElementFindingTests : DriverTestFixture
{
    // By.id positive

    [Test]
    public async Task ShouldBeAbleToFindASingleElementById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("linkId"));
        Assert.That(await element.GetAttributeAsync("id"), Is.EqualTo("linkId"));
    }

    [Test]
    public async Task ShouldBeAbleToFindASingleElementByNumericId()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("2"));
        Assert.That(await element.GetAttributeAsync("id"), Is.EqualTo("2"));
    }

    [Test]
    public async Task ShouldBeAbleToFindASingleElementByIdWithNonAlphanumericCharacters()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("white space"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("space"));
        IWebElement element2 = await Driver.FindElementAsync(By.Id("css#.chars"));
        Assert.That(await element2.GetTextAsync(), Is.EqualTo("css escapes"));
    }

    [Test]
    public async Task ShouldBeAbleToFindMultipleElementsById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.Id("2"));
        Assert.That(elements, Has.Exactly(8).Items);
    }

    [Test]
    public async Task ShouldBeAbleToFindMultipleElementsByNumericId()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.Id("2"));
        Assert.That(elements, Has.Exactly(8).Items);
    }

    [Test]
    public async Task ShouldBeAbleToFindMultipleElementsByIdWithNonAlphanumericCharacters()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.Id("white space"));
        Assert.That(elements, Has.Exactly(2).Items);
        ReadOnlyCollection<IWebElement> elements2 = await Driver.FindElementsAsync(By.Id("css#.chars"));
        Assert.That(elements2, Has.Exactly(2).Items);
    }

    // By.id negative

    [Test]
    public async Task ShouldNotBeAbleToLocateByIdASingleElementThatDoesNotExist()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementAsync(By.Id("nonExistentButton")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldNotBeAbleToLocateByIdMultipleElementsThatDoNotExist()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.Id("nonExistentButton"));
        Assert.That(elements, Is.Empty);
    }

    [Test]
    public async Task FindingASingleElementByEmptyIdShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementAsync(By.Id("")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task FindingMultipleElementsByEmptyIdShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementsAsync(By.Id("")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task FindingASingleElementByIdWithSpaceShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementAsync(By.Id("nonexistent button")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task FindingMultipleElementsByIdWithSpaceShouldReturnEmptyList()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.Id("nonexistent button"));
        Assert.That(elements, Is.Empty);
    }

    // By.Name positive

    [Test]
    public async Task ShouldBeAbleToFindASingleElementByName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("checky"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("furrfu"));
    }

    [Test]
    public async Task ShouldBeAbleToFindMultipleElementsByName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.Name("checky"));
        Assert.That(elements, Has.Count.GreaterThan(1));
    }

    [Test]
    public async Task ShouldBeAbleToFindAnElementThatDoesNotSupportTheNameProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("div1"));
        Assert.That(await element.GetAttributeAsync("name"), Is.EqualTo("div1"));
    }

    // By.Name negative

    [Test]
    public async Task ShouldNotBeAbleToLocateByNameASingleElementThatDoesNotExist()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementAsync(By.Name("nonExistentButton")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldNotBeAbleToLocateByNameMultipleElementsThatDoNotExist()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.Name("nonExistentButton"));
        Assert.That(elements, Is.Empty);
    }

    [Test]
    public async Task FindingASingleElementByEmptyNameShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementAsync(By.Name("")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task FindingMultipleElementsByEmptyNameShouldReturnEmptyList()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.Name(""));
        Assert.That(elements, Is.Empty);
    }

    [Test]
    public async Task FindingASingleElementByNameWithSpaceShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementAsync(By.Name("nonexistent button")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task FindingMultipleElementsByNameWithSpaceShouldReturnEmptyList()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.Name("nonexistent button"));
        Assert.That(elements, Is.Empty);
    }

    // By.tagName positive

    [Test]
    public async Task ShouldBeAbleToFindASingleElementByTagName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.TagName("input"));
        Assert.That((await element.GetTagNameAsync()).ToLower(), Is.EqualTo("input"));
    }

    [Test]
    public async Task ShouldBeAbleToFindMultipleElementsByTagName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.TagName("input"));
        Assert.That(elements, Has.Count.GreaterThan(1));
    }

    // By.tagName negative

    [Test]
    public async Task ShouldNotBeAbleToLocateByTagNameASingleElementThatDoesNotExist()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementAsync(By.TagName("nonExistentButton")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldNotBeAbleToLocateByTagNameMultipleElementsThatDoNotExist()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.TagName("nonExistentButton"));
        Assert.That(elements, Is.Empty);
    }

    [Test]
    public async Task FindingASingleElementByEmptyTagNameShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementAsync(By.TagName("")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task FindingMultipleElementsByEmptyTagNameShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementsAsync(By.TagName("")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task FindingASingleElementByTagNameWithSpaceShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementAsync(By.TagName("nonexistent button")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task FindingMultipleElementsByTagNameWithSpaceShouldReturnEmptyList()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.TagName("nonexistent button"));
        Assert.That(elements, Is.Empty);
    }

    // By.ClassName positive

    [Test]
    public async Task ShouldBeAbleToFindASingleElementByClass()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.ClassName("extraDiv"));
        Assert.That(await element.GetTextAsync(), Does.StartWith("Another div starts here."));
    }

    [Test]
    public async Task ShouldBeAbleToFindMultipleElementsByClassName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.ClassName("nameC"));
        Assert.That(elements, Has.Count.GreaterThan(1));
    }

    [Test]
    public async Task ShouldFindElementByClassWhenItIsTheFirstNameAmongMany()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.ClassName("nameA"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("An H2 title"));
    }

    [Test]
    public async Task ShouldFindElementByClassWhenItIsTheLastNameAmongMany()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.ClassName("nameC"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("An H2 title"));
    }

    [Test]
    public async Task ShouldFindElementByClassWhenItIsInTheMiddleAmongMany()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.ClassName("nameBnoise"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("An H2 title"));
    }

    [Test]
    public async Task ShouldFindElementByClassWhenItsNameIsSurroundedByWhitespace()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.ClassName("spaceAround"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("Spaced out"));
    }

    [Test]
    public async Task ShouldFindElementsByClassWhenItsNameIsSurroundedByWhitespace()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.ClassName("spaceAround"));
        Assert.That(elements, Has.Exactly(1).Items);
        Assert.That(await elements[0].GetTextAsync(), Is.EqualTo("Spaced out"));
    }

    // By.ClassName negative

    [Test]
    public async Task ShouldNotFindElementByClassWhenTheNameQueriedIsShorterThanCandidateName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await Driver.FindElementAsync(By.ClassName("nameB")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task FindingASingleElementByEmptyClassNameShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await Driver.FindElementAsync(By.ClassName("")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task FindingMultipleElementsByEmptyClassNameShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await Driver.FindElementsAsync(By.ClassName("")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task FindingASingleElementByCompoundClassNameShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await Driver.FindElementAsync(By.ClassName("a b")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task FindingMultipleElementsByCompoundClassNameShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await Driver.FindElementsAsync(By.ClassName("a b")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task FindingASingleElementByAWeirdLookingClassName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        String weird = "cls-!@#$%^&*";
        IWebElement element = await Driver.FindElementAsync(By.ClassName(weird));
        Assert.That(await element.GetAttributeAsync("class"), Is.EqualTo(weird));
    }

    [Test]
    public async Task FindingMultipleElementsByAWeirdLookingClassName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        String weird = "cls-!@#$%^&*";
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.ClassName(weird));
        Assert.That(elements, Has.Count.EqualTo(1));
        Assert.That(await elements[0].GetAttributeAsync("class"), Is.EqualTo(weird));
    }

    // By.XPath positive

    [Test]
    public async Task ShouldBeAbleToFindASingleElementByXPath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.XPath("//h1"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("XHTML Might Be The Future"));
    }

    [Test]
    public async Task ShouldBeAbleToFindMultipleElementsByXPath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.XPath("//div"));
        Assert.That(elements, Has.Count.EqualTo(13));
    }

    [Test]
    public async Task ShouldBeAbleToFindManyElementsRepeatedlyByXPath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        String xpathString = "//node()[contains(@id,'id')]";
        Assert.That(await Driver.FindElementsAsync(By.XPath(xpathString)), Has.Exactly(3).Items);

        xpathString = "//node()[contains(@id,'nope')]";
        Assert.That(await Driver.FindElementsAsync(By.XPath(xpathString)), Is.Empty);
    }

    [Test]
    public async Task ShouldBeAbleToIdentifyElementsByClass()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement header = await Driver.FindElementAsync(By.XPath("//h1[@class='header']"));
        Assert.That(await header.GetTextAsync(), Is.EqualTo("XHTML Might Be The Future"));
    }

    [Test]
    public async Task ShouldBeAbleToFindAnElementByXPathWithMultipleAttributes()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(
            By.XPath("//form[@name='optional']/input[@type='submit' and @value='Click!']"));
        Assert.That((await element.GetTagNameAsync()).ToLower(), Is.EqualTo("input"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("Click!"));
    }

    [Test]
    public async Task FindingALinkByXpathShouldLocateAnElementWithTheGivenText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.XPath("//a[text()='click me']"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("click me"));
    }

    [Test]
    public async Task FindingALinkByXpathUsingContainsKeywordShouldWork()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);
        IWebElement element = await Driver.FindElementAsync(By.XPath("//a[contains(.,'hello world')]"));
        Assert.That(await element.GetTextAsync(), Does.Contain("hello world"));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Driver does not support XML namespaces in XPath")]
    [IgnoreBrowser(Browser.Firefox, "Driver does not support XML namespaces in XPath", OnlyOverClassicHttp = true)]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    public async Task ShouldBeAbleToFindElementByXPathWithNamespace()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SvgPage);
        IWebElement element = await Driver.FindElementAsync(By.XPath("//svg:svg//svg:text"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("Test Chart"));
    }

    // By.XPath negative

    [Test]
    public async Task ShouldThrowAnExceptionWhenThereIsNoLinkToClick()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await Driver.FindElementAsync(By.XPath("//a[@id='Not here']")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldThrowInvalidSelectorExceptionWhenXPathIsSyntacticallyInvalidInDriverFindElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementAsync(By.XPath("this][isnot][valid")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task ShouldThrowInvalidSelectorExceptionWhenXPathIsSyntacticallyInvalidInDriverFindElements()
    {
        if (await TestUtilities.IsIE6(Driver))
        {
            // Ignoring xpath error test in IE6
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementsAsync(By.XPath("this][isnot][valid")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task ShouldThrowInvalidSelectorExceptionWhenXPathIsSyntacticallyInvalidInElementFindElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement body = await Driver.FindElementAsync(By.TagName("body"));
        Assert.That(async () => await body.FindElementAsync(By.XPath("this][isnot][valid")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task ShouldThrowInvalidSelectorExceptionWhenXPathIsSyntacticallyInvalidInElementFindElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement body = await Driver.FindElementAsync(By.TagName("body"));
        Assert.That(async () => await body.FindElementsAsync(By.XPath("this][isnot][valid")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task ShouldThrowInvalidSelectorExceptionWhenXPathReturnsWrongTypeInDriverFindElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementAsync(By.XPath("count(//input)")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task ShouldThrowInvalidSelectorExceptionWhenXPathReturnsWrongTypeInDriverFindElements()
    {
        if (await TestUtilities.IsIE6(Driver))
        {
            // Ignoring xpath error test in IE6
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await Driver.FindElementsAsync(By.XPath("count(//input)")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task ShouldThrowInvalidSelectorExceptionWhenXPathReturnsWrongTypeInElementFindElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement body = await Driver.FindElementAsync(By.TagName("body"));
        Assert.That(async () => await body.FindElementAsync(By.XPath("count(//input)")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task ShouldThrowInvalidSelectorExceptionWhenXPathReturnsWrongTypeInElementFindElements()
    {
        if (await TestUtilities.IsIE6(Driver))
        {
            // Ignoring xpath error test in IE6
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement body = await Driver.FindElementAsync(By.TagName("body"));
        Assert.That(async () => await body.FindElementsAsync(By.XPath("count(//input)")), Throws.InstanceOf<InvalidSelectorException>());
    }

    // By.CssSelector positive

    [Test]
    public async Task ShouldBeAbleToFindASingleElementByCssSelector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("div.content"));
        Assert.That((await element.GetTagNameAsync()).ToLower(), Is.EqualTo("div"));
        Assert.That(await element.GetAttributeAsync("class"), Is.EqualTo("content"));
    }

    [Test]
    public async Task SearchingByCssDoesNotPolluteGlobalNamespaceWithSizzleLibrary()
    {
        // Selenium once found elements by CSS with the Sizzle library, which it left in the page.
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await Driver.FindElementAsync(By.CssSelector("div.content"));

        Assert.That(await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return typeof Sizzle == 'undefined';"), Is.True);
    }

    [Test]
    public async Task SearchingByCssDoesNotOverwriteExistingSizzleDefinition()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("window.Sizzle = 'original sizzle value';");
        await Driver.FindElementAsync(By.CssSelector("div.content"));

        Assert.That(await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return window.Sizzle + '';"), Is.EqualTo("original sizzle value"));
    }

    [Test]
    public async Task ShouldBeAbleToFindMultipleElementsByCssSelector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.CssSelector("p"));
        Assert.That(elements, Has.Count.GreaterThan(1));
    }

    [Test]
    public async Task ShouldBeAbleToFindASingleElementByCompoundCssSelector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("div.extraDiv, div.content"));
        Assert.That((await element.GetTagNameAsync()).ToLower(), Is.EqualTo("div"));
        Assert.That(await element.GetAttributeAsync("class"), Is.EqualTo("content"));
    }

    [Test]
    public async Task ShouldBeAbleToFindMultipleElementsByCompoundCssSelector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.CssSelector("div.extraDiv, div.content"));
        Assert.That(elements, Has.Count.GreaterThan(1));
        Assert.That(await elements[0].GetAttributeAsync("class"), Is.EqualTo("content"));
        Assert.That(await elements[1].GetAttributeAsync("class"), Is.EqualTo("extraDiv"));
    }

    [Test]
    public async Task ShouldBeAbleToFindAnElementByBooleanAttributeUsingCssSelector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("locators_tests/boolean_attribute_selected.html"));
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("option[selected='selected']"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("two"));
    }

    [Test]
    public async Task ShouldBeAbleToFindAnElementByBooleanAttributeUsingShortCssSelector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("locators_tests/boolean_attribute_selected.html"));
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("option[selected]"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("two"));
    }

    [Test]
    public async Task ShouldBeAbleToFindAnElementByBooleanAttributeUsingShortCssSelectorOnHtml4Page()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("locators_tests/boolean_attribute_selected_html4.html"));
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("option[selected]"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("two"));
    }

    // By.CssSelector negative

    [Test]
    public async Task ShouldNotFindElementByCssSelectorWhenThereIsNoSuchElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await Driver.FindElementAsync(By.CssSelector(".there-is-no-such-class")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldNotFindElementsByCssSelectorWhenThereIsNoSuchElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.CssSelector(".there-is-no-such-class"));
        Assert.That(elements, Is.Empty);
    }

    [Test]
    public async Task FindingASingleElementByEmptyCssSelectorShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await Driver.FindElementAsync(By.CssSelector("")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task FindingMultipleElementsByEmptyCssSelectorShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await Driver.FindElementsAsync(By.CssSelector("")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task FindingASingleElementByInvalidCssSelectorShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await Driver.FindElementAsync(By.CssSelector("//a/b/c[@id='1']")), Throws.InstanceOf<InvalidSelectorException>());
    }

    [Test]
    public async Task FindingMultipleElementsByInvalidCssSelectorShouldThrow()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await Driver.FindElementsAsync(By.CssSelector("//a/b/c[@id='1']")), Throws.InstanceOf<InvalidSelectorException>());
    }

    // By.linkText positive

    [Test]
    public async Task ShouldBeAbleToFindALinkByText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement link = await Driver.FindElementAsync(By.LinkText("click me"));
        Assert.That(await link.GetTextAsync(), Is.EqualTo("click me"));
    }

    [Test]
    public async Task ShouldBeAbleToFindMultipleLinksByText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.LinkText("click me"));
        Assert.That(elements, Has.Count.EqualTo(2), "Expected 2 links, got " + elements.Count);
    }

    [Test]
    public async Task ShouldFindElementByLinkTextContainingEqualsSign()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.LinkText("Link=equalssign"));
        Assert.That(await element.GetAttributeAsync("id"), Is.EqualTo("linkWithEqualsSign"));
    }

    [Test]
    public async Task ShouldFindMultipleElementsByLinkTextContainingEqualsSign()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.LinkText("Link=equalssign"));
        Assert.That(elements, Has.Count.EqualTo(1));
        Assert.That(await elements[0].GetAttributeAsync("id"), Is.EqualTo("linkWithEqualsSign"));
    }

    [Test]
    public async Task FindsByLinkTextOnXhtmlPage()
    {
        if (await TestUtilities.IsOldIE(Driver))
        {
            // Old IE doesn't render XHTML pages, don't try loading XHTML pages in it
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("actualXhtmlPage.xhtml"));
        string linkText = "Foo";
        IWebElement element = await Driver.FindElementAsync(By.LinkText(linkText));
        Assert.That(await element.GetTextAsync(), Is.EqualTo(linkText));
    }

    [Test]
    [IgnoreBrowser(Browser.Remote)]
    public async Task LinkWithFormattingTags()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement elem = await Driver.FindElementAsync(By.Id("links"));

        IWebElement res = await elem.FindElementAsync(By.PartialLinkText("link with formatting tags"));
        Assert.That(await res.GetTextAsync(), Is.EqualTo("link with formatting tags"));
    }

    [Test]
    public async Task DriverCanGetLinkByLinkTestIgnoringTrailingWhitespace()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement link = await Driver.FindElementAsync(By.LinkText("link with trailing space"));
        Assert.That(await link.GetAttributeAsync("id"), Is.EqualTo("linkWithTrailingSpace"));
        Assert.That(await link.GetTextAsync(), Is.EqualTo("link with trailing space"));
    }

    // By.linkText negative

    [Test]
    public async Task ShouldNotBeAbleToLocateByLinkTextASingleElementThatDoesNotExist()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await Driver.FindElementAsync(By.LinkText("Not here either")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldNotBeAbleToLocateByLinkTextMultipleElementsThatDoNotExist()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.LinkText("Not here either"));
        Assert.That(elements, Is.Empty);
    }

    // By.partialLinkText positive

    [Test]
    public async Task ShouldBeAbleToFindMultipleElementsByPartialLinkText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.PartialLinkText("ick me"));
        Assert.That(elements, Has.Exactly(2).Items);
    }

    [Test]
    public async Task ShouldBeAbleToFindASingleElementByPartialLinkText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.PartialLinkText("anon"));
        Assert.That(await element.GetTextAsync(), Does.Contain("anon"));
    }

    [Test]
    public async Task ShouldFindElementByPartialLinkTextContainingEqualsSign()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.PartialLinkText("Link="));
        Assert.That(await element.GetAttributeAsync("id"), Is.EqualTo("linkWithEqualsSign"));
    }

    [Test]
    public async Task ShouldFindMultipleElementsByPartialLinkTextContainingEqualsSign()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(By.PartialLinkText("Link="));
        Assert.That(elements, Has.Count.EqualTo(1));
        Assert.That(await elements[0].GetAttributeAsync("id"), Is.EqualTo("linkWithEqualsSign"));
    }

    // Misc tests

    [Test]
    public async Task DriverShouldBeAbleToFindElementsAfterLoadingMoreThanOnePageAtATime()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement link = await Driver.FindElementAsync(By.LinkText("click me"));
        Assert.That(await link.GetTextAsync(), Is.EqualTo("click me"));
    }

    // You don't want to ask why this is here
    [Test]
    public async Task WhenFindingByNameShouldNotReturnById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement element = await Driver.FindElementAsync(By.Name("id-name1"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("name"));

        element = await Driver.FindElementAsync(By.Id("id-name1"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("id"));

        element = await Driver.FindElementAsync(By.Name("id-name2"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("name"));

        element = await Driver.FindElementAsync(By.Id("id-name2"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("id"));
    }

    [Test]
    public async Task ShouldBeAbleToFindAHiddenElementsByName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("hidden"));
        Assert.That(await element.GetAttributeAsync("name"), Is.EqualTo("hidden"));
    }

    [Test]
    public async Task ShouldNotBeAbleToFindAnElementOnABlankPage()
    {
        await Driver.Navigate().GoToUrlAsync("about:blank");
        Assert.That(async () => await Driver.FindElementAsync(By.TagName("a")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true)]
    public void ShouldNotBeAbleToLocateASingleElementOnABlankPage()
    {
        // Note we're on the default start page for the browser at this point.
        Assert.That(async () => await Driver.FindElementAsync(By.Id("nonExistantButton")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task AnElementFoundInADifferentFrameIsStale()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MissedJsReferencePage);
        await Driver.SwitchTo().FrameAsync("inner");
        IWebElement element = await Driver.FindElementAsync(By.Id("oneline"));
        await Driver.SwitchTo().DefaultContentAsync();
        Assert.That(async () => { string foo = await element.GetTextAsync(); }, Throws.InstanceOf<NoSuchElementException>());
    }

    /////////////////////////////////////////////////
    // Tests unique to the .NET bindings
    /////////////////////////////////////////////////
    [Test]
    public async Task ShouldReturnTitleOfPageIfSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Hello WebDriver"));
    }

    [Test]
    public async Task ShouldBeAbleToClickOnLinkIdentifiedByText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await (await Driver.FindElementAsync(By.LinkText("click me"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "We Arrive Here"; }, "Browser title is not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task ShouldBeAbleToClickOnLinkIdentifiedById()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        await (await Driver.FindElementAsync(By.Id("linkId"))).ClickAsync();
        await WaitForAsync(async () => { return await Driver.GetTitleAsync() == "We Arrive Here"; }, "Browser title is not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task ShouldFindAnElementBasedOnId()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("checky"));

        Assert.That(await element.IsSelectedAsync(), Is.False);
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
    public async Task ShouldFindElementsByName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement element = await Driver.FindElementAsync(By.Name("checky"));

        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("furrfu"));
    }

    [Test]
    public async Task ShouldFindElementsByClassWhenItIsTheFirstNameAmongMany()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        IWebElement element = await Driver.FindElementAsync(By.ClassName("nameA"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("An H2 title"));
    }

    [Test]
    public async Task ShouldFindElementsByClassWhenItIsTheLastNameAmongMany()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        IWebElement element = await Driver.FindElementAsync(By.ClassName("nameC"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("An H2 title"));
    }

    [Test]
    public async Task ShouldFindElementsByClassWhenItIsInTheMiddleAmongMany()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        IWebElement element = await Driver.FindElementAsync(By.ClassName("nameBnoise"));
        Assert.That(await element.GetTextAsync(), Is.EqualTo("An H2 title"));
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
        Assert.That(async () => await element.FindElementAsync(By.Name("x")), Throws.InstanceOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldReturnElementsThatDoNotSupportTheNameProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.NestedPage);

        await Driver.FindElementAsync(By.Name("div1"));
        // If this works, we're all good
    }

    [Test]
    public async Task ShouldBeAbleToClickOnLinksWithNoHrefAttribute()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement element = await Driver.FindElementAsync(By.LinkText("No href"));
        await element.ClickAsync();

        // if any exception is thrown, we won't get this far. Sanity check
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Changed"));
    }

    [Test]
    public async Task FindingByTagNameShouldNotIncludeParentElementIfSameTagType()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement parent = await Driver.FindElementAsync(By.Id("my_span"));

        Assert.That(await parent.FindElementsAsync(By.TagName("div")), Has.Count.EqualTo(2));
        Assert.That(await parent.FindElementsAsync(By.TagName("span")), Has.Count.EqualTo(2));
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
    public async Task FindingByXPathShouldNotIncludeParentElementIfSameTagType()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement parent = await Driver.FindElementAsync(By.Id("my_span"));

        Assert.That(await parent.FindElementsAsync(By.TagName("div")), Has.Count.EqualTo(2));
        Assert.That(await parent.FindElementsAsync(By.TagName("span")), Has.Count.EqualTo(2));
    }

    [Test]
    public async Task ShouldBeAbleToInjectXPathEngineIfNeeded()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.AlertsPage);
        await Driver.FindElementAsync(By.XPath("//body"));
        await Driver.FindElementAsync(By.XPath("//h1"));
        await Driver.FindElementAsync(By.XPath("//div"));
        await Driver.FindElementAsync(By.XPath("//p"));
        await Driver.FindElementAsync(By.XPath("//a"));
    }

    [Test]
    public async Task ShouldFindElementByLinkTextContainingDoubleQuote()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement element = await Driver.FindElementAsync(By.LinkText("link with \" (double quote)"));
        Assert.That(await element.GetAttributeAsync("id"), Is.EqualTo("quote"));
    }

    [Test]
    public async Task ShouldFindElementByLinkTextContainingBackslash()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement element = await Driver.FindElementAsync(By.LinkText("link with \\ (backslash)"));
        Assert.That(await element.GetAttributeAsync("id"), Is.EqualTo("backslash"));
    }
}
