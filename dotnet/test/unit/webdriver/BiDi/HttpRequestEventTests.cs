// <copyright file="HttpRequestEventTests.cs" company="Selenium Committers">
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
public class HttpRequestEventTests : BiDiTestFixture
{
    [Test]
    public async Task ShouldSendTheHeadersAnAsynchronousHandlerAdds()
    {
        using HttpCommandExecutor executor = new(RemoteEnd.Address, TimeSpan.FromSeconds(30));
        executor.SendingRemoteHttpRequest.AddObserver(async request =>
        {
            await Task.Yield();
            request.AddHeader("X-Test", "added");
        });

        await executor.ExecuteAsync(new Command(null, DriverCommand.Status, null));

        HttpCall call = RemoteEnd.HttpCalls.Single(call => call.Path == "/status");
        Assert.That(call.Headers["X-Test"], Is.EqualTo("added"));
    }

    [Test]
    public void ShouldThrowWhatAHandlerThrowsAndNotSendTheRequest()
    {
        using HttpCommandExecutor executor = new(RemoteEnd.Address, TimeSpan.FromSeconds(30));
        executor.SendingRemoteHttpRequest.AddObserver(async _ =>
        {
            await Task.Yield();
            throw new FormatException("bad header");
        });

        Assert.That(
            async () => await executor.ExecuteAsync(new Command(null, DriverCommand.Status, null)),
            Throws.TypeOf<FormatException>().With.Message.EqualTo("bad header"));
        Assert.That(RemoteEnd.HttpCalls.Any(call => call.Path == "/status"), Is.False);
    }
}
