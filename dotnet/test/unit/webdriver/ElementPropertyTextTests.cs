// <copyright file="ElementPropertyTextTests.cs" company="Selenium Committers">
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

using System.Globalization;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Remote;
using OpenQA.Selenium.Tests.BiDi;

namespace OpenQA.Selenium.Tests;

/// <summary>
/// Checks that property values are written as text the way the Java bindings write them.
/// </summary>
[TestFixture]
public class ElementPropertyTextTests : BiDiTestFixture
{
    private CultureInfo originalCulture;

    [SetUp]
    public void UseACultureWithADecimalComma()
    {
        this.originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
    }

    [TearDown]
    public void RestoreTheCulture()
    {
        CultureInfo.CurrentCulture = this.originalCulture;
    }

    [Test]
    public async Task ShouldWriteBooleansInLowercase()
    {
        Assert.That(await GetPropertyAsync(true), Is.EqualTo("true"));
        Assert.That(await GetPropertyAsync(false), Is.EqualTo("false"));
    }

    [Test]
    public async Task ShouldWriteNumbersTheSameInEveryCulture()
    {
        Assert.That(await GetPropertyAsync(5), Is.EqualTo("5"));
        Assert.That(await GetPropertyAsync(1.5), Is.EqualTo("1.5"));
    }

    [Test]
    public async Task ShouldWriteListsWithTheirItems()
    {
        Assert.That(await GetPropertyAsync(new JsonArray("nameA", true, 2, null)), Is.EqualTo("[nameA, true, 2, null]"));
    }

    [Test]
    public async Task ShouldWriteObjectsWithTheirProperties()
    {
        JsonObject value = new() { ["color"] = "red", ["sizes"] = new JsonArray(1, 2), ["inner"] = new JsonObject { ["on"] = false } };
        Assert.That(await GetPropertyAsync(value), Is.EqualTo("{color=red, sizes=[1, 2], inner={on=false}}"));
    }

    [Test]
    public async Task ShouldWriteStringsAsTheyAre()
    {
        Assert.That(await GetPropertyAsync("a value"), Is.EqualTo("a value"));
    }

    [Test]
    public async Task ShouldReturnNullForAPropertyWithoutAValue()
    {
        Assert.That(await GetPropertyAsync(null), Is.Null);
    }

    [Test]
    public async Task ShouldWriteAttributeValuesTheSameWay()
    {
        RemoteEnd.HttpValues["/attribute/multiple"] = true;
        WebElement element = await CreateElementAsync();
        Assert.That(await element.GetDomAttributeAsync("multiple"), Is.EqualTo("true"));
    }

    private async Task<string> GetPropertyAsync(JsonNode value)
    {
        RemoteEnd.HttpValues["/property/name"] = value;
        WebElement element = await CreateElementAsync();
        return await element.GetDomPropertyAsync("name");
    }

    private async Task<WebElement> CreateElementAsync()
    {
        // Property and attribute commands go over classic HTTP only when the session has no BiDi connection.
        RemoteEnd.OffersBiDi = false;
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions());
        return new WebElement(driver, "element-1");
    }
}
