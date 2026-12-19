// <copyright file="SendKeysTests.cs" company="Selenium Committers">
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
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class SendKeysTests : BiDiTestFixture
{
    [Test]
    public async Task ShouldPressAndReleaseEachKey()
    {
        Assert.That(await GetKeysSentForAsync("ab"), Is.EqualTo(new[] { "+a", "-a", "+b", "-b" }));
    }

    [TestCase("A")]
    [TestCase("?")]
    public async Task ShouldHoldShiftForCharactersThatNeedIt(string character)
    {
        Assert.That(await GetKeysSentForAsync(character), Is.EqualTo(new[] { "+" + Keys.Shift, "+" + character, "-" + character, "-" + Keys.Shift }));
    }

    [Test]
    public async Task ShouldHoldModifiersUntilTheTextEnds()
    {
        Assert.That(await GetKeysSentForAsync(Keys.Control + "a"), Is.EqualTo(new[] { "+" + Keys.Control, "+a", "-a", "-" + Keys.Control }));
    }

    [Test]
    public async Task ShouldReleaseAModifierThatIsRepeated()
    {
        Assert.That(await GetKeysSentForAsync(Keys.Alt + "a" + Keys.Alt + "b"), Is.EqualTo(new[] { "+" + Keys.Alt, "+a", "-a", "-" + Keys.Alt, "+b", "-b" }));
    }

    [Test]
    public async Task ShouldReleaseModifiersAtTheNullKey()
    {
        Assert.That(
            await GetKeysSentForAsync(Keys.Shift + Keys.Control + Keys.Null + "a"),
            Is.EqualTo(new[] { "+" + Keys.Shift, "+" + Keys.Control, "-" + Keys.Control, "-" + Keys.Shift, "+a", "-a" }));
    }

    [Test]
    public async Task ShouldPressEnterOnceForEachLineBreak()
    {
        Assert.That(await GetKeysSentForAsync("\r\n\n"), Is.EqualTo(new[] { "+" + Keys.Enter, "-" + Keys.Enter, "+" + Keys.Enter, "-" + Keys.Enter }));
    }

    [Test]
    public async Task ShouldKeepCharactersOfMoreThanOneCodeUnitWhole()
    {
        Assert.That(await GetKeysSentForAsync("\U0001F600"), Is.EqualTo(new[] { "+\U0001F600", "-\U0001F600" }));
    }

    private async Task<IEnumerable<string>> GetKeysSentForAsync(string text)
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.Answer("browsingContext.locateNodes", new JsonObject { ["nodes"] = new JsonArray(new JsonObject { ["type"] = "node", ["sharedId"] = "element-1" }) });
        IWebElement element = await driver.FindElementAsync(By.Id("field"));

        // This is how the page says that the element can be typed into.
        RemoteEnd.AnswerScripts("type");
        await element.SendKeysAsync(text);

        JsonObject input = RemoteEnd.BiDiCalls.Single(call => call.Method == "input.performActions").Parameters;
        return input["actions"][0]["actions"].AsArray().Select(action => ((string)action["type"] == "keyDown" ? "+" : "-") + (string)action["value"]);
    }
}
