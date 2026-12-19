// <copyright file="UploadTests.cs" company="Selenium Committers">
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

using OpenQA.Selenium.Testing.NUnit.Environment;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class UploadTests : DriverTestFixture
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
    public async Task ShouldAllowFileUploading()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.UploadPage);
        await (await Driver.FindElementAsync(By.Id("upload"))).SendKeysAsync(testFile.FullName);
        await (await Driver.FindElementAsync(By.Id("go"))).SubmitAsync();

        await Driver.SwitchTo().FrameAsync("upload_target");

        IWebElement body = null;
        await WaitForAsync(async () =>
        {
            body = await Driver.FindElementAsync(By.CssSelector("body"));
            return (await body.GetTextAsync()).Contains(LoremIpsumText);
        }, "Page source is: " + await Driver.GetPageSourceAsync());
        Assert.That(await body.GetTextAsync(), Is.EqualTo(LoremIpsumText), "Page source is: " + await Driver.GetPageSourceAsync());
    }

    [Test]
    public async Task CleanFileInput()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.UploadPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("upload"));
        await element.SendKeysAsync(testFile.FullName);
        await element.ClearAsync();
        Assert.That(await element.GetAttributeAsync("value"), Is.Empty);
    }

    [Test]
    public async Task ClickFileInput()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.UploadPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("upload"));
        Assert.That(async () => await element.ClickAsync(), Throws.InstanceOf<WebDriverException>());
    }

    [Test]
    public async Task UploadingWithHiddenFileInput()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("upload_invisible.html"));
        await (await Driver.FindElementAsync(By.Id("upload"))).SendKeysAsync(testFile.FullName);
        await (await Driver.FindElementAsync(By.Id("go"))).ClickAsync();

        // Uploading files across a network may take a while, even if they're really small
        IWebElement label = await Driver.FindElementAsync(By.Id("upload_label"));
        await Driver.SwitchTo().FrameAsync("upload_target");

        IWebElement body = null;
        await WaitForAsync(async () =>
        {
            body = await Driver.FindElementAsync(By.XPath("//body"));
            return (await body.GetTextAsync()).Contains(LoremIpsumText);
        }, "Page source is: " + await Driver.GetPageSourceAsync());
        Assert.That(await body.GetTextAsync(), Is.EqualTo(LoremIpsumText), "Page source is: " + await Driver.GetPageSourceAsync());

    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    public async Task ShouldAllowFileUploadingUsingTransparentUploadElement()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.TransparentUploadPage);
        await (await Driver.FindElementAsync(By.Id("upload"))).SendKeysAsync(testFile.FullName);
        await (await Driver.FindElementAsync(By.Id("go"))).SubmitAsync();

        await Driver.SwitchTo().FrameAsync("upload_target");

        IWebElement body = null;
        await WaitForAsync(async () =>
        {
            body = await Driver.FindElementAsync(By.XPath("//body"));
            return (await body.GetTextAsync()).Contains(LoremIpsumText);
        }, "Page source is: " + await Driver.GetPageSourceAsync());
        Assert.That(await body.GetTextAsync(), Is.EqualTo(LoremIpsumText), "Page source is: " + await Driver.GetPageSourceAsync());
        await Driver.Navigate().GoToUrlAsync("about:blank");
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
