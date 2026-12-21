// <copyright file="SvgElementTests.cs" company="Selenium Committers">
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
public class SvgElementTests : DriverTestFixture
{
    [Test]
    [IgnoreBrowser(Browser.Firefox, "wontfix: https://bugzilla.mozilla.org/show_bug.cgi?id=1428780", OnlyOverClassicHttp = true)]
    public async Task ShouldClickOnGraphVisualElements()
    {
        if (await TestUtilities.IsOldIE(Driver))
        {
            Assert.Ignore("SVG support only exists in IE9+");
        }

        await Driver.Navigate().GoToUrlAsync(Urls.SvgPage);
        IWebElement svg = await Driver.FindElementAsync(By.CssSelector("svg"));

        ReadOnlyCollection<IWebElement> groupElements = await svg.FindElementsAsync(By.CssSelector("g"));
        Assert.That(groupElements, Has.Count.EqualTo(5));

        await groupElements[1].ClickAsync();
        IWebElement resultElement = await Driver.FindElementAsync(By.Id("result"));
        await WaitForAsync(async () => { return await resultElement.GetTextAsync() == "slice_red"; }, "Element text was not 'slice_red'");
        Assert.That(await resultElement.GetTextAsync(), Is.EqualTo("slice_red"));

        await groupElements[2].ClickAsync();
        resultElement = await Driver.FindElementAsync(By.Id("result"));
        await WaitForAsync(async () => { return await resultElement.GetTextAsync() == "slice_green"; }, "Element text was not 'slice_green'");
        Assert.That(await resultElement.GetTextAsync(), Is.EqualTo("slice_green"));
    }

    [Test]
    public async Task ShouldClickOnGraphTextElements()
    {
        if (await TestUtilities.IsOldIE(Driver))
        {
            Assert.Ignore("SVG support only exists in IE9+");
        }

        await Driver.Navigate().GoToUrlAsync(Urls.SvgPage);
        IWebElement svg = await Driver.FindElementAsync(By.CssSelector("svg"));
        ReadOnlyCollection<IWebElement> textElements = await svg.FindElementsAsync(By.CssSelector("text"));

        IWebElement appleElement = await FindAppleElement(textElements);
        Assert.That(appleElement, Is.Not.Null);

        await appleElement.ClickAsync();
        IWebElement resultElement = await Driver.FindElementAsync(By.Id("result"));
        await WaitForAsync(async () => { return await resultElement.GetTextAsync() == "text_apple"; }, "Element text was not 'text_apple'");
        Assert.That(await resultElement.GetTextAsync(), Is.EqualTo("text_apple"));
    }

    private async Task<IWebElement> FindAppleElement(IEnumerable<IWebElement> textElements)
    {
        foreach (IWebElement currentElement in textElements)
        {
            if ((await currentElement.GetTextAsync()).Contains("Apple"))
            {
                return currentElement;
            }
        }

        return null;
    }
}
