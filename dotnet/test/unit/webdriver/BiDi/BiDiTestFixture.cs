// <copyright file="BiDiTestFixture.cs" company="Selenium Committers">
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

using System.Threading.Tasks;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

/// <summary>
/// Gives each test a remote end of its own, and ends any session started through <see cref="CreateDriverAsync"/>.
/// </summary>
public abstract class BiDiTestFixture
{
    private readonly List<RemoteWebDriver> drivers = [];

    /// <summary>
    /// Gets the remote end of the current test.
    /// </summary>
    protected FakeRemoteEnd RemoteEnd { get; private set; }

    [SetUp]
    public async Task StartRemoteEndAsync()
    {
        this.RemoteEnd = await FakeRemoteEnd.StartAsync();
    }

    [TearDown]
    public async Task StopRemoteEndAsync()
    {
        foreach (RemoteWebDriver driver in this.drivers)
        {
            await driver.DisposeAsync();
        }

        this.drivers.Clear();
        await this.RemoteEnd.DisposeAsync();
    }

    protected async Task<RemoteWebDriver> CreateDriverAsync(DriverOptions options = null, TimeSpan? commandTimeout = null)
    {
        RemoteWebDriver driver = await RemoteWebDriver.CreateAsync(this.RemoteEnd.Address, options ?? new ChromeOptions(), commandTimeout);
        this.drivers.Add(driver);
        return driver;
    }
}
