// <copyright file="DriverTestFixture.cs" company="Selenium Committers">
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

using NUnit.Framework.Interfaces;
using OpenQA.Selenium.Support.UI;
using OpenQA.Selenium.Testing.NUnit.Environment;

namespace OpenQA.Selenium.Testing.NUnit;

public abstract class DriverTestFixture
{
    protected static UrlBuilder Urls => EnvironmentManager.Instance.WebServer.Urls;

    protected internal IWebDriver Driver { get; set; }

    public bool IsNativeEventsEnabled
    {
        get
        {
            if (Driver is IHasCapabilities capabilitiesDriver &&
                capabilitiesDriver.Capabilities.HasCapability(CapabilityType.HasNativeEvents) &&
                (bool)capabilitiesDriver.Capabilities.GetCapability(CapabilityType.HasNativeEvents))
            {
                return true;
            }

            return false;
        }
    }

    protected DriverFactory DriverFactory { get; private set; }

    [OneTimeSetUp]
    public async Task InitFixtureDriver()
    {
        DriverFactory = CreateDriverFactory();
        Driver = await CreateDriverInstanceAsync();
    }

    [OneTimeTearDown]
    public async Task DisposeFixtureDriver()
    {
        await CloseDriverAsync();
    }

    [TearDown]
    public async Task ResetOnError()
    {
        if (TestContext.CurrentContext.Result.Outcome == ResultState.Error)
        {
            await CreateFreshDriverAsync();
        }
    }

    protected virtual DriverFactory CreateDriverFactory()
    {
        return new DriverFactory(EnvironmentManager.Instance);
    }

    protected virtual void ConfigureDriverOptions(DriverOptions options)
    {
    }

    protected Task<IWebDriver> CreateDriverInstanceAsync(DriverOptions options = null, Action<DriverOptions> configureOptions = null)
    {
        return DriverFactory.CreateDriverAsync(options, configureOptions: driverOptions =>
        {
            ConfigureDriverOptions(driverOptions);
            configureOptions?.Invoke(driverOptions);
        });
    }

    protected internal async Task CloseDriverAsync()
    {
        if (Driver != null)
        {
            await Driver.DisposeAsync();
        }

        Driver = null;
    }

    protected internal async Task CreateFreshDriverAsync()
    {
        await CloseDriverAsync();
        Driver = await CreateDriverInstanceAsync();
    }

    /// <summary>
    /// Skips the current test if the session does not use WebDriver BiDi, as in a run over classic HTTP.
    /// </summary>
    protected void RequireBiDi()
    {
        if (((IHasCapabilities)Driver).Capabilities.GetCapability("webSocketUrl") is not string)
        {
            Assert.Ignore("This test needs a session that uses WebDriver BiDi");
        }
    }

    protected Task WaitForAsync(Func<Task<bool>> waitFunction, string timeoutMessage)
    {
        return WaitForAsync<bool>(waitFunction, timeoutMessage);
    }

    protected Task<T> WaitForAsync<T>(Func<Task<T>> waitFunction, string timeoutMessage)
    {
        return WaitForAsync(waitFunction, TimeSpan.FromSeconds(5), timeoutMessage);
    }

    protected Task<T> WaitForAsync<T>(Func<Task<T>> waitFunction, TimeSpan timeout, string timeoutMessage)
    {
        // Not bound to Driver: callers may wait on a local driver while the fixture driver is closed.
        var waiter = new DefaultWait<Func<Task<T>>>(waitFunction)
        {
            Timeout = timeout,
            PollingInterval = TimeSpan.FromMilliseconds(100),
            Message = $"Condition timed out: {timeoutMessage}",
        };

        waiter.IgnoreExceptionTypes(typeof(Exception));

        return waiter.UntilAsync(func => func());
    }
}
