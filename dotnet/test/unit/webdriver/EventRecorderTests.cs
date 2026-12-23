// <copyright file="EventRecorderTests.cs" company="Selenium Committers">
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

using System.Threading;
using System.Threading.Tasks;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class EventRecorderTests
{
    [Test]
    public void ShouldRefuseNetworkEventsThatCanBeSettled()
    {
        Assert.That(() => new EventRecorder<InterceptedRequest>(), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => new EventRecorder<InterceptedResponse>(), Throws.TypeOf<NotSupportedException>());
        Assert.That(() => new EventRecorder<AuthenticationChallenge>(), Throws.TypeOf<NotSupportedException>());
    }

    [Test]
    public async Task ShouldKeepTheEventsOfAnObservableEvent()
    {
        ObservableEventSource<string> source = new();
        using EventRecorder<string> recorder = new();
        using EventObserver observer = source.Event.AddObserver(recorder.Add);

        await source.NotifyAsync("one");
        await source.NotifyAsync("two");

        Assert.That(recorder.TakeAll(), Is.EqualTo(new[] { "one", "two" }));
        Assert.That(recorder.TakeAll(), Is.Empty);
    }

    [Test]
    public async Task ShouldReadEventsAsTheyAreKeptUntilDisposed()
    {
        EventRecorder<int> recorder = new();
        await recorder.Add(1);
        List<int> read = [];
        Task reading = Task.Run(async () =>
        {
            await foreach (int value in recorder.ReadAllAsync())
            {
                read.Add(value);
                if (value == 1)
                {
                    await recorder.Add(2);
                }
                else
                {
                    recorder.Dispose();
                }
            }
        });

        await reading;

        Assert.That(read, Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public void ShouldStopReadingWhenCancelled()
    {
        using EventRecorder<int> recorder = new();
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        Assert.That(
            async () =>
            {
                await foreach (int _ in recorder.ReadAllAsync(cancellation.Token))
                {
                }
            },
            Throws.InstanceOf<OperationCanceledException>());
    }

    [Test]
    public async Task ShouldTakeOnlyTheEventThatMatchesWhenWaiting()
    {
        using EventRecorder<string> recorder = new();
        await recorder.Add("loading");
        await recorder.Add("ready");
        await recorder.Add("idle");

        string found = await recorder.WaitForAsync(value => value == "ready", TimeSpan.FromSeconds(30));

        Assert.That(found, Is.EqualTo("ready"));
        Assert.That(recorder.TakeAll(), Is.EqualTo(new[] { "loading", "idle" }));
    }

    [Test]
    public async Task ShouldWaitForAnEventThatIsKeptLater()
    {
        using EventRecorder<string> recorder = new();
        await recorder.Add("loading");
        Task<string> waiting = recorder.WaitForAsync(value => value == "ready", TimeSpan.FromSeconds(30));

        await recorder.Add("ready");

        Assert.That(await waiting, Is.EqualTo("ready"));
        Assert.That(recorder.TakeAll(), Is.EqualTo(new[] { "loading" }));
    }

    [Test]
    public void ShouldTimeOutWhenNoEventMatches()
    {
        using EventRecorder<string> recorder = new();

        Assert.That(
            async () => await recorder.WaitForAsync(value => value == "ready", TimeSpan.Zero),
            Throws.TypeOf<WebDriverTimeoutException>());
    }

    [Test]
    public void ShouldPassOnACancellationRatherThanTimingOut()
    {
        using EventRecorder<string> recorder = new();
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();

        Assert.That(
            async () => await recorder.WaitForAsync(value => value == "ready", TimeSpan.FromSeconds(30), cancellation.Token),
            Throws.InstanceOf<OperationCanceledException>());
    }

    [Test]
    public async Task ShouldStopWaitingWhenDisposed()
    {
        EventRecorder<string> recorder = new();
        Task<string> waiting = recorder.WaitForAsync(value => value == "ready", TimeSpan.FromSeconds(30));

        recorder.Dispose();

        Assert.That(async () => await waiting, Throws.TypeOf<ObjectDisposedException>());
        await recorder.Add("ready");
        Assert.That(recorder.TakeAll(), Is.Empty);
    }

    [Test]
    public async Task ShouldKeepEventsThatArrivedBeforeDisposing()
    {
        EventRecorder<int> recorder = new();
        await recorder.Add(1);
        await recorder.DisposeAsync();

        List<int> read = [];
        await foreach (int value in recorder.ReadAllAsync())
        {
            read.Add(value);
        }

        Assert.That(read, Is.EqualTo(new[] { 1 }));
    }
}
