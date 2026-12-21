// <copyright file="ElementDomAttributeTests.cs" company="Selenium Committers">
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

// Ported from the Java bindings' ElementDomAttributeTest.
[TestFixture]
public class ElementDomAttributeTests : DriverTestFixture
{
    [Test]
    public async Task ShouldReturnNullWhenGettingTheValueOfAnAttributeThatIsNotListed()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement head = await Driver.FindElementAsync(By.XPath("/html"));
        Assert.That(await head.GetDomAttributeAsync("cheese"), Is.Null);
    }

    [Test]
    public async Task ShouldReturnNullWhenGettingSrcAttributeOfInvalidImgTag()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement img = await Driver.FindElementAsync(By.Id("invalidImgTag"));
        Assert.That(await img.GetDomAttributeAsync("src"), Is.Null);
    }

    [Test]
    public async Task ShouldReturnTheActualValueWhenGettingSrcAttributeOfAValidImgTag()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement img = await Driver.FindElementAsync(By.Id("validImgTag"));
        Assert.That(await img.GetDomAttributeAsync("src"), Is.EqualTo("icon.gif"));
    }

    [Test]
    public async Task ShouldReturnTheActualValueWhenGettingHrefAttributeOfAValidAnchorTag()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement anchor = await Driver.FindElementAsync(By.Id("validAnchorTag"));
        Assert.That(await anchor.GetDomAttributeAsync("href"), Is.EqualTo("icon.gif"));
    }

    [Test]
    public async Task ShouldReturnEmptyAttributeValuesWhenPresentAndTheValueIsActuallyEmpty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement body = await Driver.FindElementAsync(By.XPath("//body"));
        Assert.That(await body.GetDomAttributeAsync("style"), Is.Empty);
    }

    [Test]
    public async Task ShouldReturnTheValueOfTheDisabledAttributeAsNullIfNotSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement inputElement = await Driver.FindElementAsync(By.XPath("//input[@id='working']"));
        Assert.That(await inputElement.GetDomAttributeAsync("disabled"), Is.Null);
        Assert.That(await inputElement.IsEnabledAsync(), Is.True);

        IWebElement pElement = await Driver.FindElementAsync(By.Id("peas"));
        Assert.That(await pElement.GetDomAttributeAsync("disabled"), Is.Null);
        Assert.That(await pElement.IsEnabledAsync(), Is.True);
    }

    [Test]
    public async Task ShouldNotReturnTheValueOfTheIndexAttributeIfItIsMissing()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement multiSelect = await Driver.FindElementAsync(By.Id("multi"));
        ReadOnlyCollection<IWebElement> options = await multiSelect.FindElementsAsync(By.TagName("option"));
        Assert.That(await options[1].GetDomAttributeAsync("index"), Is.Null);
    }

    [Test]
    public async Task ShouldIndicateTheElementsThatAreDisabledAreNotEnabled()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement inputElement = await Driver.FindElementAsync(By.XPath("//input[@id='notWorking']"));
        Assert.That(await inputElement.IsEnabledAsync(), Is.False);

        inputElement = await Driver.FindElementAsync(By.XPath("//input[@id='working']"));
        Assert.That(await inputElement.IsEnabledAsync(), Is.True);
    }

    [Test]
    public async Task ElementsShouldBeDisabledIfTheyAreDisabledUsingRandomDisabledStrings()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(await (await Driver.FindElementAsync(By.Id("disabledTextElement1"))).IsEnabledAsync(), Is.False);
        Assert.That(await (await Driver.FindElementAsync(By.Id("disabledTextElement2"))).IsEnabledAsync(), Is.False);
        Assert.That(await (await Driver.FindElementAsync(By.Id("disabledSubmitElement"))).IsEnabledAsync(), Is.False);
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    public async Task ShouldThrowExceptionIfSendingKeysToElementDisabledUsingRandomDisabledStrings()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement disabledTextElement1 = await Driver.FindElementAsync(By.Id("disabledTextElement1"));
        Assert.That(async () => await disabledTextElement1.SendKeysAsync("foo"), Throws.InstanceOf<InvalidElementStateException>());
        Assert.That(await disabledTextElement1.GetTextAsync(), Is.Empty);

        IWebElement disabledTextElement2 = await Driver.FindElementAsync(By.Id("disabledTextElement2"));
        Assert.That(async () => await disabledTextElement2.SendKeysAsync("bar"), Throws.InstanceOf<InvalidElementStateException>());
        Assert.That(await disabledTextElement2.GetTextAsync(), Is.Empty);
    }

    [Test]
    public async Task ShouldIndicateWhenATextAreaIsDisabled()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement textArea = await Driver.FindElementAsync(By.XPath("//textarea[@id='notWorkingArea']"));
        Assert.That(await textArea.IsEnabledAsync(), Is.False);
    }

    [Test]
    public async Task ShouldIndicateWhenASelectIsDisabled()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement enabled = await Driver.FindElementAsync(By.Name("selectomatic"));
        IWebElement disabled = await Driver.FindElementAsync(By.Name("no-select"));
        Assert.That(await enabled.IsEnabledAsync(), Is.True);
        Assert.That(await disabled.IsEnabledAsync(), Is.False);
    }

    [Test]
    public async Task ShouldReturnTheValueOfSelectedForOptionsOnlyIfTheyAreSelected()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement selectBox = await Driver.FindElementAsync(By.XPath("//select[@name='selectomatic']"));
        ReadOnlyCollection<IWebElement> options = await selectBox.FindElementsAsync(By.TagName("option"));
        IWebElement one = options[0];
        IWebElement two = options[1];
        Assert.That(await one.IsSelectedAsync(), Is.True);
        Assert.That(await two.IsSelectedAsync(), Is.False);
        Assert.That(await one.GetDomAttributeAsync("selected"), Is.EqualTo("true"));
        Assert.That(await two.GetDomAttributeAsync("selected"), Is.Null);
    }

    [Test]
    public async Task ShouldReturnValueOfClassAttributeOfAnElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement heading = await Driver.FindElementAsync(By.XPath("//h1"));
        Assert.That(await heading.GetDomAttributeAsync("class"), Is.EqualTo("header"));
    }

    [Test]
    public async Task ShouldNotReturnTheContentsOfATextAreaAsItsValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(await (await Driver.FindElementAsync(By.Id("withText"))).GetDomAttributeAsync("value"), Is.Null);
    }

    [Test]
    public async Task ShouldNotReturnInnerHtmlProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(await (await Driver.FindElementAsync(By.Id("wrappingtext"))).GetDomAttributeAsync("innerHTML"), Is.Null);
    }

    [Test]
    public async Task ShouldTreatReadonlyAsAValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        string readOnly = await (await Driver.FindElementAsync(By.Name("readonly"))).GetDomAttributeAsync("readonly");
        Assert.That(readOnly, Is.Not.Null);

        string notReadOnly = await (await Driver.FindElementAsync(By.Name("x"))).GetDomAttributeAsync("readonly");
        Assert.That(readOnly, Is.Not.EqualTo(notReadOnly));
    }

    [Test]
    public async Task ShouldNotReturnTextContentProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("hiddenline"));
        Assert.That(await element.GetDomAttributeAsync("textContent"), Is.Null);
    }

    [Test]
    public async Task ShouldGetNumericAttribute()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("withText"));
        Assert.That(await element.GetDomAttributeAsync("rows"), Is.EqualTo("5"));
    }

    [Test]
    public async Task CanReturnATextApproximationOfTheStyleAttribute()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        string style = await (await Driver.FindElementAsync(By.Id("red-item"))).GetDomAttributeAsync("style");
        Assert.That(style, Does.Contain("background-color").IgnoreCase);
    }

    [Test]
    public async Task ShouldCorrectlyReportValueOfColspan()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.Tables);
        IWebElement th1 = await Driver.FindElementAsync(By.Id("th1"));
        IWebElement td2 = await Driver.FindElementAsync(By.Id("td2"));

        Assert.That(await th1.GetDomAttributeAsync("id"), Is.EqualTo("th1"));
        Assert.That(await th1.GetDomAttributeAsync("colspan"), Is.EqualTo("3"));
        Assert.That(await td2.GetDomAttributeAsync("id"), Is.EqualTo("td2"));
        Assert.That(await td2.GetDomAttributeAsync("colspan"), Is.EqualTo("2"));
    }

    [Test]
    public async Task ShouldReturnValueOfOnClickAttribute()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement mouseclickDiv = await Driver.FindElementAsync(By.Id("mouseclick"));
        Assert.That(await mouseclickDiv.GetDomAttributeAsync("onclick"), Is.EqualTo("javascript:displayMessage('mouse click');"));

        IWebElement mousedownDiv = await Driver.FindElementAsync(By.Id("mousedown"));
        Assert.That(await mousedownDiv.GetDomAttributeAsync("onclick"), Is.Null);
    }

    [Test]
    public async Task GetDomAttributeDoesNotReturnAnObjectForSvgProperties()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SvgPage);
        IWebElement svgElement = await Driver.FindElementAsync(By.Id("rotate"));
        Assert.That(await svgElement.GetDomAttributeAsync("transform"), Is.EqualTo("rotate(30)"));
    }

    [Test]
    public async Task CanRetrieveTheCurrentValueOfATextFormFieldWithPresetText()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("inputWithText"));
        Assert.That(await element.GetDomAttributeAsync("value"), Is.EqualTo("Example text"));
        await element.SendKeysAsync("hello@example.com");
        Assert.That(await element.GetDomAttributeAsync("value"), Is.EqualTo("Example text"));
    }

    [Test]
    public async Task ShouldNotReturnTextOfATextArea()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("withText"));
        Assert.That(await element.GetDomAttributeAsync("value"), Is.Null);
    }

    [Test]
    public async Task ShouldReturnNullForNonPresentBooleanAttributes()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.BooleanAttributes);
        Assert.That(await (await Driver.FindElementAsync(By.Id("working"))).GetDomAttributeAsync("required"), Is.Null);
        Assert.That(await (await Driver.FindElementAsync(By.Id("wallace"))).GetDomAttributeAsync("nowrap"), Is.Null);
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "It returns a property")]
    [IgnoreBrowser(Browser.Edge, "Not yet implemented")]
    [IgnoreBrowser(Browser.Firefox, "Not yet implemented")]
    public async Task ShouldReturnEmptyStringForPresentBooleanAttributes()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.BooleanAttributes);
        Assert.That(await (await Driver.FindElementAsync(By.Id("emailRequired"))).GetDomAttributeAsync("required"), Is.Empty);
        Assert.That(await (await Driver.FindElementAsync(By.Id("emptyTextAreaRequired"))).GetDomAttributeAsync("required"), Is.EqualTo("required"));
        Assert.That(await (await Driver.FindElementAsync(By.Id("inputRequired"))).GetDomAttributeAsync("required"), Is.Empty);
        Assert.That(await (await Driver.FindElementAsync(By.Id("textAreaRequired"))).GetDomAttributeAsync("required"), Is.EqualTo("false"));
        Assert.That(await (await Driver.FindElementAsync(By.Id("unwrappable"))).GetDomAttributeAsync("nowrap"), Is.Empty);
    }

    [Test]
    public async Task MultipleAttributeShouldBeNullWhenNotSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        Assert.That(await (await Driver.FindElementAsync(By.Id("selectWithoutMultiple"))).GetDomAttributeAsync("multiple"), Is.Null);
    }

    [Test]
    public async Task MultipleAttributeShouldBeTrueWhenSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        Assert.That(await (await Driver.FindElementAsync(By.Id("selectWithMultipleEqualsMultiple"))).GetDomAttributeAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task MultipleAttributeShouldBeTrueWhenSelectHasMultipleWithValueAsBlank()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        Assert.That(await (await Driver.FindElementAsync(By.Id("selectWithEmptyStringMultiple"))).GetDomAttributeAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task MultipleAttributeShouldBeTrueWhenSelectHasMultipleWithoutAValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        Assert.That(await (await Driver.FindElementAsync(By.Id("selectWithMultipleWithoutValue"))).GetDomAttributeAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task MultipleAttributeShouldBeTrueWhenSelectHasMultipleWithValueAsSomethingElse()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        Assert.That(await (await Driver.FindElementAsync(By.Id("selectWithRandomMultipleValue"))).GetDomAttributeAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task ShouldTreatContenteditableAsEnumeratedButNotBoolean()
    {
        await CheckEnumeratedAttributeAsync("contenteditable", "true", "false", "yes", "no", "", "blabla");
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Not yet implemented")]
    [IgnoreBrowser(Browser.Safari, "Not yet implemented")]
    public async Task ShouldTreatDraggableAsEnumeratedButNotBoolean()
    {
        await CheckEnumeratedAttributeAsync("draggable", "true", "false", "yes", "no", "", "blabla");
    }

    private async Task CheckEnumeratedAttributeAsync(string name, params string[] values)
    {
        foreach (string value in values)
        {
            await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage().WithBody($"<div id=\"attr\" {name}=\"{value}\">")));
            Assert.That(await (await Driver.FindElementAsync(By.Id("attr"))).GetDomAttributeAsync(name), Is.EqualTo(value));
        }

        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage().WithBody($"<div id=\"attr\" {name}>")));
        Assert.That(await (await Driver.FindElementAsync(By.Id("attr"))).GetDomAttributeAsync(name), Is.Empty);

        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage().WithBody("<div id=\"attr\">")));
        Assert.That(await (await Driver.FindElementAsync(By.Id("attr"))).GetDomAttributeAsync(name), Is.Null);
    }
}
