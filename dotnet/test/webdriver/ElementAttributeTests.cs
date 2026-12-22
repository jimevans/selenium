// <copyright file="ElementAttributeTests.cs" company="Selenium Committers">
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
public class ElementAttributeTests : DriverTestFixture
{
    [Test]
    public async Task ShouldReturnNullWhenGettingTheValueOfAnAttributeThatIsNotListed()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement head = await Driver.FindElementAsync(By.XPath("/html"));
        string attribute = await head.GetAttributeAsync("cheese");
        Assert.That(attribute, Is.Null);
    }

    [Test]
    public async Task ShouldReturnNullWhenGettingSrcAttributeOfInvalidImgTag()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement img = await Driver.FindElementAsync(By.Id("invalidImgTag"));
        string attribute = await img.GetAttributeAsync("src");
        Assert.That(attribute, Is.Null);
    }

    [Test]
    public async Task ShouldReturnAnAbsoluteUrlWhenGettingSrcAttributeOfAValidImgTag()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement img = await Driver.FindElementAsync(By.Id("validImgTag"));
        string attribute = await img.GetAttributeAsync("src");
        Assert.That(attribute, Is.EqualTo(Urls.WhereIs("icon.gif")));
    }

    [Test]
    public async Task ShouldReturnAnAbsoluteUrlWhenGettingHrefAttributeOfAValidAnchorTag()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement img = await Driver.FindElementAsync(By.Id("validAnchorTag"));
        string attribute = await img.GetAttributeAsync("href");
        Assert.That(attribute, Is.EqualTo(Urls.WhereIs("icon.gif")));
    }

    [Test]
    public async Task ShouldReturnEmptyAttributeValuesWhenPresentAndTheValueIsActuallyEmpty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        IWebElement body = await Driver.FindElementAsync(By.XPath("//body"));
        Assert.That(await body.GetAttributeAsync("style"), Is.Empty);
    }

    [Test]
    public async Task ShouldReturnTheValueOfTheDisabledAttributeAsNullIfNotSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement inputElement = await Driver.FindElementAsync(By.XPath("//input[@id='working']"));
        Assert.That(await inputElement.GetAttributeAsync("disabled"), Is.Null);
        Assert.That(await inputElement.IsEnabledAsync(), "Element is not enabled");

        IWebElement pElement = await Driver.FindElementAsync(By.Id("peas"));
        Assert.That(await inputElement.GetAttributeAsync("disabled"), Is.Null);
        Assert.That(await inputElement.IsEnabledAsync(), "Element is not enabled");
    }

    [Test]
    public async Task ShouldReturnTheValueOfTheIndexAttrbuteEvenIfItIsMissing()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement multiSelect = await Driver.FindElementAsync(By.Id("multi"));
        ReadOnlyCollection<IWebElement> options = await multiSelect.FindElementsAsync(By.TagName("option"));
        Assert.That(await options[1].GetAttributeAsync("index"), Is.EqualTo("1"));
    }

    [Test]
    public async Task ShouldIndicateTheElementsThatAreDisabledAreNotEnabled()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement inputElement = await Driver.FindElementAsync(By.XPath("//input[@id='notWorking']"));
        Assert.That(await inputElement.IsEnabledAsync(), Is.False, "Element should be disabled");

        inputElement = await Driver.FindElementAsync(By.XPath("//input[@id='working']"));
        Assert.That(await inputElement.IsEnabledAsync(), Is.True, "Element should be enabled");
    }

    [Test]
    public async Task ElementsShouldBeDisabledIfTheyAreDisabledUsingRandomDisabledStrings()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement disabledTextElement1 = await Driver.FindElementAsync(By.Id("disabledTextElement1"));
        Assert.That(await disabledTextElement1.IsEnabledAsync(), Is.False, "disabledTextElement1 should be disabled");

        IWebElement disabledTextElement2 = await Driver.FindElementAsync(By.Id("disabledTextElement2"));
        Assert.That(await disabledTextElement2.IsEnabledAsync(), Is.False, "disabledTextElement2 should be disabled");

        IWebElement disabledSubmitElement = await Driver.FindElementAsync(By.Id("disabledSubmitElement"));
        Assert.That(await disabledSubmitElement.IsEnabledAsync(), Is.False, "disabledSubmitElement should be disabled");
    }

    [Test]
    public async Task ShouldThrowExceptionIfSendingKeysToElementDisabledUsingRandomDisabledStrings()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement disabledTextElement1 = await Driver.FindElementAsync(By.Id("disabledTextElement1"));

        Assert.That(async () =>
        {
            await disabledTextElement1.SendKeysAsync("foo");
        }, Throws.TypeOf<ElementNotInteractableException>());

        Assert.That(await disabledTextElement1.GetTextAsync(), Is.Empty);

        IWebElement disabledTextElement2 = await Driver.FindElementAsync(By.Id("disabledTextElement2"));

        Assert.That(
            async () => await disabledTextElement2.SendKeysAsync("bar"),
            Throws.TypeOf<ElementNotInteractableException>());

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

        Assert.That(await enabled.IsEnabledAsync(), Is.True, "Expected select element to be enabled");
        Assert.That(await disabled.IsEnabledAsync(), Is.False, "Expected select element to be disabled");
    }

    [Test]
    public async Task ShouldReturnTheValueOfCheckedForACheckboxOnlyIfItIsChecked()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement checkbox = await Driver.FindElementAsync(By.XPath("//input[@id='checky']"));
        Assert.That(await checkbox.GetAttributeAsync("checked"), Is.Null);
        await checkbox.ClickAsync();
        Assert.That(await checkbox.GetAttributeAsync("checked"), Is.EqualTo("true"));
    }

    [Test]
    public async Task ShouldOnlyReturnTheValueOfSelectedForRadioButtonsIfItIsSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement neverSelected = await Driver.FindElementAsync(By.Id("cheese"));
        IWebElement initiallyNotSelected = await Driver.FindElementAsync(By.Id("peas"));
        IWebElement initiallySelected = await Driver.FindElementAsync(By.Id("cheese_and_peas"));

        Assert.That(await neverSelected.GetAttributeAsync("selected"), Is.Null, "false");
        Assert.That(await initiallyNotSelected.GetAttributeAsync("selected"), Is.Null, "false");
        Assert.That(await initiallySelected.GetAttributeAsync("selected"), Is.EqualTo("true"), "true");

        await initiallyNotSelected.ClickAsync();
        Assert.That(await neverSelected.GetAttributeAsync("selected"), Is.Null);
        Assert.That(await initiallyNotSelected.GetAttributeAsync("selected"), Is.EqualTo("true"));
        Assert.That(await initiallySelected.GetAttributeAsync("selected"), Is.Null);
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
        Assert.That(await one.GetAttributeAsync("selected"), Is.EqualTo("true"));
        Assert.That(await two.GetAttributeAsync("selected"), Is.Null);
    }

    [Test]
    public async Task ShouldReturnValueOfClassAttributeOfAnElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        IWebElement heading = await Driver.FindElementAsync(By.XPath("//h1"));
        String className = await heading.GetAttributeAsync("class");

        Assert.That(className, Is.EqualTo("header"));
    }

    [Test]
    public async Task ShouldReturnTheContentsOfATextAreaAsItsValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        String value = await (await Driver.FindElementAsync(By.Id("withText"))).GetAttributeAsync("value");

        Assert.That(value, Is.EqualTo("Example text"));
    }

    [Test]
    public async Task ShouldReturnInnerHtml()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        string html = await (await Driver.FindElementAsync(By.Id("wrappingtext"))).GetAttributeAsync("innerHTML");
        Assert.That(html, Does.Contain("<tbody>"));
    }

    [Test]
    public async Task ShouldTreatReadonlyAsAValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement element = await Driver.FindElementAsync(By.Name("readonly"));
        string readOnlyAttribute = await element.GetAttributeAsync("readonly");

        Assert.That(readOnlyAttribute, Is.Not.Null);

        IWebElement textInput = await Driver.FindElementAsync(By.Name("x"));
        string notReadOnly = await textInput.GetAttributeAsync("readonly");

        Assert.That(notReadOnly, Is.Null);
    }

    [Test]
    public async Task ShouldReturnHiddenTextForTextContentAttribute()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        IWebElement element = await Driver.FindElementAsync(By.Id("hiddenline"));
        string textContent = await element.GetAttributeAsync("textContent");

        Assert.That(textContent, Is.EqualTo("A hidden line of text"));
    }

    [Test]
    public async Task ShouldGetNumericAtribute()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("withText"));
        Assert.That(await element.GetAttributeAsync("rows"), Is.EqualTo("5"));
    }

    [Test]
    public async Task CanReturnATextApproximationOfTheStyleAttribute()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        string style = await (await Driver.FindElementAsync(By.Id("red-item"))).GetAttributeAsync("style");

        Assert.That(style.ToLower(), Does.Contain("background-color"));
    }

    [Test]
    public async Task ShouldCorrectlyReportValueOfColspan()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.Tables);

        IWebElement th1 = await Driver.FindElementAsync(By.Id("th1"));
        IWebElement td2 = await Driver.FindElementAsync(By.Id("td2"));

        Assert.That(await th1.GetAttributeAsync("id"), Is.EqualTo("th1"), "th1 id");
        Assert.That(await th1.GetAttributeAsync("colspan"), Is.EqualTo("3"), "th1 colspan should be 3");

        Assert.That(await td2.GetAttributeAsync("id"), Is.EqualTo("td2"), "td2 id");
        Assert.That(await td2.GetAttributeAsync("colspan"), Is.EqualTo("2"), "td2 colspan should be 2");
    }

    [Test]
    public async Task ShouldTreatContenteditableAsEnumeratedButNotBoolean()
    {
        await CheckEnumeratedAttributeAsync("contenteditable", "true", "false", "yes", "no", "", "blabla");
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "GetAttribute treats draggable as a boolean attribute")]
    [IgnoreBrowser(Browser.Edge, "GetAttribute treats draggable as a boolean attribute")]
    [IgnoreBrowser(Browser.Firefox, "GetAttribute treats draggable as a boolean attribute")]
    [IgnoreBrowser(Browser.IE, "GetAttribute treats draggable as a boolean attribute")]
    [IgnoreBrowser(Browser.Safari, "GetAttribute treats draggable as a boolean attribute")]
    public async Task ShouldTreatDraggableAsEnumeratedButNotBoolean()
    {
        await CheckEnumeratedAttributeAsync("draggable", "true", "false", "yes", "no", "", "blabla");
    }

    // This is a test-case re-creating issue 900.
    [Test]
    public async Task ShouldReturnValueOfOnClickAttribute()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement mouseclickDiv = await Driver.FindElementAsync(By.Id("mouseclick"));

        string onClickValue = await mouseclickDiv.GetAttributeAsync("onclick");
        string expectedOnClickValue = "displayMessage('mouse click');";
        List<string> acceptableOnClickValues = new List<string>();
        acceptableOnClickValues.Add("javascript:" + expectedOnClickValue);
        acceptableOnClickValues.Add("function anonymous()\n{\n" + expectedOnClickValue + "\n}");
        acceptableOnClickValues.Add("function onclick()\n{\n" + expectedOnClickValue + "\n}");
        Assert.That(acceptableOnClickValues, Contains.Item(onClickValue));

        IWebElement mousedownDiv = await Driver.FindElementAsync(By.Id("mousedown"));
        Assert.That(await mousedownDiv.GetAttributeAsync("onclick"), Is.Null);
    }

    [Test]
    public async Task GetAttributeDoesNotReturnAnObjectForSvgProperties()
    {
        if (await TestUtilities.IsOldIE(Driver))
        {
            Assert.Ignore("IE8 and earlier do not support SVG");
        }

        await Driver.Navigate().GoToUrlAsync(Urls.SvgPage);
        IWebElement svgElement = await Driver.FindElementAsync(By.Id("rotate"));
        Assert.That(await svgElement.GetAttributeAsync("transform"), Is.EqualTo("rotate(30)"));
    }

    [Test]
    public async Task CanRetrieveTheCurrentValueOfATextFormField_textInput()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("working"));
        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);
        await element.SendKeysAsync("hello world");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("hello world"));
    }

    [Test]
    public async Task CanRetrieveTheCurrentValueOfATextFormField_emailInput()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("email"));
        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);
        await element.SendKeysAsync("hello world");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("hello world"));
    }

    [Test]
    public async Task CanRetrieveTheCurrentValueOfATextFormField_textArea()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("emptyTextArea"));
        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);
        await element.SendKeysAsync("hello world");
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("hello world"));
    }

    [Test]
    public async Task ShouldReturnNullForNonPresentBooleanAttributes()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.BooleanAttributes);
        IWebElement element1 = await Driver.FindElementAsync(By.Id("working"));
        Assert.That(await element1.GetAttributeAsync("required"), Is.Null);
        IWebElement element2 = await Driver.FindElementAsync(By.Id("wallace"));
        Assert.That(await element2.GetAttributeAsync("nowrap"), Is.Null);
    }

    [Test]
    public async Task ShouldReturnTrueForPresentBooleanAttributes()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.BooleanAttributes);
        IWebElement element1 = await Driver.FindElementAsync(By.Id("emailRequired"));
        Assert.That(await element1.GetAttributeAsync("required"), Is.EqualTo("true"));
        IWebElement element2 = await Driver.FindElementAsync(By.Id("emptyTextAreaRequired"));
        Assert.That(await element2.GetAttributeAsync("required"), Is.EqualTo("true"));
        IWebElement element3 = await Driver.FindElementAsync(By.Id("inputRequired"));
        Assert.That(await element3.GetAttributeAsync("required"), Is.EqualTo("true"));
        IWebElement element4 = await Driver.FindElementAsync(By.Id("textAreaRequired"));
        Assert.That(await element4.GetAttributeAsync("required"), Is.EqualTo("true"));
        IWebElement element5 = await Driver.FindElementAsync(By.Id("unwrappable"));
        Assert.That(await element5.GetAttributeAsync("nowrap"), Is.EqualTo("true"));
    }

    [Test]
    public async Task MultipleAttributeShouldBeNullWhenNotSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("selectWithoutMultiple"));
        Assert.That(await element.GetAttributeAsync("multiple"), Is.Null);
    }

    [Test]
    public async Task MultipleAttributeShouldBeTrueWhenSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("selectWithMultipleEqualsMultiple"));
        Assert.That(await element.GetAttributeAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task MultipleAttributeShouldBeTrueWhenSelectHasMultipleWithValueAsBlank()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("selectWithEmptyStringMultiple"));
        Assert.That(await element.GetAttributeAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task MultipleAttributeShouldBeTrueWhenSelectHasMultipleWithoutAValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("selectWithMultipleWithoutValue"));
        Assert.That(await element.GetAttributeAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task MultipleAttributeShouldBeTrueWhenSelectHasMultipleWithValueAsSomethingElse()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("selectWithRandomMultipleValue"));
        Assert.That(await element.GetAttributeAsync("multiple"), Is.EqualTo("true"));
    }

    [Test]
    public async Task GetAttributeOfUserDefinedProperty()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("userDefinedProperty.html"));
        IWebElement element = await Driver.FindElementAsync(By.Id("d"));
        Assert.That(await element.GetAttributeAsync("dynamicProperty"), Is.EqualTo("sampleValue"));
    }

    [Test]
    public async Task ShouldReturnValueOfClassAttributeOfAnElementAfterSwitchingIFrame()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.IframesPage);
        await Driver.SwitchTo().FrameAsync("iframe1");

        IWebElement wallace = await Driver.FindElementAsync(By.XPath("//div[@id='wallace']"));
        String className = await wallace.GetAttributeAsync("class");
        Assert.That(className, Is.EqualTo("gromit"));
    }

    private async Task CheckEnumeratedAttributeAsync(string name, params string[] values)
    {
        foreach (string value in values)
        {
            await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage().WithBody($"<div id=\"attr\" {name}=\"{value}\">")));
            Assert.That(await (await Driver.FindElementAsync(By.Id("attr"))).GetAttributeAsync(name), Is.EqualTo(value));
        }

        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage().WithBody($"<div id=\"attr\" {name}>")));
        Assert.That(await (await Driver.FindElementAsync(By.Id("attr"))).GetAttributeAsync(name), Is.Empty);

        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage().WithBody("<div id=\"attr\">")));
        Assert.That(await (await Driver.FindElementAsync(By.Id("attr"))).GetAttributeAsync(name), Is.Null);
    }
}
