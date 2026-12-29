// <copyright file="CdpCommandTests.cs" company="Selenium Committers">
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
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class CdpCommandTests : BiDiTestFixture
{
    private Func<JsonObject> answer;

    [SetUp]
    public void AnswerCdpCommands()
    {
        answer = () => [];
        RemoteEnd.Answer("goog:cdp.getSession", new JsonObject { ["session"] = "shared" });
        RemoteEnd.Answer("goog:cdp.sendCommand", parameters => Task.FromResult<JsonNode>(new JsonObject
        {
            ["result"] = (string)parameters["method"] switch
            {
                "Target.getTargetInfo" => new JsonObject { ["targetInfo"] = new JsonObject { ["targetId"] = "target-1" } },
                "Target.attachToTarget" => new JsonObject { ["sessionId"] = "own" },
                _ => answer(),
            },
        }));
    }

    [Test]
    public async Task ShouldKeepOneCdpSessionOfItsOwnForAWindow()
    {
        RemoteWebDriver driver = await CreateChromiumDriverAsync();

        await ExecuteCdpCommandAsync(driver, "Network.enable", []);
        await ExecuteCdpCommandAsync(driver, "Network.disable", []);

        JsonObject attachment = GetCdpCalls("Target.attachToTarget").Single();
        Assert.That((string)attachment["params"]["targetId"], Is.EqualTo("target-1"));
        Assert.That(attachment.ContainsKey("session"), Is.False);
        Assert.That((string)GetCdpCalls("Network.enable").Single()["session"], Is.EqualTo("own"));
        Assert.That((string)GetCdpCalls("Network.disable").Single()["session"], Is.EqualTo("own"));
    }

    [Test]
    public async Task ShouldSendParametersOfAnyTypeAndReturnClassicTypes()
    {
        answer = () => (JsonObject)JsonNode.Parse("""{"list":[1,2.5,{"inner":null}],"object":{"flag":true}}""");
        RemoteWebDriver driver = await CreateChromiumDriverAsync();

        object result = await ExecuteCdpCommandAsync(driver, "Some.command", new Dictionary<string, object> { ["names"] = new List<string> { "a" }, ["ratio"] = 1.5f });

        Assert.That(GetCdpCalls("Some.command").Single()["params"].ToJsonString(), Is.EqualTo("""{"names":["a"],"ratio":1.5}"""));
        Dictionary<string, object> properties = (Dictionary<string, object>)result;
        object[] list = (object[])properties["list"];
        Assert.That(list[0], Is.EqualTo(1L).And.TypeOf<long>());
        Assert.That(list[1], Is.EqualTo(2.5));
        Assert.That(((Dictionary<string, object>)list[2])["inner"], Is.Null);
        Assert.That(((Dictionary<string, object>)properties["object"])["flag"], Is.True);
    }

    [Test]
    public async Task ShouldReturnDeeplyNestedResults()
    {
        // The whole document that DOM.getDocument returns nests twice for each level of elements.
        const int Depth = 200;
        answer = () =>
        {
            JsonObject node = new() { ["name"] = "innermost" };
            for (int i = 0; i < Depth; i++)
            {
                node = new JsonObject { ["child"] = node };
            }

            return node;
        };
        RemoteWebDriver driver = await CreateChromiumDriverAsync();

        object result = await ExecuteCdpCommandAsync(driver, "Some.command", []);

        for (int i = 0; i < Depth; i++)
        {
            result = ((Dictionary<string, object>)result)["child"];
        }

        Assert.That(((Dictionary<string, object>)result)["name"], Is.EqualTo("innermost"));
    }

    [TestCase("'Some.command' wasn't found", typeof(NotImplementedException))]
    [TestCase("Invalid parameters", typeof(WebDriverArgumentException))]
    [TestCase("Cannot navigate to invalid URL", typeof(WebDriverArgumentException))]
    [TestCase("No target with given id found", typeof(NoSuchWindowException))]
    [TestCase("Could not find node with given id", typeof(UnknownErrorException))]
    public async Task ShouldReportErrorsAsClassicWebDriverDoes(string message, Type expected)
    {
        answer = () => throw new BiDiErrorException("unknown error", message);
        RemoteWebDriver driver = await CreateChromiumDriverAsync();

        Assert.That(async () => await ExecuteCdpCommandAsync(driver, "Some.command", []), Throws.TypeOf(expected).With.Message.Contains(message));
    }

    [Test]
    public async Task ShouldUseTheBrowserDriverWithoutBiDi()
    {
        RemoteEnd.HttpValues["/goog/cdp/execute"] = "answer";
        RemoteWebDriver driver = await CreateChromiumDriverAsync(false);

        Assert.That(await ExecuteCdpCommandAsync(driver, "Some.command", []), Is.EqualTo("answer"));

        Assert.That((string)RemoteEnd.HttpCalls.Single(call => call.Path.EndsWith("/goog/cdp/execute")).Body["cmd"], Is.EqualTo("Some.command"));
    }

    private static Task<object> ExecuteCdpCommandAsync(RemoteWebDriver driver, string name, Dictionary<string, object> parameters)
    {
        return driver.ExecuteCustomDriverCommandAsync("executeCdpCommand", new() { ["cmd"] = name, ["params"] = parameters });
    }

    private async Task<RemoteWebDriver> CreateChromiumDriverAsync(bool usesBiDi = true)
    {
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UseWebSocketUrl = usesBiDi });
        driver.RegisterCustomDriverCommand("executeCdpCommand", ChromeDriver.CustomCommandDefinitions["executeCdpCommand"]);
        return driver;
    }

    private IEnumerable<JsonObject> GetCdpCalls(string name)
    {
        return RemoteEnd.BiDiCalls.Where(call => call.Method == "goog:cdp.sendCommand" && (string)call.Parameters["method"] == name).Select(call => call.Parameters);
    }
}
