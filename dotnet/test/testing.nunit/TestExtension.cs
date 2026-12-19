// <copyright file="TestExtension.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium.Testing.NUnit;

/// <summary>
/// Finds the web extension that tests install. It adds an element to each page.
/// </summary>
public static class TestExtension
{
    /// <summary>
    /// The name of the extension, and the ID of the element that it adds.
    /// </summary>
    public const string Name = "webextensions-selenium-example";

    /// <summary>
    /// Finds a form of the extension.
    /// </summary>
    /// <param name="name">The name of a file or directory in common/extensions.</param>
    /// <returns>Its path.</returns>
    public static string GetPath(string name)
    {
        try
        {
            // The runfiles manifest only lists files, so find a directory through one that is in it.
            bool isDirectory = !Path.HasExtension(name);
            string path = Bazel.Runfiles.Create().Rlocation($"_main/common/extensions/{name}{(isDirectory ? "/manifest.json" : string.Empty)}");
            return isDirectory ? Path.GetDirectoryName(path) : path;
        }
        catch (FileNotFoundException)
        {
            return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "../../../../common/extensions", name));
        }
    }

    /// <summary>
    /// Copies the unsigned extension to a new directory, which the caller deletes. Chrome never finishes installing a
    /// directory of symbolic links, which is how Bazel provides test files.
    /// </summary>
    /// <returns>The path of the directory.</returns>
    public static string CopyDirectory()
    {
        string source = GetPath(Name);
        string target = Path.Combine(Path.GetTempPath(), "selenium-extension-" + Guid.NewGuid());
        foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
        {
            string copy = Path.Combine(target, Path.GetRelativePath(source, file));
            Directory.CreateDirectory(Path.GetDirectoryName(copy));
            File.WriteAllBytes(copy, File.ReadAllBytes(file));
        }

        return target;
    }
}
