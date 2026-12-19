// <copyright file="SelectElementHandlingTests.cs" company="Selenium Committers">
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
public class SelectElementHandlingTests : DriverTestFixture
{
    [Test]
    public async Task ShouldBePossibleToDeselectASingleOptionFromASelectWhichAllowsMultipleChoices()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement multiSelect = await Driver.FindElementAsync(By.Id("multi"));
        ReadOnlyCollection<IWebElement> options = await multiSelect.FindElementsAsync(By.TagName("option"));

        IWebElement option = options[0];
        Assert.That(await option.IsSelectedAsync(), Is.True);
        await option.ClickAsync();
        Assert.That(await option.IsSelectedAsync(), Is.False);
        await option.ClickAsync();
        Assert.That(await option.IsSelectedAsync(), Is.True);

        option = options[2];
        Assert.That(await option.IsSelectedAsync(), Is.True);
    }

    [Test]
    public async Task ShouldBeAbleToChangeTheSelectedOptionInASelect()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement selectBox = await Driver.FindElementAsync(By.XPath("//select[@name='selectomatic']"));
        ReadOnlyCollection<IWebElement> options = await selectBox.FindElementsAsync(By.TagName("option"));
        IWebElement one = options[0];
        IWebElement two = options[1];
        Assert.That(await one.IsSelectedAsync(), Is.True);
        Assert.That(await two.IsSelectedAsync(), Is.False);

        await two.ClickAsync();
        Assert.That(await one.IsSelectedAsync(), Is.False);
        Assert.That(await two.IsSelectedAsync(), Is.True);
    }

    [Test]
    public async Task ShouldBeAbleToSelectMoreThanOneOptionFromASelectWhichAllowsMultipleChoices()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        IWebElement multiSelect = await Driver.FindElementAsync(By.Id("multi"));
        ReadOnlyCollection<IWebElement> options = await multiSelect.FindElementsAsync(By.TagName("option"));
        foreach (IWebElement option in options)
        {
            if (!await option.IsSelectedAsync())
            {
                await option.ClickAsync();
            }
        }

        for (int i = 0; i < options.Count; i++)
        {
            IWebElement option = options[i];
            Assert.That(await option.IsSelectedAsync(), Is.True, "Option at index is not selected but should be: " + i.ToString());
        }
    }

    [Test]
    public async Task ShouldSelectFirstOptionByDefaultIfNoneIsSelected()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement selectBox = await Driver.FindElementAsync(By.XPath("//select[@name='select-default']"));
        IList<IWebElement> options = await selectBox.FindElementsAsync(By.TagName("option"));
        IWebElement one = options[0];
        IWebElement two = options[1];
        Assert.That(await one.IsSelectedAsync(), Is.True);
        Assert.That(await two.IsSelectedAsync(), Is.False);

        await two.ClickAsync();
        Assert.That(await one.IsSelectedAsync(), Is.False);
        Assert.That(await two.IsSelectedAsync(), Is.True);
    }

    [Test]
    public async Task CanSelectElementsInOptGroups()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("two-in-group"));
        await element.ClickAsync();
        Assert.That(await element.IsSelectedAsync(), Is.True, "Expected to be selected");
    }

    [Test]
    public async Task CanGetValueFromOptionViaAttributeWhenAttributeDoesntExist()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("select[name='select-default'] option"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo("One"));
        element = await Driver.FindElementAsync(By.Id("blankOption"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo(""));
    }

    [Test]
    public async Task CanGetValueFromOptionViaAttributeWhenAttributeIsEmptyString()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("optionEmptyValueSet"));
        Assert.That(await element.GetAttributeAsync("value"), Is.EqualTo(""));
    }

    [Test]
    public async Task CanSelectFromMultipleSelectWhereValueIsBelowVisibleRange()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement option = (await Driver.FindElementsAsync(By.CssSelector("#selectWithMultipleLongList option")))[4];
        await option.ClickAsync();
        Assert.That(await option.IsSelectedAsync(), Is.True);
    }

    [Test]
    public async Task CannotSetDisabledOption()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("#visibility .disabled"));
        await element.ClickAsync();
        Assert.That(await element.IsSelectedAsync(), Is.False, "Expected to not be selected");
    }

    [Test]
    public async Task CanSetHiddenOption()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("#visibility .hidden"));
        await element.ClickAsync();
        Assert.That(await element.IsSelectedAsync(), Is.True, "Expected to be selected");
    }

    [Test]
    public async Task CanSetInvisibleOption()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("#visibility .invisible"));
        await element.ClickAsync();
        Assert.That(await element.IsSelectedAsync(), Is.True, "Expected to be selected");
    }

    [Test]
    public async Task CanHandleTransparentSelect()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SelectPage);
        IWebElement element = await Driver.FindElementAsync(By.CssSelector("#transparent option"));
        await element.ClickAsync();
        Assert.That(await element.IsSelectedAsync(), Is.True, "Expected to be selected");
    }
}
