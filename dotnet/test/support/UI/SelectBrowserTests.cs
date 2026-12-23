// <copyright file="SelectBrowserTests.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Support.UI;

namespace OpenQA.Selenium.Support.Tests.UI;

[TestFixture]
public class SelectBrowserTests : DriverTestFixture
{
    [SetUp]
    public async Task Setup()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
    }

    [Test]
    public async Task ShouldThrowAnExceptionIfTheElementIsNotASelectElement()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("checky"));
        Assert.That(
            async () => await SelectElement.CreateAsync(element),
            Throws.TypeOf<UnexpectedTagNameException>());
    }

    [Test]
    public async Task ShouldIndicateThatASelectCanSupportMultipleOptions()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("multi"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(elementWrapper.IsMultiple, Is.True);
    }

    [Test]
    public async Task ShouldIndicateThatASelectCanSupportMultipleOptionsWithEmptyMultipleAttribute()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(elementWrapper.IsMultiple, Is.True);
    }

    [Test]
    public async Task ShouldIndicateThatASelectCanSupportMultipleOptionsWithTrueMultipleAttribute()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("multi_true"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(elementWrapper.IsMultiple, Is.True);
    }

    [Test]
    public async Task ShouldNotIndicateThatANormalSelectSupportsMulitpleOptions()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("selectomatic"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(elementWrapper.IsMultiple, Is.False);
    }

    [Test]
    public async Task ShouldIndicateThatASelectCanSupportMultipleOptionsWithFalseMultipleAttribute()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("multi_false"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(elementWrapper.IsMultiple, Is.True);
    }

    [Test]
    public async Task ShouldReturnAllOptionsWhenAsked()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("selectomatic"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        IList<IWebElement> returnedOptions = await elementWrapper.GetOptionsAsync();

        Assert.That(returnedOptions, Has.Exactly(4).Items);

        string one = await returnedOptions[0].GetTextAsync();
        Assert.That(one, Is.EqualTo("One"));

        string two = await returnedOptions[1].GetTextAsync();
        Assert.That(two, Is.EqualTo("Two"));

        string three = await returnedOptions[2].GetTextAsync();
        Assert.That(three, Is.EqualTo("Four"));

        string four = await returnedOptions[3].GetTextAsync();
        Assert.That(four, Is.EqualTo("Still learning how to count, apparently"));

    }

    [Test]
    public async Task ShouldReturnOptionWhichIsSelected()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("selectomatic"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);

        IList<IWebElement> returnedOptions = await elementWrapper.GetAllSelectedOptionsAsync();

        Assert.That(returnedOptions, Has.One.Items);

        string one = await returnedOptions[0].GetTextAsync();
        Assert.That(one, Is.EqualTo("One"));
    }

    [Test]
    public async Task ShouldReturnOptionsWhichAreSelected()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("multi"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);

        IList<IWebElement> returnedOptions = await elementWrapper.GetAllSelectedOptionsAsync();

        Assert.That(returnedOptions, Has.Exactly(2).Items);

        string one = await returnedOptions[0].GetTextAsync();
        Assert.That(one, Is.EqualTo("Eggs"));

        string two = await returnedOptions[1].GetTextAsync();
        Assert.That(two, Is.EqualTo("Sausages"));
    }

    [Test]
    public async Task ShouldReturnFirstSelectedOption()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("multi"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);

        IWebElement firstSelected = (await elementWrapper.GetAllSelectedOptionsAsync())[0];

        Assert.That(await firstSelected.GetTextAsync(), Is.EqualTo("Eggs"));
    }

    //[Test]
    // [ExpectedException(typeof(NoSuchElementException))]
    // The .NET bindings do not have a "FirstSelectedOption" property,
    // and no one has asked for it to this point. Given that, this test
    // is not a valid test.
    public async Task ShouldThrowANoSuchElementExceptionIfNothingIsSelected()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);

        Assert.That((await elementWrapper.GetAllSelectedOptionsAsync()).Count, Is.Zero);
    }

    [Test]
    public async Task ShouldAllowOptionsToBeSelectedByVisibleText()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        await elementWrapper.SelectByTextAsync("select_2");
        IWebElement firstSelected = (await elementWrapper.GetAllSelectedOptionsAsync())[0];
        Assert.That(await firstSelected.GetTextAsync(), Is.EqualTo("select_2"));
    }

    [Test]
    public async Task ShouldAllowOptionsToBeSelectedByPartialText()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        await elementWrapper.SelectByTextAsync("4", true);
        IWebElement firstSelected = (await elementWrapper.GetAllSelectedOptionsAsync())[0];
        Assert.That(await firstSelected.GetTextAsync(), Is.EqualTo("select_4"));
    }

    [Test]
    public async Task ShouldThrowExceptionOnSelectByTextExactMatchIfOptionDoesNotExist()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.SelectByTextAsync("4"),
            Throws.TypeOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldNotAllowInvisibleOptionsToBeSelectedByVisibleText()
    {
        // The select itself is invisible, which is refused before its options are looked at.
        IWebElement element = await Driver.FindElementAsync(By.Id("invisi_select"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.SelectByTextAsync("Apples"),
            Throws.InvalidOperationException);
    }

    [Test]
    public async Task ShouldAllowOptionsToBeSelectedByContainsVisibleText()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        await elementWrapper.SelectByTextAsync("select", true);
        IList<IWebElement> selectedOptions = await elementWrapper.GetAllSelectedOptionsAsync();

        Assert.That(await selectedOptions[0].GetTextAsync(), Is.EqualTo("select_1"));
        Assert.That(selectedOptions, Has.Count.EqualTo(4));

        await elementWrapper.DeselectAllAsync();
        Assert.That(
            async () => await elementWrapper.SelectByTextAsync("select_12", true),
            Throws.TypeOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldNotAllowInvisibleSelectElementToBeSelectedByContainsVisibleText()
    {
        IWebElement element = await Driver.FindElementAsync(By.Id("invisi_select"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.SelectByTextAsync("Apples", true),
            Throws.InvalidOperationException);
    }

    [Test]
    public async Task ShouldNotAllowInvisibleOptionsToBeSelectedByContainsVisibleText()
    {
        IWebElement element = await Driver.FindElementAsync(By.Id("invisible_multi_select"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        foreach (string option in new[] { "Apples", "Pears", "Oranges", "Lemons" })
        {
            Assert.That(
                async () => await elementWrapper.SelectByTextAsync(option, true),
                Throws.TypeOf<NoSuchElementException>(),
                option);
        }
    }

    [Test]
    public async Task ShouldThrowExceptionOnSelectByVisibleTextIfOptionHidden()
    {
        IWebElement element = await Driver.FindElementAsync(By.Id("invisible_multi_select"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        foreach (string option in new[] { "Apples", "Pears", "Oranges", "Lemons" })
        {
            Assert.That(
                async () => await elementWrapper.SelectByTextAsync(option),
                Throws.TypeOf<NoSuchElementException>(),
                option);
        }
    }

    [Test]
    public async Task ShouldThrowExceptionOnSelectByVisibleTextIfOptionDoesNotExist()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.SelectByTextAsync("not there"),
            Throws.TypeOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldThrowExceptionOnSelectByVisibleTextIfOptionDisabled()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("single_disabled"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.SelectByTextAsync("Disabled"),
            Throws.TypeOf<InvalidOperationException>());
    }

    [Test]
    public async Task ShouldAllowOptionsToBeSelectedByIndex()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        await elementWrapper.SelectByIndexAsync(1);
        IWebElement firstSelected = (await elementWrapper.GetAllSelectedOptionsAsync())[0];
        Assert.That(await firstSelected.GetTextAsync(), Is.EqualTo("select_2"));
    }

    [Test]
    public async Task ShouldThrowExceptionOnSelectByIndexIfOptionDoesNotExist()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.SelectByIndexAsync(10),
            Throws.TypeOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldThrowExceptionOnSelectByIndexIfOptionDisabled()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("single_disabled"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.SelectByIndexAsync(1),
            Throws.InvalidOperationException);
    }

    [Test]
    public async Task ShouldAllowOptionsToBeSelectedByReturnedValue()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        await elementWrapper.SelectByValueAsync("select_2");
        IWebElement firstSelected = (await elementWrapper.GetAllSelectedOptionsAsync())[0];
        Assert.That(await firstSelected.GetTextAsync(), Is.EqualTo("select_2"));
    }

    [Test]
    public async Task ShouldThrowExceptionOnSelectByReturnedValueIfOptionDoesNotExist()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.SelectByValueAsync("not there"),
            Throws.TypeOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldThrowExceptionOnSelectByReturnedValueIfOptionDisabled()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("single_disabled"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.SelectByValueAsync("disabled"),
            Throws.InvalidOperationException);
    }

    [Test]
    public async Task ShouldAllowUserToDeselectAllWhenSelectSupportsMultipleSelections()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("multi"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        await elementWrapper.DeselectAllAsync();
        IList<IWebElement> returnedOptions = await elementWrapper.GetAllSelectedOptionsAsync();

        Assert.That(returnedOptions, Is.Empty);
    }

    [Test]
    public async Task ShouldNotAllowUserToDeselectAllWhenSelectDoesNotSupportMultipleSelections()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("selectomatic"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.DeselectAllAsync(),
            Throws.InvalidOperationException);
    }

    [Test]
    public async Task ShouldAllowUserToDeselectOptionsByVisibleText()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("multi"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        await elementWrapper.DeselectByTextAsync("Eggs");
        IList<IWebElement> returnedOptions = await elementWrapper.GetAllSelectedOptionsAsync();

        Assert.That(returnedOptions.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task ShouldNotAllowUserToDeselectOptionsByInvisibleText()
    {
        // The invisible select allows one selection only, which is refused before its options are looked at.
        IWebElement element = await Driver.FindElementAsync(By.Id("invisi_select"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.DeselectByTextAsync("Apples"),
            Throws.InvalidOperationException);
    }

    [Test]
    public async Task ShouldAllowUserToDeselectOptionsByContainsVisibleText()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("multi"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        await elementWrapper.DeselectByTextAsync("Egg", true);
        IList<IWebElement> returnedOptions = await elementWrapper.GetAllSelectedOptionsAsync();

        Assert.That(returnedOptions, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task ShouldNotAllowUserDeselectOptionsByContainsText()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("multi"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.DeselectByTextAsync("Eggs_", true),
            Throws.TypeOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldNotAllowUserDeselectOptionsByContainsInvisibleText()
    {
        IWebElement element = await Driver.FindElementAsync(By.Id("invisible_multi_select"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.DeselectByTextAsync("Apples", true),
            Throws.TypeOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldAllowOptionsToBeSelectedFromTheSelectElementThatIsNarrowerThanOptions()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("narrow"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        await elementWrapper.SelectByIndexAsync(1);
        IList<IWebElement> returnedOptions = await elementWrapper.GetAllSelectedOptionsAsync();

        Assert.That(returnedOptions, Has.Count.EqualTo(1));
        Assert.That(await returnedOptions[0].GetDomPropertyAsync("value"), Is.EqualTo("savourine"));
    }

    [Test]
    public async Task ShouldAllowOptionsToBeDeselectedByIndex()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("multi"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        await elementWrapper.DeselectByIndexAsync(0);
        IList<IWebElement> returnedOptions = await elementWrapper.GetAllSelectedOptionsAsync();

        Assert.That(returnedOptions.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task ShouldAllowOptionsToBeDeselectedByReturnedValue()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("multi"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        await elementWrapper.DeselectByValueAsync("eggs");
        IList<IWebElement> returnedOptions = await elementWrapper.GetAllSelectedOptionsAsync();

        Assert.That(returnedOptions.Count, Is.EqualTo(1));
    }

    [Test]
    public async Task ShouldThrowExceptionOnDeselectByReturnedValueIfOptionDoesNotExist()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.DeselectByValueAsync("not there"),
            Throws.TypeOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldThrowExceptionOnDeselectByTextIfOptionDoesNotExist()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.DeselectByTextAsync("not there"),
            Throws.TypeOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldThrowExceptionOnDeselectByContainsTextIfOptionDoesNotExist()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.DeselectByTextAsync("not there", true),
            Throws.TypeOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldThrowExceptionOnDeselectByIndexIfOptionDoesNotExist()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.DeselectByIndexAsync(10),
            Throws.TypeOf<NoSuchElementException>());
    }

    [Test]
    public async Task ShouldNotAllowUserToDeselectByTextWhenSelectDoesNotSupportMultipleSelections()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("selectomatic"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.DeselectByTextAsync("Four"),
            Throws.InvalidOperationException);
    }

    [Test]
    public async Task ShouldNotAllowUserToDeselectByContainsTextDoesNotSupportMultipleSelections()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("selectomatic"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.DeselectByTextAsync("Four", true),
            Throws.InvalidOperationException);
    }

    [Test]
    public async Task ShouldNotAllowUserToDeselectByValueWhenSelectDoesNotSupportMultipleSelections()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("selectomatic"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.DeselectByValueAsync("two"),
            Throws.InvalidOperationException);
    }

    [Test]
    public async Task ShouldNotAllowUserToDeselectByIndexWhenSelectDoesNotSupportMultipleSelections()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("selectomatic"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        Assert.That(
            async () => await elementWrapper.DeselectByIndexAsync(0),
            Throws.InvalidOperationException);
    }

    [Test]
    public async Task MultipleSelectShouldBePossibleIfMultipleAttributeEmpty()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_empty_multiple"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        await elementWrapper.SelectByIndexAsync(1);
        await elementWrapper.SelectByIndexAsync(2);

        List<string?> pickedIds = new List<string?>();
        foreach (IWebElement option in await elementWrapper.GetAllSelectedOptionsAsync())
        {
            pickedIds.Add(await option.GetDomAttributeAsync("id"));
        }

        Assert.That(pickedIds, Is.EqualTo(new[] { "multi_2", "multi_3" }));

        await elementWrapper.DeselectAllAsync();
        Assert.That(await elementWrapper.GetAllSelectedOptionsAsync(), Is.Empty);
    }

    [Test]
    public async Task SelectByVisibleTextShouldNormalizeSpaces()
    {
        IWebElement element = await Driver.FindElementAsync(By.Name("select_with_spaces"));
        SelectElement elementWrapper = await SelectElement.CreateAsync(element);
        IList<IWebElement> options = await elementWrapper.GetOptionsAsync();

        string one = await options[0].GetTextAsync();
        await elementWrapper.SelectByTextAsync(one);
        Assert.That(await (await elementWrapper.GetSelectedOptionAsync()).GetTextAsync(), Is.EqualTo(one));

        string two = await options[1].GetTextAsync();
        await elementWrapper.SelectByTextAsync(two);
        Assert.That(await (await elementWrapper.GetSelectedOptionAsync()).GetTextAsync(), Is.EqualTo(two));

        string four = await options[2].GetTextAsync();
        await elementWrapper.SelectByTextAsync(four.Trim());
        Assert.That(await (await elementWrapper.GetSelectedOptionAsync()).GetTextAsync(), Is.EqualTo(four));

        string longOptionText = await options[3].GetTextAsync();
        await elementWrapper.SelectByTextAsync(longOptionText.Trim());
        Assert.That(await (await elementWrapper.GetSelectedOptionAsync()).GetTextAsync(), Is.EqualTo(longOptionText));
    }
}
