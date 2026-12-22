// <copyright file="IgnoreBrowserAttribute.cs" company="Selenium Committers">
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
using NUnit.Framework.Internal;
using OpenQA.Selenium.Testing.NUnit.Environment;

namespace OpenQA.Selenium.Testing.NUnit;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
public class IgnoreBrowserAttribute(Browser browser) : NUnitAttribute, IApplyToTest
{
    public IgnoreBrowserAttribute(Browser browser, string reason)
        : this(browser)
    {
        Reason = reason;
    }

    public Browser Value { get; } = browser;

    public string Reason { get; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the test only fails over classic HTTP, and so runs over WebDriver BiDi.
    /// </summary>
    public bool OnlyOverClassicHttp { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the test only fails over WebDriver BiDi, and so runs over classic HTTP.
    /// </summary>
    public bool OnlyOverBiDi { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the test only fails in remote Bazel builds, and so runs locally.
    /// </summary>
    public bool OnlyInRemoteBuilds { get; set; }

    public void ApplyToTest(Test test)
    {
        if (test.RunState != RunState.NotRunnable)
        {
            IgnoreBrowserAttribute[] ignoreAttributes;
            if (test.IsSuite)
            {
                ignoreAttributes = test.TypeInfo.GetCustomAttributes<IgnoreBrowserAttribute>(true);
            }
            else
            {
                ignoreAttributes = test.Method.GetCustomAttributes<IgnoreBrowserAttribute>(true);
            }

            foreach (IgnoreBrowserAttribute browserToIgnoreAttr in ignoreAttributes)
            {
                if (browserToIgnoreAttr != null
                    && IgnoreTestForBrowser(browserToIgnoreAttr.Value)
                    && (!browserToIgnoreAttr.OnlyOverClassicHttp || EnvironmentManager.UsesClassicHttp)
                    && (!browserToIgnoreAttr.OnlyOverBiDi || !EnvironmentManager.UsesClassicHttp)
                    && (!browserToIgnoreAttr.OnlyInRemoteBuilds || IsRemoteBuild))
                {
                    string protocol = browserToIgnoreAttr.OnlyOverClassicHttp ? " over classic HTTP." : browserToIgnoreAttr.OnlyOverBiDi ? " over WebDriver BiDi." : ".";
                    if (browserToIgnoreAttr.OnlyInRemoteBuilds)
                    {
                        protocol = " in remote builds" + protocol;
                    }

                    string ignoreReason = "Ignoring browser " + EnvironmentManager.Instance.Browser.ToString() + protocol;
                    if (!string.IsNullOrEmpty(browserToIgnoreAttr.Reason))
                    {
                        ignoreReason = ignoreReason + " " + browserToIgnoreAttr.Reason;
                    }

                    test.RunState = RunState.Ignored;
                    test.Properties.Set(PropertyNames.SkipReason, ignoreReason);
                }
            }
        }
    }

    // The remote Bazel configuration sets this for every test, as Java's tests also expect.
    private static bool IsRemoteBuild
    {
        get { return System.Environment.GetEnvironmentVariable("REMOTE_BUILD") == "1"; }
    }

    private bool IgnoreTestForBrowser(Browser browserToIgnore)
    {
        return browserToIgnore.Equals(EnvironmentManager.Instance.Browser) || browserToIgnore.Equals(Browser.All) || IsRemoteInstanceOfBrowser(browserToIgnore);
    }

    private bool IsRemoteInstanceOfBrowser(Browser desiredBrowser)
    {
        bool isRemoteInstance = false;
        switch (desiredBrowser)
        {
            case Browser.IE:
                if (EnvironmentManager.Instance.RemoteCapabilities == "internet explorer")
                {
                    isRemoteInstance = true;
                }
                break;

            case Browser.Firefox:
                if (EnvironmentManager.Instance.RemoteCapabilities == "firefox")
                {
                    isRemoteInstance = true;
                }
                break;

            case Browser.Chrome:
                if (EnvironmentManager.Instance.RemoteCapabilities == "chrome")
                {
                    isRemoteInstance = true;
                }
                break;
            case Browser.Edge:
                if (EnvironmentManager.Instance.RemoteCapabilities == "MicrosoftEdge")
                {
                    isRemoteInstance = true;
                }
                break;
        }
        return isRemoteInstance;
    }
}
