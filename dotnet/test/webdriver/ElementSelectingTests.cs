// <copyright file="ElementSelectingTests.cs" company="Selenium Committers">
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

[TestFixture]
public class ElementSelectingTests : DriverTestFixture
{
    private const string assertCannotPerformActionFormat_action_element = "Expected exception - should not be able to {0} element {1}";

    [Test]
    public async Task ShouldBeAbleToSelectAnEnabledUnselectedCheckbox()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await AssertCanSelect(await this.EnabledUnselectedCheckbox);
    }

    [Test]
    public async Task ShouldBeAbleToSelectAnEnabledUnselectedRadioButton()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await AssertCanSelect(await this.EnabledUnselectedRadioButton);
    }

    [Test]
    public async Task ShouldNotBeAbleToSelectADisabledCheckbox()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await AssertCannotSelect(await this.DisabledUnselectedCheckbox);
    }

    [Test]
    public async Task ShouldNotBeAbleToSelectADisabledCheckboxDisabledWithRandomString()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await AssertCannotSelect(await this.RandomlyDisabledSelectedCheckbox);
    }

    [Test]
    public async Task ShouldNotBeAbleToSelectADisabledRadioButton()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await AssertCannotSelect(await this.DisabledUnselectedRadioButton);
    }

    [Test]
    public async Task ShouldNotBeAbleToSelectADisabledRadioButtonDisabledWithRandomString()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await AssertCannotSelect(await this.RandomlyDisabledUnselectedRadioButton);
    }

    [Test]
    public async Task SelectingRadioButtonShouldUnselectItsSibling()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement originallySelected = await this.EnabledSelectedRadioButton;
        await AssertSelected(originallySelected);

        IWebElement toSelect = await this.EnabledUnselectedRadioButton;
        await AssertNotSelected(toSelect);

        await toSelect.ClickAsync();
        await AssertNotSelected(originallySelected);
        await AssertSelected(toSelect);
    }

    [Test]
    public async Task ShouldBeAbleToToggleAnEnabledUnselectedCheckbox()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement checkbox = await this.EnabledUnselectedCheckbox;
        await AssertNotSelected(checkbox);

        await checkbox.ClickAsync();
        await AssertSelected(checkbox);

        await checkbox.ClickAsync();
        await AssertNotSelected(checkbox);
    }

    [Test]
    public async Task ShouldBeAbleToToggleAnEnabledSelectedCheckbox()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement checkbox = await this.EnabledSelectedCheckbox;
        await AssertSelected(checkbox);

        await checkbox.ClickAsync();
        await AssertNotSelected(checkbox);

        await checkbox.ClickAsync();
        await AssertSelected(checkbox);
    }

    [Test]
    public async Task ClickingOnASelectedRadioButtonShouldLeaveItSelected()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement button = await this.EnabledSelectedRadioButton;
        Assert.That(await button.IsSelectedAsync(), "Radio button should be selected");

        await button.ClickAsync();

        Assert.That(await button.IsSelectedAsync(), "Radio button should be selected");
    }

    [Test]
    public async Task ShouldBeAbleToToggleEnabledMultiSelectOption()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await AssertCanToggle(await this.SelectedMultipleSelectOption);
    }

    [Test]
    public async Task ShouldBeAbleToToggleSelectableCheckboxByClickingOnIt()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement checkbox = await this.EnabledUnselectedCheckbox;
        await AssertNotSelected(checkbox);

        await checkbox.ClickAsync();
        await AssertSelected(checkbox);

        await checkbox.ClickAsync();
        await AssertNotSelected(checkbox);
    }

    [Test]
    public async Task ShouldBeAbleToSelectSelectableRadioButtonByClickingOnIt()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement radioButton = await this.EnabledUnselectedRadioButton;
        await AssertNotSelected(radioButton);

        await radioButton.ClickAsync();
        await AssertSelected(radioButton);

        await radioButton.ClickAsync();
        await AssertSelected(radioButton);
    }

    [Test]
    public async Task ClickingDisabledSelectedCheckboxShouldBeNoop()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await AssertClickingPreservesCurrentlySelectedStatus(await this.RandomlyDisabledSelectedCheckbox);
    }

    [Test]
    public async Task ClickingDisabledUnselectedCheckboxShouldBeNoop()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await AssertClickingPreservesCurrentlySelectedStatus(await this.DisabledUnselectedCheckbox);
    }

    [Test]
    public async Task ClickingDisabledSelectedRadioButtonShouldBeNoop()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await AssertClickingPreservesCurrentlySelectedStatus(await this.DisabledSelectedRadioButton);
    }

    [Test]
    public async Task ClickingDisabledUnselectedRadioButtonShouldBeNoop()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await AssertClickingPreservesCurrentlySelectedStatus(await this.DisabledUnselectedRadioButton);
    }

    private static async Task AssertNotSelected(IWebElement element)
    {
        await AssertSelected(element, false);
    }

    private static async Task AssertSelected(IWebElement element)
    {
        await AssertSelected(element, true);
    }

    private static async Task AssertSelected(IWebElement element, bool isSelected)
    {
        Assert.That(await element.IsSelectedAsync(), Is.EqualTo(isSelected), string.Format("Expected element {0} to be {1} but was {2}", await Describe(element), SelectedToString(isSelected), SelectedToString(!isSelected)));
    }

    private static async Task AssertCannotSelect(IWebElement element)
    {
        bool previous = await element.IsSelectedAsync();
        await element.ClickAsync();
        Assert.That(await element.IsSelectedAsync(), Is.EqualTo(previous));
    }

    private static async Task AssertCanSelect(IWebElement element)
    {
        await AssertNotSelected(element);

        await element.ClickAsync();
        await AssertSelected(element);
    }

    private static async Task AssertClickingPreservesCurrentlySelectedStatus(IWebElement element)
    {
        bool currentSelectedStatus = await element.IsSelectedAsync();
        try
        {
            await element.ClickAsync();
        }
        catch (InvalidElementStateException)
        {
            // This is expected, as we are clicking disabled elements.
        }

        await AssertSelected(element, currentSelectedStatus);
    }

    private static string SelectedToString(bool isSelected)
    {
        return isSelected ? "[selected]" : "[not selected]";
    }

    private static async Task<string> Describe(IWebElement element)
    {
        return await element.GetAttributeAsync("id");
    }

    private static async Task AssertCanToggle(IWebElement element)
    {
        bool originalState = await element.IsSelectedAsync();

        await AssertSelected(element, originalState);

        await AssertTogglingSwapsSelectedStateFrom(element, originalState);
        await AssertTogglingSwapsSelectedStateFrom(element, !originalState);
    }

    private static async Task AssertTogglingSwapsSelectedStateFrom(IWebElement element, bool originalState)
    {
        await element.ClickAsync();
        bool isNowSelected = await element.IsSelectedAsync();
        Assert.That(originalState, Is.Not.EqualTo(isNowSelected), string.Format("Expected element {0} to have been toggled to {1} but was {2}", await Describe(element), SelectedToString(!originalState), SelectedToString(originalState)));
        await AssertSelected(element, !originalState);
    }

    //TODO: Test disabled multi-selects
    //TODO: Test selecting options

    private Task<IWebElement> EnabledUnselectedCheckbox => Driver.FindElementAsync(By.Id("checky"));

    private Task<IWebElement> EnabledSelectedCheckbox => Driver.FindElementAsync(By.Id("checkedchecky"));

    private Task<IWebElement> DisabledUnselectedCheckbox => Driver.FindElementAsync(By.Id("disabledchecky"));

    private Task<IWebElement> RandomlyDisabledSelectedCheckbox => Driver.FindElementAsync(By.Id("randomly_disabled_checky"));

    private Task<IWebElement> EnabledUnselectedRadioButton => Driver.FindElementAsync(By.Id("peas"));

    private Task<IWebElement> EnabledSelectedRadioButton => Driver.FindElementAsync(By.Id("cheese_and_peas"));

    private Task<IWebElement> DisabledSelectedRadioButton => Driver.FindElementAsync(By.Id("lone_disabled_selected_radio"));

    private Task<IWebElement> DisabledUnselectedRadioButton => Driver.FindElementAsync(By.Id("nothing"));

    private Task<IWebElement> RandomlyDisabledUnselectedRadioButton => Driver.FindElementAsync(By.Id("randomly_disabled_nothing"));

    private Task<IWebElement> SelectedMultipleSelectOption => FindSelectedMultipleSelectOption();

    private Task<IWebElement> NonSelectableElement => Driver.FindElementAsync(By.TagName("div"));

    private async Task<IWebElement> FindSelectedMultipleSelectOption()
    {
        IWebElement select = await Driver.FindElementAsync(By.Name("multi"));
        return (await select.FindElementsAsync(By.TagName("option")))[0];
    }
}
