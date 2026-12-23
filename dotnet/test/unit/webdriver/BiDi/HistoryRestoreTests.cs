// <copyright file="HistoryRestoreTests.cs" company="Selenium Committers">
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
public class HistoryRestoreTests : BiDiTestFixture
{
    private const string Page2 = "http://localhost/page2.html";

    // Chrome announces the realm of each new document. Firefox does not, and announces only the realms that go.
    [TestCase(true)]
    [TestCase(false)]
    public async Task ShouldFinishANavigationThatRestoresAPageFromTheBackForwardCache(bool isRealmAnnounced)
    {
        // A page restored from the back-forward cache does not load again, so neither browser sends "load" for it.
        // Once the old document's realm has gone, the client asks the page whether it is the one shown.
        RemoteWebDriver driver = await CreateDriverAsync();
        if (isRealmAnnounced)
        {
            await RemoteEnd.SendEventAsync("script.realmCreated", new JsonObject { ["realm"] = "page3-realm", ["origin"] = "http://localhost", ["type"] = "window", ["context"] = FakeRemoteEnd.Window });
        }

        bool isRestoring = false;
        RemoteEnd.Answer("script.callFunction", async _ =>
        {
            // The events arrive before this answer, so they have been handled by the time the command returns.
            if (!isRestoring)
            {
                isRestoring = true;
                await RemoteEnd.SendNavigationEventAsync("navigationStarted", "back-navigation", Page2);
                await RemoteEnd.SendEventAsync("script.realmDestroyed", new JsonObject { ["realm"] = "page3-realm" });
            }

            return FakeRemoteEnd.CreateScriptResult("\"Page 2\"");
        });
        RemoteEnd.Answer("script.evaluate", new JsonObject { ["type"] = "success", ["realm"] = "page2-realm", ["result"] = new JsonObject { ["type"] = "string", ["value"] = Page2 + " complete" } });
        await driver.GetTitleAsync();

        Task<string> title = driver.GetTitleAsync();

        Assert.That(await Task.WhenAny(title, Task.Delay(TimeSpan.FromSeconds(10))), Is.SameAs(title), "The navigation to the restored page did not finish");
        Assert.That(RemoteEnd.BiDiCalls.Where(call => call.Method == "script.evaluate"), Has.One.Items);
    }
}
