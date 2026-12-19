// <copyright file="WebExtensionTests.cs" company="Selenium Committers">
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
using System.IO.Compression;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class WebExtensionTests : BiDiTestFixture
{
    private const string Archive = "UEsFBgAAAAAAAAAAAAAAAAAAAAAAAA==";

    private string directory;

    [SetUp]
    public void CreateExtension()
    {
        directory = Path.Combine(Path.GetTempPath(), "selenium-extension-" + Guid.NewGuid());
        Directory.CreateDirectory(Path.Combine(directory, "scripts"));
        File.WriteAllText(Path.Combine(directory, "manifest.json"), "{}");
        File.WriteAllText(Path.Combine(directory, "scripts", "content.js"), string.Empty);
        RemoteEnd.Answer("webExtension.install", new JsonObject { ["extension"] = "extension-1" });
    }

    [TearDown]
    public void DeleteExtension()
    {
        Directory.Delete(directory, true);
    }

    [Test]
    public async Task ShouldUploadADirectoryForARemoteChrome()
    {
        RemoteEnd.HttpValues["/se/file"] = "/uploads/extension";
        RemoteWebDriver driver = await CreateDriverAsync();

        WebExtension extension = await driver.InstallWebExtensionAsync(directory);

        Assert.That(extension.Id, Is.EqualTo("extension-1"));
        Assert.That(GetInstallation()["extensionData"].ToJsonString(), Is.EqualTo("""{"type":"path","path":"/uploads/extension"}"""));
        string name = Path.GetFileName(directory);
        string upload = (string)RemoteEnd.HttpCalls.Single(call => call.Path.EndsWith("/se/file")).Body["file"];
        Assert.That(GetFiles(upload), Is.EquivalentTo(new[] { name + "/manifest.json", name + "/scripts/content.js" }));
    }

    [Test]
    public async Task ShouldSendADirectoryToFirefoxAsAnArchive()
    {
        RemoteWebDriver driver = await CreateFirefoxDriverAsync();

        await driver.InstallWebExtensionAsync(directory);

        JsonNode data = GetInstallation()["extensionData"];
        Assert.That((string)data["type"], Is.EqualTo("base64"));
        Assert.That(GetFiles((string)data["value"]), Is.EquivalentTo(new[] { "manifest.json", "scripts/content.js" }));
    }

    [Test]
    public async Task ShouldSendAnArchiveAsItIs()
    {
        RemoteWebDriver driver = await CreateFirefoxDriverAsync();

        await driver.InstallWebExtensionFromBase64Async(Archive);

        Assert.That((string)GetInstallation()["extensionData"]["value"], Is.EqualTo(Archive));
        Assert.That(GetInstallation().ContainsKey("moz:permanent"), Is.False);
    }

    [Test]
    public async Task ShouldSendFirefoxOptions()
    {
        RemoteWebDriver driver = await CreateFirefoxDriverAsync();

        await driver.InstallWebExtensionFromBase64Async(Archive, new FirefoxWebExtensionOptions { IsPermanent = true, AllowsPrivateBrowsing = false });

        Assert.That((bool)GetInstallation()["moz:permanent"], Is.True);
        Assert.That((bool)GetInstallation()["moz:allowPrivateBrowsing"], Is.False);
    }

    [Test]
    public async Task ShouldUninstallAnExtension()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        await driver.UninstallWebExtensionAsync(new WebExtension("extension-1"));

        JsonObject parameters = RemoteEnd.BiDiCalls.Single(call => call.Method == "webExtension.uninstall").Parameters;
        Assert.That((string)parameters["extension"], Is.EqualTo("extension-1"));
    }

    [Test]
    public async Task ShouldUseTheClassicCommandsInFirefoxWithoutBiDi()
    {
        RemoteEnd.HttpValues["/moz/addon/install"] = "addon-1";
        RemoteEnd.BrowserName = "firefox";
        RemoteWebDriver driver = await CreateDriverAsync(new FirefoxOptions { UseWebSocketUrl = false });

        WebExtension extension = await driver.InstallWebExtensionFromBase64Async(Archive, new FirefoxWebExtensionOptions { IsPermanent = false });
        await driver.UninstallWebExtensionAsync(extension);

        HttpCall installation = RemoteEnd.HttpCalls.Single(call => call.Path.EndsWith("/moz/addon/install"));
        Assert.That((string)installation.Body["addon"], Is.EqualTo(Archive));
        Assert.That((bool)installation.Body["temporary"], Is.True);
        Assert.That((string)RemoteEnd.HttpCalls.Single(call => call.Path.EndsWith("/moz/addon/uninstall")).Body["id"], Is.EqualTo("addon-1"));
    }

    [Test]
    public async Task ShouldFailInChromeWithoutBiDi()
    {
        RemoteWebDriver driver = await CreateDriverAsync(new ChromeOptions { UseWebSocketUrl = false });

        Assert.That(async () => await driver.InstallWebExtensionAsync(directory), Throws.InstanceOf<WebDriverException>().With.Message.Contains("WebDriver BiDi"));
    }

    [Test]
    public async Task ShouldRejectOptionsForAnotherBrowser()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        Assert.That(async () => await driver.InstallWebExtensionAsync(directory, new FirefoxWebExtensionOptions()), Throws.ArgumentException);
    }

    [Test]
    public async Task ShouldRejectAnExtensionThatCannotBeRead()
    {
        RemoteWebDriver driver = await CreateDriverAsync();

        Assert.That(async () => await driver.InstallWebExtensionAsync(Path.Combine(directory, "missing")), Throws.ArgumentException);
        Assert.That(async () => await driver.InstallWebExtensionFromBase64Async("not base64!"), Throws.ArgumentException);
    }

    private static IEnumerable<string> GetFiles(string archive)
    {
        using ZipArchive zip = new(new MemoryStream(Convert.FromBase64String(archive)));
        return zip.Entries.Select(entry => entry.FullName).ToArray();
    }

    private Task<RemoteWebDriver> CreateFirefoxDriverAsync()
    {
        RemoteEnd.BrowserName = "firefox";
        return CreateDriverAsync(new FirefoxOptions());
    }

    private JsonObject GetInstallation()
    {
        return RemoteEnd.BiDiCalls.Single(call => call.Method == "webExtension.install").Parameters;
    }
}
