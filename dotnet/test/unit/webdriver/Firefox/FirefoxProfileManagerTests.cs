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
public class FirefoxProfileManagerTests
{
    private string profilesDirectory;

    [SetUp]
    public void SetUp()
    {
        profilesDirectory = Path.Combine(Path.GetTempPath(), "profile-manager-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(profilesDirectory);
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(profilesDirectory, true);
    }

    [Test]
    public void ShouldListTheProfilesOfTheProfilesFile()
    {
        WriteProfilesFile(Path.Combine(profilesDirectory, "elsewhere"));

        FirefoxProfileManager manager = new FirefoxProfileManager(profilesDirectory);

        Assert.That(manager.ExistingProfiles, Is.EquivalentTo(new[] { "default", "work" }));
    }

    [Test]
    public void ShouldGetANamedProfileWithARelativePath()
    {
        string profileFolder = Path.Combine(profilesDirectory, "Profiles", "abc.default");
        WriteProfilesFile(Path.Combine(profilesDirectory, "elsewhere"));

        AssertProfileComesFrom(new FirefoxProfileManager(profilesDirectory).GetProfile("default"), profileFolder);
    }

    [Test]
    public void ShouldGetANamedProfileWithAnAbsolutePath()
    {
        string profileFolder = Path.Combine(profilesDirectory, "elsewhere");
        WriteProfilesFile(profileFolder);

        AssertProfileComesFrom(new FirefoxProfileManager(profilesDirectory).GetProfile("work"), profileFolder);
    }

    [Test]
    public void ShouldListNoProfilesWithoutAProfilesFile()
    {
        FirefoxProfileManager manager = new FirefoxProfileManager(profilesDirectory);

        Assert.That(manager.ExistingProfiles, Is.Empty);
        Assert.That(manager.GetProfile("default"), Is.Null);
    }

    [Test]
    public void ShouldReturnNullForInvalidProfileName()
    {
        WriteProfilesFile(Path.Combine(profilesDirectory, "elsewhere"));

        FirefoxProfile profile = new FirefoxProfileManager(profilesDirectory).GetProfile("ThisIsMyBogusProfileName");
        Assert.That(profile, Is.Null);
    }

    [Test]
    public void ShouldReturnNullForNullProfileName()
    {
        WriteProfilesFile(Path.Combine(profilesDirectory, "elsewhere"));

        FirefoxProfile profile = new FirefoxProfileManager(profilesDirectory).GetProfile(null);
        Assert.That(profile, Is.Null);
    }

    [Test]
    public void ShouldReturnNullForEmptyProfileName()
    {
        WriteProfilesFile(Path.Combine(profilesDirectory, "elsewhere"));

        FirefoxProfile profile = new FirefoxProfileManager(profilesDirectory).GetProfile(string.Empty);
        Assert.That(profile, Is.Null);
    }

    [Test]
    public void ShouldRejectANullDirectory()
    {
        Assert.That(() => new FirefoxProfileManager(null), Throws.ArgumentNullException);
    }

    // Laid out as Firefox writes it, with sections that are not profiles.
    private void WriteProfilesFile(string absoluteProfileFolder)
    {
        File.WriteAllText(Path.Combine(profilesDirectory, "profiles.ini"), $"""
            [Install4F96D1932A9F858E]
            Default=Profiles/abc.default
            Locked=1

            [Profile1]
            Name=work
            IsRelative=0
            Path={absoluteProfileFolder}

            [Profile0]
            Name=default
            IsRelative=1
            Path=Profiles/abc.default
            Default=1

            [General]
            StartWithLastProfile=1
            Version=2

            """);
    }

    private static void AssertProfileComesFrom(FirefoxProfile profile, string profileFolder)
    {
        Directory.CreateDirectory(profileFolder);
        File.WriteAllText(Path.Combine(profileFolder, "marker.txt"), profileFolder);
        Assert.That(profile, Is.Not.Null);

        profile.WriteToDisk();
        try
        {
            Assert.That(File.ReadAllText(Path.Combine(profile.ProfileDirectory, "marker.txt")), Is.EqualTo(profileFolder));
        }
        finally
        {
            profile.Clean();
        }
    }
}
