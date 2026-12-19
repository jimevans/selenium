// <copyright file="RemoteWebDriverSpecificTests.cs" company="Selenium Committers">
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

using System;
using System.Threading.Tasks;
using NUnit.Framework;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Testing.NUnit;
using OpenQA.Selenium.Testing.NUnit.Environment;

namespace OpenQA.Selenium.Remote;

[TestFixture]
public class RemoteWebDriverSpecificTests : DriverTestFixture
{
    private const string LoremIpsumText = "lorem ipsum dolor sit amet";
    private const string FileHtml = "<div>" + LoremIpsumText + "</div>";
    private System.IO.FileInfo testFile;

    [OneTimeSetUp]
    public void Setup()
    {
        CreateTempFile(FileHtml);
    }

    [OneTimeTearDown]
    public void Teardown()
    {
        if (testFile != null && testFile.Exists)
        {
            testFile.Delete();
        }
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    public async Task ShouldBeAbleToCreateRemoteWebDriverWithNoSlashAtEndOfUri()
    {
        await CloseDriverAsync();
        DriverOptions options = OperatingSystem.IsWindows() ? new EdgeOptions() : new ChromeOptions();
        RemoteWebDriver noSlashDriver = await RemoteWebDriver.CreateAsync(RemoteSeleniumServer.ServerUri, options);
        await noSlashDriver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        await noSlashDriver.QuitAsync();
    }

    [Test]
    public async Task ShouldBeAbleToSendFileToRemoteServer()
    {
        IAllowsFileDetection fileDetectionDriver = Driver as IAllowsFileDetection;
        if (fileDetectionDriver == null)
        {
            Assert.That(Driver, Is.InstanceOf<IAllowsFileDetection>(), "driver does not support file detection. This should not be");
        }

        fileDetectionDriver.FileDetector = new LocalFileDetector();

        await Driver.Navigate().GoToUrlAsync(Urls.UploadPage);
        IWebElement uploadElement = await Driver.FindElementAsync(By.Id("upload"));
        await uploadElement.SendKeysAsync(testFile.FullName);
        await (await Driver.FindElementAsync(By.Id("go"))).SubmitAsync();

        await Driver.SwitchTo().FrameAsync("upload_target");

        IWebElement body = await Driver.FindElementAsync(By.XPath("//body"));
        Assert.That(await body.GetTextAsync(), Is.EqualTo(LoremIpsumText), "Page source is: " + await Driver.GetPageSourceAsync());
        await Driver.SwitchTo().DefaultContentAsync();
        uploadElement = await Driver.FindElementAsync(By.Id("upload"));
        Console.WriteLine(await uploadElement.GetTextAsync());
    }

    private void CreateTempFile(string content)
    {
        string testFileName = System.IO.Path.Combine(EnvironmentManager.Instance.CurrentDirectory, "webdriver.tmp");
        testFile = new System.IO.FileInfo(testFileName);
        if (testFile.Exists)
        {
            testFile.Delete();
        }
        System.IO.StreamWriter testFileWriter = testFile.CreateText();
        testFileWriter.WriteLine(content);
        testFileWriter.Close();
    }
}
