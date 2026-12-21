// <copyright file="ElementPropertyTests.cs" company="Selenium Committers">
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
public class ElementPropertyTests : DriverTestFixture
{
    [Test]
    [IgnoreBrowser(Browser.Remote)]
    public async Task ShouldReturnNullWhenGettingTheValueOfAPropertyThatIsNotListed()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement head = await Driver.FindElementAsync(By.XPath("/html"));
        string attribute = await head.GetDomPropertyAsync("cheese");
        Assert.That(attribute, Is.Null);
    }

    [Test]
    [IgnoreBrowser(Browser.Remote)]
    public async Task CanRetrieveTheCurrentValueOfAProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("working"));

        Assert.That(await element.GetDomPropertyAsync("value"), Is.Empty);
        await element.SendKeysAsync("hello world");
        Assert.That(await element.GetDomPropertyAsync("value"), Is.EqualTo("hello world"));
    }

    // The tests below are ported from the Java bindings' ElementDomPropertyTest.
    [Test]
    public async Task ShouldReturnNullWhenGettingTheValueOfAPropertyThatDoesNotExist()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement head = await Driver.FindElementAsync(By.XPath("/html"));
        Assert.That(await head.GetDomPropertyAsync("cheese"), Is.Null);
    }

    [Test]
    public async Task ShouldReturnAnAbsoluteUrlWhenGettingSrcPropertyOfAValidImgTag()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement img = await Driver.FindElementAsync(By.Id("validImgTag"));
        Assert.That(await img.GetDomPropertyAsync("src"), Is.EqualTo(Urls.WhereIs("icon.gif")));
    }

    [Test]
    public async Task ShouldReturnAnAbsoluteUrlWhenGettingHrefPropertyOfAValidAnchorTag()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement anchor = await Driver.FindElementAsync(By.Id("validAnchorTag"));
        Assert.That(await anchor.GetDomPropertyAsync("href"), Is.EqualTo(Urls.WhereIs("icon.gif")));
    }

    [Test]
    public async Task ShouldReturnTheValueOfTheIndexPropertyEvenIfTheAttributeIsMissing()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement multiSelect = await Driver.FindElementAsync(By.Id("multi"));
        ReadOnlyCollection<IWebElement> options = await multiSelect.FindElementsAsync(By.TagName("option"));
        Assert.That(await options[1].GetDomPropertyAsync("index"), Is.EqualTo("1"));
    }

    [Test]
    public async Task ShouldReturnTheValueOfCheckedForACheckboxOnlyIfItIsChecked()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement checkbox = await Driver.FindElementAsync(By.XPath("//input[@id='checky']"));
        Assert.That(await checkbox.GetDomPropertyAsync("checked"), Is.EqualTo("false"));
        await checkbox.ClickAsync();
        Assert.That(await checkbox.GetDomPropertyAsync("checked"), Is.EqualTo("true"));
    }

    [Test]
    public async Task ShouldReturnTheValueOfSelectedPropertyForOptionsOnlyIfTheyAreSelected()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement selectBox = await Driver.FindElementAsync(By.XPath("//select[@name='selectomatic']"));
        ReadOnlyCollection<IWebElement> options = await selectBox.FindElementsAsync(By.TagName("option"));
        IWebElement one = options[0];
        IWebElement two = options[1];
        Assert.That(await one.IsSelectedAsync(), Is.True);
        Assert.That(await two.IsSelectedAsync(), Is.False);
        Assert.That(await one.GetDomPropertyAsync("selected"), Is.EqualTo("true"));
        Assert.That(await two.GetDomPropertyAsync("selected"), Is.EqualTo("false"));
        Assert.That(await selectBox.GetDomPropertyAsync("selectedIndex"), Is.EqualTo("0"));
    }

    [Test]
    public async Task ShouldGetClassPropertiesOfAnElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement heading = await Driver.FindElementAsync(By.CssSelector(".nameA"));
        Assert.That(await heading.GetDomPropertyAsync("class"), Is.Null);
        Assert.That(await heading.GetDomPropertyAsync("className"), Is.EqualTo("nameA nameBnoise   nameC"));
        Assert.That(await heading.GetDomPropertyAsync("classList"), Is.EqualTo("[nameA, nameBnoise, nameC]"));
    }

    [Test]
    public async Task ShouldReturnTheContentsOfATextAreaAsItsValueProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement withText = await Driver.FindElementAsync(By.Id("withText"));
        Assert.That(await withText.GetDomPropertyAsync("value"), Is.EqualTo("Example text"));
    }

    [Test]
    public async Task ShouldReturnInnerHtmlProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement wrapping = await Driver.FindElementAsync(By.Id("wrappingtext"));
        Assert.That(await wrapping.GetDomPropertyAsync("innerHTML"), Does.Contain("<tbody>"));
    }

    [Test]
    public async Task ShouldReturnHiddenTextForTextContentProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("hiddenline"));
        Assert.That(await element.GetDomPropertyAsync("textContent"), Is.EqualTo("A hidden line of text"));
    }

    [Test]
    public async Task ShouldGetNumericProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("withText"));
        Assert.That(await element.GetDomPropertyAsync("rows"), Is.EqualTo("5"));
    }

    [Test]
    public async Task CanReturnATextApproximationOfTheStyleProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("red-item"));
        Assert.That(await element.GetDomPropertyAsync("style"), Does.Contain("background-color").IgnoreCase);
    }

    [Test]
    public async Task PropertyNamesAreCaseSensitive()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.Tables);
        IWebElement th1 = await Driver.FindElementAsync(By.Id("th1"));
        Assert.That(await th1.GetDomPropertyAsync("colspan"), Is.Null);
        Assert.That(await th1.GetDomPropertyAsync("COLSPAN"), Is.Null);
        Assert.That(await th1.GetDomPropertyAsync("colSpan"), Is.EqualTo("3"));
    }

    [Test]
    public async Task CanRetrieveTheCurrentValueOfATextFormField_textInput()
    {
        await CheckCurrentValueAsync("working", "hello world");
    }

    [Test]
    public async Task CanRetrieveTheCurrentValueOfATextFormField_emailInput()
    {
        await CheckCurrentValueAsync("email", "hello@example.com");
    }

    [Test]
    public async Task CanRetrieveTheCurrentValueOfATextFormField_textArea()
    {
        await CheckCurrentValueAsync("emptyTextArea", "hello world");
    }

    [Test]
    public async Task MultiplePropertyShouldBeTrueWhenSelectHasMultipleWithValueAsBlank()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        Assert.That(await (await Driver.FindElementAsync(By.Id("selectWithEmptyStringMultiple"))).GetDomPropertyAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task MultiplePropertyShouldBeTrueWhenSelectHasMultipleWithoutAValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        Assert.That(await (await Driver.FindElementAsync(By.Id("selectWithMultipleWithoutValue"))).GetDomPropertyAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task MultiplePropertyShouldBeTrueWhenSelectHasMultipleWithValueAsSomethingElse()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        Assert.That(await (await Driver.FindElementAsync(By.Id("selectWithRandomMultipleValue"))).GetDomPropertyAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task GetValueOfUserDefinedProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("userDefinedProperty.html"));
        IWebElement element = await Driver.FindElementAsync(By.Id("d"));
        Assert.That(await element.GetDomPropertyAsync("dynamicProperty"), Is.EqualTo("sampleValue"));
    }

    private async Task CheckCurrentValueAsync(string id, string text)
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id(id));
        Assert.That(await element.GetDomPropertyAsync("value"), Is.Empty);
        await element.SendKeysAsync(text);
        await WaitForAsync(async () => await element.GetDomPropertyAsync("value") == text, $"The value did not become '{text}'");
    }
}
