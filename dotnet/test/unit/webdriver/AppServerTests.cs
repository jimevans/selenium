// <copyright file="AppServerTests.cs" company="Selenium Committers">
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

using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using OpenQA.Selenium.Testing.WebServer;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class AppServerTests
{
    [Test]
    public async Task ShouldHoldItsPortsOnBothLoopbackAddresses()
    {
        if (!CanUse(IPAddress.IPv6Loopback))
        {
            Assert.Ignore("This machine has no IPv6 loopback address");
        }

        await using AppServer server = new();
        (string httpUrl, string httpsUrl) = await server.StartAsync();

        // Browsers may resolve "localhost" to either address, so no other process may be able to take one of them.
        foreach (string url in new[] { httpUrl, httpsUrl })
        {
            foreach (IPAddress address in new[] { IPAddress.Loopback, IPAddress.IPv6Loopback })
            {
                using TcpClient client = new(address.AddressFamily);
                Assert.That(async () => await client.ConnectAsync(address, new Uri(url).Port), Throws.Nothing, $"{url} on {address}");
            }
        }
    }

    private static bool CanUse(IPAddress address)
    {
        try
        {
            using Socket socket = new(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            socket.Bind(new IPEndPoint(address, 0));
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }
}
