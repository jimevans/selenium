// <copyright file="ObservableEventTests.cs" company="Selenium Committers">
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
public class ObservableEventTests
{
    [Test]
    public async Task ShouldNotifyObserversInTheOrderTheyWereAdded()
    {
        ObservableEventSource<int> source = new();
        List<string> calls = [];
        source.Event.AddObserver(value => calls.Add("first " + value));
        source.Event.AddObserver(value =>
        {
            calls.Add("second " + value);
            return Task.CompletedTask;
        });

        await source.NotifyAsync(7);

        Assert.That(calls, Is.EqualTo(new[] { "first 7", "second 7" }));
    }

    [Test]
    public async Task ShouldWaitForAnAsynchronousHandlerBeforeCallingTheNext()
    {
        ObservableEventSource<int> source = new();
        TaskCompletionSource<bool> release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        List<string> calls = [];
        source.Event.AddObserver(async _ =>
        {
            calls.Add("first started");
            await release.Task;
            calls.Add("first finished");
        });
        source.Event.AddObserver(_ => calls.Add("second"));

        Task notifying = source.NotifyAsync(1);
        Assert.That(calls, Is.EqualTo(new[] { "first started" }));

        release.SetResult(true);
        await notifying;
        Assert.That(calls, Is.EqualTo(new[] { "first started", "first finished", "second" }));
    }

    [Test]
    public void ShouldThrowTheExceptionOfTheOnlyHandlerThatFailed()
    {
        ObservableEventSource<int> source = new();
        bool isLaterCalled = false;
        source.Event.AddObserver(_ => throw new FormatException("bad value"));
        source.Event.AddObserver(_ => isLaterCalled = true);

        Assert.That(async () => await source.NotifyAsync(1), Throws.TypeOf<FormatException>().With.Message.EqualTo("bad value"));
        Assert.That(isLaterCalled, Is.True);
    }

    [Test]
    public async Task ShouldThrowAnAggregateWhenMoreThanOneHandlerFails()
    {
        ObservableEventSource<int> source = new();
        source.Event.AddObserver(_ => throw new FormatException());
        source.Event.AddObserver(async _ =>
        {
            await Task.Yield();
            throw new InvalidOperationException();
        });

        AggregateException error = null;
        try
        {
            await source.NotifyAsync(1);
        }
        catch (AggregateException ex)
        {
            error = ex;
        }

        Assert.That(error, Is.Not.Null);
        Assert.That(error.InnerExceptions, Has.Count.EqualTo(2));
        Assert.That(error.InnerExceptions[0], Is.TypeOf<FormatException>());
        Assert.That(error.InnerExceptions[1], Is.TypeOf<InvalidOperationException>());
    }

    [Test]
    public void ShouldReportAHandlerThatReturnsANullTask()
    {
        ObservableEventSource<int> source = new();
        source.Event.AddObserver(_ => (Task)null);

        Assert.That(async () => await source.NotifyAsync(1), Throws.InvalidOperationException);
    }

    [Test]
    public async Task ShouldNotNotifyAnObserverAfterItIsRemoved()
    {
        ObservableEventSource<int> source = new();
        int unobserved = 0;
        int disposed = 0;
        int disposedAsync = 0;
        int kept = 0;
        EventObserver first = source.Event.AddObserver(_ => unobserved++);
        EventObserver second = source.Event.AddObserver(_ => disposed++);
        EventObserver third = source.Event.AddObserver(_ => disposedAsync++);
        source.Event.AddObserver(_ => kept++);

        first.Unobserve();
        second.Dispose();
        await third.DisposeAsync();
        first.Unobserve();
        await source.NotifyAsync(1);

        Assert.That(new[] { unobserved, disposed, disposedAsync, kept }, Is.EqualTo(new[] { 0, 0, 0, 1 }));
    }

    [Test]
    public async Task ShouldFinishAnEventWithTheObserversItStartedWith()
    {
        ObservableEventSource<int> source = new();
        EventObserver later = null;
        int laterCalls = 0;
        source.Event.AddObserver(_ => later.Unobserve());
        later = source.Event.AddObserver(_ => laterCalls++);

        await source.NotifyAsync(1);
        await source.NotifyAsync(2);

        Assert.That(laterCalls, Is.EqualTo(1));
    }

    [Test]
    public void ShouldStopNotifyingWhenCancelled()
    {
        ObservableEventSource<int> source = new();
        using CancellationTokenSource cancellation = new();
        bool isSecondCalled = false;
        source.Event.AddObserver(_ => cancellation.Cancel());
        source.Event.AddObserver(_ => isSecondCalled = true);

        Assert.That(async () => await source.NotifyAsync(1, cancellation.Token), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(isSecondCalled, Is.False);
    }

    [Test]
    public void ShouldRejectANullHandler()
    {
        ObservableEventSource<int> source = new();

        Assert.That(() => source.Event.AddObserver((Action<int>)null), Throws.ArgumentNullException);
        Assert.That(() => source.Event.AddObserver((Func<int, Task>)null), Throws.ArgumentNullException);
    }
}
