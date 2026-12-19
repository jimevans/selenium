// <copyright file="MiscTests.cs" company="Selenium Committers">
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
public class MiscTests : DriverTestFixture
{
    [Test]
    public async Task ShouldReturnTitleOfPageIfSet()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("XHTML Test Page"));

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("Hello WebDriver"));
    }

    [Test]
    public async Task ShouldReportTheCurrentUrlCorrectly()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.MacbethPage);
        Assert.That(await Driver.GetUrlAsync(), Is.EqualTo(Urls.MacbethPage));

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        Assert.That(await Driver.GetUrlAsync(), Is.EqualTo(Urls.SimpleTestPage));

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        Assert.That(await Driver.GetUrlAsync(), Is.EqualTo(Urls.JavascriptPage));
    }

    [Test]
    public async Task ShouldReturnTagName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement selectBox = await Driver.FindElementAsync(By.Id("cheese"));
        Assert.That((await selectBox.GetTagNameAsync()).ToLower(), Is.EqualTo("input"));
    }

    [Test]
    public async Task ShouldReturnTheSourceOfAPage()
    {
        string pageSource;
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);
        pageSource = (await Driver.GetPageSourceAsync()).ToLower();

        Assert.That(pageSource, Does.StartWith("<html"));
        Assert.That(pageSource, Does.EndWith("</html>"));
        Assert.That(pageSource, Does.Contain("an inline element"));
        Assert.That(pageSource, Does.Contain("<p id="));
        Assert.That(pageSource, Does.Contain("lotsofspaces"));
        Assert.That(pageSource, Does.Contain("with document.write and with document.write again"));
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "returns XML content formatted for display as HTML document")]
    [IgnoreBrowser(Browser.Edge, "returns XML content formatted for display as HTML document")]
    [IgnoreBrowser(Browser.Safari, "returns XML content formatted for display as HTML document")]
    [IgnoreBrowser(Browser.IE, "returns XML content formatted for display as HTML document")]
    public async Task ShouldBeAbleToGetTheSourceOfAnXmlDocument()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleXmlDocument);
        string source = (await Driver.GetPageSourceAsync()).ToLower();
        source = System.Text.RegularExpressions.Regex.Replace(source, "\\s", string.Empty);
        Assert.That(source, Is.EqualTo("<xml><foo><bar>baz</bar></foo></xml>"));
    }

    // Test is ignored for all browsers, but is kept here in the source code for
    // ease of comparison to Java test suite.
    //[Test]
    //[IgnoreBrowser(Browser.All, "issue 2282")]
    //public void StimulatesStrangeOnloadInteractionInFirefox()
    //{
    //    driver.Url = documentWrite;

    //    // If this command succeeds, then all is well.
    //    driver.FindElement(By.XPath("//body"));

    //    driver.Url = simpleTestPage;
    //    driver.FindElement(By.Id("links"));
    //}

    [Test]
    public async Task ClickingShouldNotTrampleWOrHInGlobalScope()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("globalscope.html"));
        List<string> values = new List<string>() { "w", "h" };

        foreach (string val in values)
        {
            Assert.That(await GetGlobalVar(Driver, val), Is.EqualTo(val));
        }

        await (await Driver.FindElementAsync(By.Id("toclick"))).ClickAsync();

        foreach (string val in values)
        {
            Assert.That(await GetGlobalVar(Driver, val), Is.EqualTo(val));
        }
    }

    private async Task<string> GetGlobalVar(IWebDriver driver, string value)
    {
        object val = await ((IJavaScriptExecutor)driver).ExecuteScriptAsync("return window." + value + ";");
        return val == null ? "null" : val.ToString();
    }
}
