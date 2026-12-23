// <copyright file="TracingTests.cs" company="Selenium Committers">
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

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class TracingTests : BiDiTestFixture
{
    private readonly ConcurrentQueue<Activity> activities = new();
    private readonly TaskCompletionSource<Activity> eventStopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private ActivityListener listener;

    [SetUp]
    public void ListenForActivities()
    {
        listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Selenium.WebDriver",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                activities.Enqueue(activity);
                if (activity.Kind == ActivityKind.Consumer)
                {
                    eventStopped.TrySetResult(activity);
                }
            },
        };
        ActivitySource.AddActivityListener(listener);
    }

    [TearDown]
    public void StopListening()
    {
        listener.Dispose();
    }

    [Test]
    public async Task ShouldTraceEachCommand()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        await driver.GetTitleAsync();

        Activity command = activities.Single(activity => activity.OperationName == DriverCommand.GetTitle);
        Assert.That(command.Kind, Is.EqualTo(ActivityKind.Client));
        Assert.That(command.Status, Is.EqualTo(ActivityStatusCode.Ok));
    }

    [Test]
    public async Task ShouldTraceAFailedCommandWithoutItsMessage()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        Assert.That(async () => await driver.FindElementAsync(By.CssSelector("")), Throws.InstanceOf<WebDriverException>());

        Activity command = activities.Last(activity => activity.Kind == ActivityKind.Client);
        Assert.That(command.Status, Is.EqualTo(ActivityStatusCode.Error));
        Assert.That(command.StatusDescription, Does.Not.Contain(" "));
    }

    [Test]
    public async Task ShouldTraceEachEventOnItsOwn()
    {
        Activity parent;
        RemoteWebDriver driver;
        using (parent = new Activity("test").Start())
        {
            driver = await CreateDriverAsync();
        }

        using EventRecorder<JavaScriptError> errors = new();
        await driver.Script.AddJavaScriptErrorHandlerAsync(errors.Add);
        await RemoteEnd.SendEventAsync("log.entryAdded", new JsonObject
        {
            ["type"] = "javascript",
            ["level"] = "error",
            ["source"] = new JsonObject { ["realm"] = "realm-1", ["context"] = FakeRemoteEnd.Window },
            ["text"] = "Error: cheese",
            ["timestamp"] = 1,
        });
        await errors.WaitForAsync(_ => true, TimeSpan.FromSeconds(30));

        // The activity stops once its handlers have run, which the recorder's handler does not wait for.
        Activity dispatched = await eventStopped.Task.WaitAsync(TimeSpan.FromSeconds(30));
        Assert.That(dispatched.OperationName, Is.EqualTo("log.entryAdded"));
        Assert.That(dispatched.Kind, Is.EqualTo(ActivityKind.Consumer));
        Assert.That(dispatched.ParentId, Is.Null);
        Assert.That(dispatched.Status, Is.EqualTo(ActivityStatusCode.Ok));
    }
}
