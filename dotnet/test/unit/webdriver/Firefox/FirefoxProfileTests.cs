// <copyright file="FirefoxProfileManagerTests.cs" company="Selenium Committers">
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

using System.IO;
using OpenQA.Selenium.Firefox;

namespace OpenQA.Selenium.Tests.Firefox;

[TestFixture]
public class FirefoxProfileTests
{
    private string sourceProfileDirectory;

    [SetUp]
    public void SetUp()
    {
        sourceProfileDirectory = Path.Combine(Path.GetTempPath(), "source-profile-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(sourceProfileDirectory);
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(sourceProfileDirectory, true);
    }

    [Test]
    public void ShouldKeepThePreferencesOfTheUserFileOfAnExistingProfile()
    {
        File.WriteAllLines(Path.Combine(sourceProfileDirectory, "user.js"), new[]
        {
            "// Written by hand, as users of named profiles do.",
            "user_pref(\"test.string\", \"plain\");",
            "user_pref(\"test.comma\", \"one, two\");",
            "user_pref(\"test.backslash\", \"C:\\\\Users\\\\test\");",
            "user_pref(\"test.boolean\", true);",
            "user_pref(\"test.integer\", 42);",
        });

        string[] written = WriteProfile(new FirefoxProfile(sourceProfileDirectory));

        Assert.That(written, Does.Contain("user_pref(\"test.string\", \"plain\");"));
        Assert.That(written, Does.Contain("user_pref(\"test.comma\", \"one, two\");"));
        Assert.That(written, Does.Contain("user_pref(\"test.backslash\", \"C:\\\\Users\\\\test\");"));
        Assert.That(written, Does.Contain("user_pref(\"test.boolean\", true);"));
        Assert.That(written, Does.Contain("user_pref(\"test.integer\", 42);"));
    }

    [Test]
    public void ShouldLetPreferencesSetInCodeOverrideTheUserFile()
    {
        File.WriteAllLines(Path.Combine(sourceProfileDirectory, "user.js"), new[] { "user_pref(\"test.string\", \"from file\");" });

        FirefoxProfile profile = new FirefoxProfile(sourceProfileDirectory);
        profile.SetPreference("test.string", "from code");
        string[] written = WriteProfile(profile);

        Assert.That(written, Does.Contain("user_pref(\"test.string\", \"from code\");"));
        Assert.That(written, Does.Not.Contain("user_pref(\"test.string\", \"from file\");"));
    }

    [Test]
    public void ShouldNotSetAStartupPageForTheBlankHomePage()
    {
        string[] written = WriteProfile(new FirefoxProfile());

        Assert.That(written, Does.Contain("user_pref(\"browser.startup.homepage\", \"about:blank\");"));
        Assert.That(written, Has.None.StartsWith("user_pref(\"browser.startup.page\""));
    }

    [Test]
    public void ShouldStartWithAHomePageSetInCode()
    {
        FirefoxProfile profile = new FirefoxProfile();
        profile.SetPreference("browser.startup.homepage", "https://example.com/");
        string[] written = WriteProfile(profile);

        Assert.That(written, Does.Contain("user_pref(\"browser.startup.page\", 1);"));
    }

    private static string[] WriteProfile(FirefoxProfile profile)
    {
        profile.WriteToDisk();
        try
        {
            return File.ReadAllLines(Path.Combine(profile.ProfileDirectory, "user.js"));
        }
        finally
        {
            profile.Clean();
        }
    }
}
