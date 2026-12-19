// <copyright file="SvgDocumentTests.cs" company="Selenium Committers">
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
public class SvgDocumentTests : DriverTestFixture
{
    [Test]
    [IgnoreBrowser(Browser.IE, "IE driver in Edge does not support clicking on SVG element")]
    public async Task ClickOnSvgElement()
    {
        if (await TestUtilities.IsOldIE(Driver))
        {
            Assert.Ignore("SVG support only exists in IE9+");
        }

        await Driver.Navigate().GoToUrlAsync(Urls.SvgTestPage);
        IWebElement rect = await Driver.FindElementAsync(By.Id("rect"));

        Assert.That(await rect.GetAttributeAsync("fill"), Is.EqualTo("blue"));
        await rect.ClickAsync();
        Assert.That(await rect.GetAttributeAsync("fill"), Is.EqualTo("green"));
    }

    [Test]
    public async Task ExecuteScriptInSvgDocument()
    {
        if (await TestUtilities.IsOldIE(Driver))
        {
            Assert.Ignore("SVG support only exists in IE9+");
        }

        await Driver.Navigate().GoToUrlAsync(Urls.SvgTestPage);
        IWebElement rect = await Driver.FindElementAsync(By.Id("rect"));

        Assert.That(await rect.GetAttributeAsync("fill"), Is.EqualTo("blue"));
        await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("document.getElementById('rect').setAttribute('fill', 'yellow');");
        Assert.That(await rect.GetAttributeAsync("fill"), Is.EqualTo("yellow"));
    }
}
