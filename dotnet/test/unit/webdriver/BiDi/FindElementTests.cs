// <copyright file="FindElementTests.cs" company="Selenium Committers">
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

using System.Linq;
using System.Threading.Tasks;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class FindElementTests : BiDiTestFixture
{
    [Test]
    public async Task ShouldRejectAnEmptyCssSelectorWithoutAskingTheBrowser()
    {
        // Classic drivers call an empty selector invalid. Over BiDi, Chrome answers it with "unknown error".
        RemoteWebDriver driver = await CreateDriverAsync();

        Assert.That(async () => await driver.FindElementAsync(By.CssSelector("")), Throws.InstanceOf<InvalidSelectorException>());
        Assert.That(async () => await driver.FindElementsAsync(By.CssSelector("")), Throws.InstanceOf<InvalidSelectorException>());

        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "browsingContext.locateNodes"), Is.Empty);
    }

    [Test]
    public async Task ShouldRejectAnEmptyIdWithoutAskingTheBrowser()
    {
        // Java expects this from both finding one element and finding several, as the selector would be "#".
        RemoteWebDriver driver = await CreateDriverAsync();
        By emptyId = By.Id("");

        Assert.That(async () => await driver.FindElementAsync(emptyId), Throws.InstanceOf<InvalidSelectorException>());
        Assert.That(async () => await driver.FindElementsAsync(emptyId), Throws.InstanceOf<InvalidSelectorException>());

        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "browsingContext.locateNodes"), Is.Empty);
        Assert.That(RemoteEnd.HttpCalls.Where(call => call.Path.EndsWith("/element") || call.Path.EndsWith("/elements")), Is.Empty);
    }
}
