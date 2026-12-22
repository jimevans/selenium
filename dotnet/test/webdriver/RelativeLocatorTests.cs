// <copyright file="RelativeLocatorTests.cs" company="Selenium Committers">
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
[IgnoreBrowser(Browser.IE, "IE does not like this JS")]
public class RelativeLocatorTests : DriverTestFixture
{
    [Test]
    public async Task ShouldBeAbleToFindElementsAboveAnotherWithTagName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        IWebElement lowest = await Driver.FindElementAsync(By.Id("below"));

        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("p")).Above(lowest));

        var values = await GetIds(elements);
        Assert.That(values, Is.EquivalentTo(new List<string>() { "above", "mid" }));
    }

    [Test]
    public async Task ShouldBeAbleToFindElementsAboveAnotherWithXpath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        IWebElement lowest = await Driver.FindElementAsync(By.Id("bottomLeft"));

        var elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.XPath("//td[1]")).Above(lowest));

        var values = await GetIds(elements);
        Assert.That(values, Is.EquivalentTo(new List<string> { "left", "topLeft" }));
    }

    [Test]
    public async Task ShouldBeAbleToFindElementsAboveAnotherWithCssSelector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        IWebElement lowest = await Driver.FindElementAsync(By.Id("below"));

        var elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.CssSelector("p")).Above(lowest));

        var values = await GetIds(elements);
        Assert.That(values, Is.EquivalentTo(new List<string> { "mid", "above" }));
    }

    [Test]
    public async Task ShouldBeAbleToCombineFilters()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        ReadOnlyCollection<IWebElement> seen = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("td")).Above(By.Id("center")).RightOf(By.Id("top")));

        var elementIds = await GetIds(seen);
        Assert.That(elementIds, Is.EquivalentTo(new List<string>() { "topRight" }));
    }

    [Test]
    public async Task ShouldBeAbleToCombineFiltersWithXpath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        ReadOnlyCollection<IWebElement> seen = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.XPath("//td[1]")).Below(By.Id("top")).Above(By.Id("bottomLeft")));

        var values = await GetIds(seen);
        Assert.That(values, Is.EquivalentTo(new List<string> { "left" }));
    }

    [Test]
    public async Task ShouldBeAbleToCombineFiltersWithCssSelector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        ReadOnlyCollection<IWebElement> seen = await Driver.FindElementsAsync(
            RelativeBy.WithLocator(By.CssSelector("td")).Above(By.Id("center")).RightOf(By.Id("top")));

        var values = await GetIds(seen);
        Assert.That(values, Is.EquivalentTo(new List<string> { "topRight" }));
    }

    [Test]
    public async Task ExerciseNearLocatorWithTagName()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        ReadOnlyCollection<IWebElement> seen = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("td")).Near(By.Id("center")));

        // Elements are sorted by proximity and then DOM insertion order.
        // Proximity is determined using distance from center points, so
        // we expect the order to be:
        // 1. Directly above (short vertical distance, first in DOM)
        // 2. Directly below (short vertical distance, later in DOM)
        // 3. Directly left (slight longer distance horizontally, first in DOM)
        // 4. Directly right (slight longer distance horizontally, later in DOM)
        // 5-8. Diagonally close (pythagoras sorting, with top row first
        //    because of DOM insertion order)
        var values = await GetIds(seen);
        Assert.That(values, Is.EquivalentTo(new List<string> { "top", "bottom", "left", "right", "topLeft", "topRight", "bottomLeft", "bottomRight" }));
    }

    [Test]
    public async Task ExerciseNearLocatorWithXpath()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        ReadOnlyCollection<IWebElement> seen = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.XPath("//td")).Near(By.Id("center")));

        // Elements are sorted by proximity and then DOM insertion order.
        // Proximity is determined using distance from center points, so
        // we expect the order to be:
        // 1. Directly above (short vertical distance, first in DOM)
        // 2. Directly below (short vertical distance, later in DOM)
        // 3. Directly left (slight longer distance horizontally, first in DOM)
        // 4. Directly right (slight longer distance horizontally, later in DOM)
        // 5-8. Diagonally close (pythagoras sorting, with top row first
        //    because of DOM insertion order)
        var values = await GetIds(seen);
        Assert.That(values, Is.EquivalentTo(new List<string> { "top", "bottom", "left", "right", "topLeft", "topRight", "bottomLeft", "bottomRight" }));
    }

    [Test]
    public async Task ExerciseNearLocatorWithCssSelector()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        ReadOnlyCollection<IWebElement> seen = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.CssSelector("td")).Near(By.Id("center")));

        // Elements are sorted by proximity and then DOM insertion order.
        // Proximity is determined using distance from center points, so
        // we expect the order to be:
        // 1. Directly above (short vertical distance, first in DOM)
        // 2. Directly below (short vertical distance, later in DOM)
        // 3. Directly left (slight longer distance horizontally, first in DOM)
        // 4. Directly right (slight longer distance horizontally, later in DOM)
        // 5-8. Diagonally close (pythagoras sorting, with top row first
        //    because of DOM insertion order)
        var values = await GetIds(seen);
        Assert.That(values, Is.EquivalentTo(new List<string> { "top", "bottom", "left", "right", "topLeft", "topRight", "bottomLeft", "bottomRight" }));
    }

    [Test]
    public async Task EnsureNoRepeatedElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
           .WithTitle("Repeated Elements")
           .WithStyles(
            """
             .c {
                	position: absolute;
                	border: 1px solid black;
                	height: 50px;
                	width: 50px;
                }
            """
            )
           .WithBody(
              """
              <span style="position: relative;">
                  <div id= "a" class="c" style="left:25;top:0;">El-A</div>
                  <div id= "b" class="c" style="left:78;top:30;">El-B</div>
                  <div id= "c" class="c" style="left:131;top:60;">El-C</div>
                  <div id= "d" class="c" style="left:0;top:53;">El-D</div>
                  <div id= "e" class="c" style="left:53;top:83;">El-E</div>
                  <div id= "f" class="c" style="left:106;top:113;">El-F</div>
                </span>
              """
            )));

        IWebElement @base = await Driver.FindElementAsync(By.Id("e"));
        ReadOnlyCollection<IWebElement> cells = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("div")).Above(@base));

        IWebElement a = await Driver.FindElementAsync(By.Id("a"));
        IWebElement b = await Driver.FindElementAsync(By.Id("b"));

        var values = await GetIds(cells);
        Assert.That(values, Is.EqualTo(new List<string> { await b.GetDomAttributeAsync("id"), await a.GetDomAttributeAsync("id") }));
    }

    [Test]
    public async Task NearLocatorShouldFindNearElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        var rect1 = await Driver.FindElementAsync(By.Id("rect1"));

        var rect2 = await Driver.FindElementAsync(RelativeBy.WithLocator(By.Id("rect2")).Near(rect1));

        Assert.That(await rect2.GetDomAttributeAsync("id"), Is.EqualTo("rect2"));
    }

    [Test]
    public async Task NearLocatorShouldNotFindFarElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        var rect = await Driver.FindElementAsync(By.Id("rect1"));

        Assert.That(async () =>
        {
            var rect2 = await Driver.FindElementAsync(RelativeBy.WithLocator(By.Id("rect4")).Near(rect));

        }, Throws.TypeOf<NoSuchElementException>().With.Message.EqualTo("Unable to find element; For documentation on this error, please visit: https://www.selenium.dev/documentation/webdriver/troubleshooting/errors#nosuchelementexception"));
    }

    [Test]
    public async Task ShouldOnlySearchWithinTheContextElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithTitle("Scoped Relative Locator")
            .WithBody(
                "<div id='scope' style='position: absolute; left: 0; top: 0;'>",
                "  <div id='anchor' style='position: absolute; left: 0; top: 0; width: 50px; height: 20px;'>anchor</div>",
                "  <p id='inside' style='position: absolute; left: 0; top: 40px;'>inside</p>",
                "</div>",
                "<p id='outside' style='position: absolute; left: 0; top: 80px;'>outside</p>")));

        IWebElement scope = await Driver.FindElementAsync(By.Id("scope"));
        IWebElement anchor = await Driver.FindElementAsync(By.Id("anchor"));

        // Both paragraphs are below the anchor, but only "inside" is within the scope element.
        var scoped = await scope.FindElementsAsync(RelativeBy.WithLocator(By.TagName("p")).Below(anchor));
        Assert.That(await GetIds(scoped), Is.EqualTo(new[] { "inside" }));

        // The same locator from the driver is not scoped, so it sees both.
        var fromDriver = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("p")).Below(anchor));
        Assert.That(await GetIds(fromDriver), Is.EqualTo(new[] { "inside", "outside" }));
    }

    [Test]
    public async Task ShouldOnlySearchWithinTheShadowRoot()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithTitle("Shadow Root Relative Locator")
            .WithBody(
                "<div id='host' style='position: absolute; left: 0; top: 0;'></div>",
                "<p id='outside' style='position: absolute; left: 0; top: 80px;'>outside</p>",
                "<script>",
                "  document.getElementById('host').attachShadow({mode: 'open'}).innerHTML =",
                "      '<div id=\"shadow-anchor\" style=\"position: absolute; left: 0; top: 0; width: 50px; height: 20px;\">anchor</div>'",
                "      + '<p id=\"inside\" style=\"position: absolute; left: 0; top: 40px;\">inside</p>';",
                "</script>")));

        ISearchContext shadowRoot = await (await Driver.FindElementAsync(By.Id("host"))).GetShadowRootAsync();
        IWebElement anchor = await shadowRoot.FindElementAsync(By.CssSelector("#shadow-anchor"));

        var withElementAnchor = await shadowRoot.FindElementsAsync(RelativeBy.WithLocator(By.TagName("p")).Below(anchor));
        Assert.That(await GetIds(withElementAnchor), Is.EqualTo(new[] { "inside" }));

        var withLocatorAnchor = await shadowRoot.FindElementsAsync(RelativeBy.WithLocator(By.TagName("p")).Below(By.Id("shadow-anchor")));
        Assert.That(await GetIds(withLocatorAnchor), Is.EqualTo(new[] { "inside" }));

        Assert.That(await (await shadowRoot.FindElementAsync(RelativeBy.WithLocator(By.TagName("p")).Below(anchor))).GetDomAttributeAsync("id"), Is.EqualTo("inside"));
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------

    [Test]
    public async Task ShouldReturnEmptyListWhenNoElementsFound()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        var elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("does-not-exist")));

        Assert.That(elements, Is.Empty);
    }

    [Test]
    public async Task ShouldBeAbleToFindElementsBelowAnother()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        IWebElement anchor = await Driver.FindElementAsync(By.Id("mid"));

        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("p")).Below(anchor));

        Assert.That(await GetIds(elements), Is.EqualTo(new[] { "below" }));
    }

    [Test]
    public async Task ShouldFindElementsAboveAnother()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        IWebElement anchor = await Driver.FindElementAsync(By.Id("center"));

        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("td")).Above(anchor));

        Assert.That(await GetIds(elements), Is.EqualTo(new[] { "top", "topLeft", "topRight" }));
    }

    [Test]
    public async Task ShouldFindElementsBelowAnother()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        IWebElement anchor = await Driver.FindElementAsync(By.Id("center"));

        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("td")).Below(anchor));

        Assert.That(await GetIds(elements), Is.EqualTo(new[] { "bottom", "bottomLeft", "bottomRight" }));
    }

    [Test]
    public async Task ShouldFindElementsLeftOfAnother()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        IWebElement anchor = await Driver.FindElementAsync(By.Id("center"));

        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("td")).LeftOf(anchor));

        Assert.That(await GetIds(elements), Is.EqualTo(new[] { "left", "topLeft", "bottomLeft" }));
    }

    [Test]
    public async Task ShouldFindElementsRightOfAnother()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        IWebElement anchor = await Driver.FindElementAsync(By.Id("center"));

        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("td")).RightOf(anchor));

        Assert.That(await GetIds(elements), Is.EqualTo(new[] { "right", "topRight", "bottomRight" }));
    }

    [Test]
    public async Task ShouldBeAbleToFindElementsStraightAboveAnother()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        IWebElement anchor = await Driver.FindElementAsync(By.Id("bottom"));

        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("td")).StraightAbove(anchor));

        Assert.That(await GetIds(elements), Is.EqualTo(new[] { "center", "top" }));
    }

    [Test]
    public async Task ShouldBeAbleToFindElementsStraightBelowAnother()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        IWebElement anchor = await Driver.FindElementAsync(By.Id("top"));

        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("td")).StraightBelow(anchor));

        Assert.That(await GetIds(elements), Is.EqualTo(new[] { "center", "bottom" }));
    }

    [Test]
    public async Task ShouldBeAbleToFindElementsStraightLeftOfAnother()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        IWebElement anchor = await Driver.FindElementAsync(By.Id("right"));

        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("td")).StraightLeftOf(anchor));

        Assert.That(await GetIds(elements), Is.EqualTo(new[] { "center", "left" }));
    }

    [Test]
    public async Task ShouldBeAbleToFindElementsStraightRightOfAnother()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        IWebElement anchor = await Driver.FindElementAsync(By.Id("left"));

        ReadOnlyCollection<IWebElement> elements = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("td")).StraightRightOf(anchor));

        Assert.That(await GetIds(elements), Is.EqualTo(new[] { "center", "right" }));
    }

    [Test]
    public async Task ShouldBeAbleToCombineStraightFilters()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("relative_locators.html"));

        ReadOnlyCollection<IWebElement> seen = await Driver.FindElementsAsync(RelativeBy.WithLocator(By.TagName("td")).StraightBelow(By.Id("topRight")).StraightRightOf(By.Id("bottomLeft")));

        Assert.That(await GetIds(seen), Is.EqualTo(new[] { "bottomRight" }));
    }

    [Test]
    public async Task ShouldFindCellThatSharesACollapsedBorderWithTheAnchorCell()
    {
        // Collapsed borders make neighbouring cells overlap by a border's width, which the locator must still allow for.
        string url = Urls.CreateInlinePage(new InlinePage()
            .WithDoctype()
            .WithTitle("Collapsed Borders")
            .WithStyles(
                "table { border-collapse: collapse; table-layout: fixed; width: 450px; }",
                "td, th { border: 1px solid black; box-sizing: border-box; width: 150px; height: 40px; padding: 4px; }")
            .WithBody(
                "<table>",
                "<tr><th id=\"company\">Company</th><th id=\"contact\">Contact</th><th id=\"country\">Country</th></tr>",
                "<tr><td id=\"alfreds\">Alfreds Futterkiste</td><td id=\"maria\">Maria Anders</td><td id=\"germany\">Germany</td></tr>",
                "<tr><td id=\"centro\">Centro comercial Moctezuma</td><td id=\"francisco\">Francisco Chang</td><td id=\"mexico\">Mexico</td></tr>",
                "</table>"));
        await Driver.Navigate().GoToUrlAsync(url);

        IWebElement cell = await Driver.FindElementAsync(RelativeBy.WithLocator(By.TagName("td")).RightOf(By.Id("alfreds")).Below(By.Id("contact")));

        Assert.That(await cell.GetDomAttributeAsync("id"), Is.EqualTo("maria"));
    }

    private static async Task<List<string>> GetIds(IEnumerable<IWebElement> elements)
    {
        List<string> ids = [];
        foreach (IWebElement element in elements)
        {
            ids.Add(await element.GetDomAttributeAsync("id"));
        }

        return ids;
    }
}
