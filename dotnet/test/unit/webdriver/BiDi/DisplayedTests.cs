// <copyright file="DisplayedTests.cs" company="Selenium Committers">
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
public class DisplayedTests : BiDiTestFixture
{
    [Test]
    public async Task ShouldUseTheScriptThatWasPreloaded()
    {
        IWebElement element = await FindElementAsync();
        RemoteEnd.AnswerScripts(true);

        Assert.That(await element.IsDisplayedAsync(), Is.True);

        string function = (string)RemoteEnd.BiDiCalls.Last().Parameters["functionDeclaration"];
        Assert.That(function.Length, Is.LessThan(GetPreloadScript().Length / 2));
    }

    [Test]
    public async Task ShouldRunThePreloadScriptInADocumentThatMissedIt()
    {
        IWebElement element = await FindElementAsync();
        string preload = GetPreloadScript();
        bool isPreloaded = false;
        RemoteEnd.Answer("script.callFunction", parameters =>
        {
            isPreloaded |= (string)parameters["functionDeclaration"] == preload;
            return Task.FromResult<JsonNode>(isPreloaded ? FakeRemoteEnd.CreateScriptResult("true") : FakeRemoteEnd.CreateScriptResult("not used", "missing preload script"));
        });

        Assert.That(await element.IsDisplayedAsync(), Is.True);
        Assert.That(isPreloaded, Is.True);
    }

    private string GetPreloadScript()
    {
        return (string)RemoteEnd.BiDiCalls.Single(call => call.Method == "script.addPreloadScript").Parameters["functionDeclaration"];
    }

    private async Task<IWebElement> FindElementAsync()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.Answer("browsingContext.locateNodes", new JsonObject { ["nodes"] = new JsonArray(new JsonObject { ["type"] = "node", ["sharedId"] = "element-1" }) });
        return await driver.FindElementAsync(By.Id("field"));
    }
}
