// <copyright file="PenInputTests.cs" company="Selenium Committers">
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
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Interactions;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class PenInputTests : BiDiTestFixture
{
    [Test]
    public async Task ShouldSendPenActionsToChromeOverClassicHttp()
    {
        // Over BiDi, Chrome sends no events while a pen hovers. Over classic HTTP it does.
        RemoteWebDriver driver = await CreateDriverAsync();

        await driver.PerformActionsAsync(CreatePenActions());

        Assert.That(RemoteEnd.HttpCalls.Where(call => call.Method == "POST" && call.Path.EndsWith("/actions", StringComparison.Ordinal)), Has.One.Items);
        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "input.performActions"), Is.Empty);
    }

    [Test]
    public async Task ShouldReleaseChromePenInputThatWasSentOverClassicHttp()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        await driver.PerformActionsAsync(CreatePenActions());

        await driver.ResetInputStateAsync();

        Assert.That(RemoteEnd.HttpCalls.Where(call => call.Method == "DELETE" && call.Path.EndsWith("/actions", StringComparison.Ordinal)), Has.One.Items);
        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "input.releaseActions"), Has.One.Items);
    }

    [Test]
    public async Task ShouldSendMouseActionsToChromeOverBiDi()
    {
        RemoteWebDriver driver = await CreateDriverAsync();
        RemoteEnd.AnswerScripts(new JsonObject { ["width"] = 800, ["height"] = 600 });
        PointerInputDevice mouse = new(PointerKind.Mouse);

        await driver.PerformActionsAsync(new ActionBuilder().AddAction(mouse.CreatePointerMove(CoordinateOrigin.Viewport, 10, 10, TimeSpan.Zero)).ToActionSequenceList());
        await driver.ResetInputStateAsync();

        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "input.performActions"), Has.One.Items);
        Assert.That(RemoteEnd.HttpCalls.Where(call => call.Path.EndsWith("/actions", StringComparison.Ordinal)), Is.Empty);
    }

    [Test]
    public async Task ShouldSendPenActionsToFirefoxOverBiDi()
    {
        RemoteEnd.BrowserName = "firefox";
        RemoteWebDriver driver = await CreateDriverAsync(new FirefoxOptions());
        RemoteEnd.AnswerScripts(new JsonArray());

        await driver.PerformActionsAsync(CreatePenActions());

        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "input.performActions"), Has.One.Items);
        Assert.That(RemoteEnd.HttpCalls.Where(call => call.Path.EndsWith("/actions", StringComparison.Ordinal)), Is.Empty);
    }

    private static System.Collections.Generic.IList<ActionSequence> CreatePenActions()
    {
        PointerInputDevice pen = new(PointerKind.Pen);
        return new ActionBuilder().AddAction(pen.CreatePointerMove(CoordinateOrigin.Viewport, 10, 10, TimeSpan.Zero)).ToActionSequenceList();
    }
}
