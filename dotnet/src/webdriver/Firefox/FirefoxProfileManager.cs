// <copyright file="FirefoxProfileManager.cs" company="Selenium Committers">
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

using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using OpenQA.Selenium.Firefox.Internal;

namespace OpenQA.Selenium.Firefox;

/// <summary>
/// Allows the user to enumerate and access existing named Firefox profiles.
/// </summary>
public class FirefoxProfileManager
{
    private readonly Dictionary<string, string> profiles = new Dictionary<string, string>();

    /// <summary>
    /// Initializes a new instance of the <see cref="FirefoxProfileManager"/> class, reading the
    /// profiles of the current user's Firefox installation.
    /// </summary>
    public FirefoxProfileManager()
        : this(GetApplicationDataDirectory())
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FirefoxProfileManager"/> class, reading the
    /// profiles listed in the <c>profiles.ini</c> file of a given directory.
    /// </summary>
    /// <param name="profilesDirectory">The directory containing the <c>profiles.ini</c> file. Relative
    /// profile paths in the file are resolved against it.</param>
    /// <exception cref="ArgumentNullException">If <paramref name="profilesDirectory"/> is <see langword="null"/>.</exception>
    public FirefoxProfileManager(string profilesDirectory)
    {
        if (profilesDirectory is null)
        {
            throw new ArgumentNullException(nameof(profilesDirectory));
        }

        this.ReadProfiles(profilesDirectory);
    }

    /// <summary>
    /// Gets a <see cref="ReadOnlyCollection{T}"/> containing <see cref="FirefoxProfile">FirefoxProfiles</see>
    /// representing the existing named profiles for Firefox.
    /// </summary>
    public ReadOnlyCollection<string> ExistingProfiles => new List<string>(this.profiles.Keys).AsReadOnly();

    /// <summary>
    /// Gets a <see cref="FirefoxProfile"/> with a given name.
    /// </summary>
    /// <param name="profileName">The name of the profile to get.</param>
    /// <returns>A <see cref="FirefoxProfile"/> with a given name.
    /// Returns <see langword="null"/> if no profile with the given name exists.</returns>
    public FirefoxProfile? GetProfile(string? profileName)
    {
        if (profileName is not null && this.profiles.TryGetValue(profileName, out string? profile))
        {
            return new FirefoxProfile(profile);
        }

        return null;
    }

    private static string GetApplicationDataDirectory()
    {
        // Environment.OSVersion.Platform reports Unix on macOS under .NET Core, so it can't tell
        // the two apart, and ApplicationData is not where Firefox keeps its profiles outside Windows.
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mozilla", "Firefox");
        }

        string homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            return Path.Combine(homeDirectory, "Library", "Application Support", "Firefox");
        }

        // Since Firefox 147, profiles are under the XDG configuration directory, unless the old
        // directory is already in use, so look for the profile list where it actually is.
        string legacyDirectory = Path.Combine(homeDirectory, ".mozilla", "firefox");
        if (File.Exists(Path.Combine(legacyDirectory, "profiles.ini")))
        {
            return legacyDirectory;
        }

        // The XDG specification says to ignore a relative path in the variable.
        string? configDirectory = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        if (string.IsNullOrEmpty(configDirectory) || !Path.IsPathRooted(configDirectory))
        {
            configDirectory = Path.Combine(homeDirectory, ".config");
        }

        return Path.Combine(configDirectory, "mozilla", "firefox");
    }

    private void ReadProfiles(string appDataDirectory)
    {
        string profilesIniFile = Path.Combine(appDataDirectory, "profiles.ini");
        if (File.Exists(profilesIniFile))
        {
            IniFileReader reader = new IniFileReader(profilesIniFile);
            ReadOnlyCollection<string> sectionNames = reader.SectionNames;
            foreach (string sectionName in sectionNames)
            {
                if (sectionName.StartsWith("profile", StringComparison.OrdinalIgnoreCase))
                {
                    string name = reader.GetValue(sectionName, "name");
                    bool isRelative = reader.GetValue(sectionName, "isrelative") == "1";
                    string profilePath = reader.GetValue(sectionName, "path");
                    string fullPath;
                    if (isRelative)
                    {
                        fullPath = Path.Combine(appDataDirectory, profilePath);
                    }
                    else
                    {
                        fullPath = profilePath;
                    }

                    this.profiles.Add(name, fullPath);
                }
            }
        }
    }
}
