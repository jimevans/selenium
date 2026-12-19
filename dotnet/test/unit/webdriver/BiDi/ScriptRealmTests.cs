// <copyright file="ScriptRealmTests.cs" company="Selenium Committers">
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
public class ScriptRealmTests : BiDiTestFixture
{
    [Test]
    public async Task ShouldRunAUserScriptInTheRealmOfTheCurrentDocument()
    {
        // A script sent to a window can follow it to the next document: Firefox runs it again there after a navigation
        // from the first blank page. A script sent to a realm cannot.
        RemoteWebDriver driver = await CreateDriverAsync();
        await RemoteEnd.SendEventAsync("script.realmCreated", CreateRealm("page-realm", null));
        await WaitForEventsAsync(driver);

        await driver.ExecuteScriptAsync("return 1;");

        Assert.That(GetUserScriptTarget().ToJsonString(), Is.EqualTo("{\"realm\":\"page-realm\"}"));
    }

    [Test]
    public async Task ShouldAskForTheRealmWhenNoneIsKnown()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        await driver.ExecuteScriptAsync("return 1;");

        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "script.getRealms"), Has.One.Items);
        Assert.That((string)GetUserScriptTarget()["realm"], Is.EqualTo("realm-1"));
    }

    [Test]
    public async Task ShouldIgnoreTheRealmsOfSandboxes()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        await RemoteEnd.SendEventAsync("script.realmCreated", CreateRealm("page-realm", null));
        await RemoteEnd.SendEventAsync("script.realmCreated", CreateRealm("sandbox-realm", "selenium"));
        await WaitForEventsAsync(driver);

        await driver.ExecuteScriptAsync("return 1;");

        Assert.That((string)GetUserScriptTarget()["realm"], Is.EqualTo("page-realm"));
    }

    [Test]
    public async Task ShouldForgetARealmThatIsDestroyed()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        await RemoteEnd.SendEventAsync("script.realmCreated", CreateRealm("page-realm", null));
        await RemoteEnd.SendEventAsync("script.realmDestroyed", new JsonObject { ["realm"] = "page-realm" });
        await WaitForEventsAsync(driver);

        await driver.ExecuteScriptAsync("return 1;");

        Assert.That((string)GetUserScriptTarget()["realm"], Is.EqualTo("realm-1"));
    }

    [TestCase("no such frame", "Realm with id page-realm not found")]
    [TestCase("unknown error", "Inspected target navigated or closed")]
    public async Task ShouldReportAScriptThatANavigationCutsOff(string code, string message)
    {
        // Classic drivers report this as a JavaScript error.
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.Answer("script.callFunction", _ => throw new BiDiErrorException(code, message));

        Assert.That(
            async () => await driver.ExecuteAsyncScriptAsync("window.location = 'about:blank';"),
            Throws.InstanceOf<JavaScriptException>().With.Message.Contains("document unloaded while waiting for result"));
    }

    // Events are handled in the order they arrive, so once a later command has been answered, they have been handled.
    private static async Task WaitForEventsAsync(RemoteWebDriver driver)
    {
        await driver.GetTitleAsync();
    }

    private static JsonObject CreateRealm(string id, string sandbox)
    {
        JsonObject realm = new() { ["realm"] = id, ["origin"] = "null", ["type"] = "window", ["context"] = FakeRemoteEnd.Window };
        if (sandbox is not null)
        {
            realm["sandbox"] = sandbox;
        }

        return realm;
    }

    private JsonNode GetUserScriptTarget()
    {
        return RemoteEnd.BiDiCalls.Last(call => call.Method == "script.callFunction").Parameters["target"];
    }
}
