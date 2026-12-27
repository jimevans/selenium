// <copyright file="FormHandlingTests.cs" company="Selenium Committers">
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
public class FormHandlingTests : DriverTestFixture
{
    [Test]
    public async Task ShouldClickOnSubmitInputElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await (await Driver.FindElementAsync(By.Id("submitButton"))).ClickAsync();
        await WaitForAsync(TitleToBe("We Arrive Here"), "Browser title is not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task ClickingOnUnclickableElementsDoesNothing()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await (await Driver.FindElementAsync(By.XPath("//body"))).ClickAsync();
    }

    [Test]
    public async Task ShouldBeAbleToClickImageButtons()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await (await Driver.FindElementAsync(By.Id("imageButton"))).ClickAsync();
        await WaitForAsync(TitleToBe("We Arrive Here"), "Browser title is not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task ShouldBeAbleToSubmitForms()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await (await Driver.FindElementAsync(By.Name("login"))).SubmitAsync();
        await WaitForAsync(TitleToBe("We Arrive Here"), "Browser title is not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task ShouldNotBeAbleToSubmitAFormThatDoesNotExist()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Name("SearchableText"));
        Assert.That(async () => await element.SubmitAsync(), Throws.InstanceOf<UnsupportedOperationException>().With.Message.EqualTo("To submit an element, it must be nested inside a form element"));
    }

    [Test]
    public async Task ShouldSubmitAFormWhenAnyInputElementWithinThatFormIsSubmitted()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await (await Driver.FindElementAsync(By.Id("checky"))).SubmitAsync();
        await WaitForAsync(TitleToBe("We Arrive Here"), "Browser title is not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task ShouldSubmitAFormWhenAnyElementWithinThatFormIsSubmitted()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await (await Driver.FindElementAsync(By.XPath("//form/p"))).SubmitAsync();
        await WaitForAsync(TitleToBe("We Arrive Here"), "Browser title is not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task ShouldSubmitAFormWithIdSubmit()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await (await Driver.FindElementAsync(By.Id("submit"))).SubmitAsync();
        await WaitForAsync(TitleToBe("We Arrive Here"), "Browser title is not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "Does not work")]
    public async Task ShouldSubmitAFormWithNameSubmit()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        await (await Driver.FindElementAsync(By.Name("submit"))).SubmitAsync();
        await WaitForAsync(TitleToBe("We Arrive Here"), "Browser title is not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task ShouldNotBeAbleToSubmitAnInputOutsideAForm()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        Assert.That(async () => await (await Driver.FindElementAsync(By.Name("SearchableText"))).SubmitAsync(), Throws.InstanceOf<UnsupportedOperationException>());
    }

    [Test]
    public async Task ShouldBeAbleToEnterTextIntoATextAreaBySettingItsValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement textarea = await Driver.FindElementAsync(By.Id("keyUpArea"));
        string cheesey = "Brie and cheddar";
        await textarea.SendKeysAsync(cheesey);
        Assert.That(await textarea.GetAttributeAsync("value"), Is.EqualTo(cheesey));
    }

    [Test]
    public async Task SendKeysKeepsCapitalization()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement textarea = await Driver.FindElementAsync(By.Id("keyUpArea"));
        string cheesey = "BrIe And CheDdar";
        await textarea.SendKeysAsync(cheesey);
        Assert.That(await textarea.GetAttributeAsync("value"), Is.EqualTo(cheesey));
    }

    [Test]
    [IgnoreBrowser(Browser.Firefox, "Over classic HTTP, geckodriver types \"\\n\" as a character rather than pressing Enter, so the form is not submitted", OnlyOverClassicHttp = true)]
    public async Task ShouldSubmitAFormUsingTheNewlineLiteral()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement nestedForm = await Driver.FindElementAsync(By.Id("nested_form"));
        IWebElement input = await nestedForm.FindElementAsync(By.Name("x"));
        await input.SendKeysAsync("\n");

        await WaitForAsync(TitleToBe("We Arrive Here"), "Browser title is not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
        Assert.That(await Driver.GetUrlAsync(), Does.EndWith("?x=name"));
    }

    [Test]
    public async Task ShouldSubmitAFormUsingTheEnterKey()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement nestedForm = await Driver.FindElementAsync(By.Id("nested_form"));
        IWebElement input = await nestedForm.FindElementAsync(By.Name("x"));
        await input.SendKeysAsync(Keys.Enter);

        await WaitForAsync(TitleToBe("We Arrive Here"), "Browser title is not 'We Arrive Here'");
        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
        Assert.That(await Driver.GetUrlAsync(), Does.EndWith("?x=name"));
    }

    [Test]
    public async Task ShouldEnterDataIntoFormFields()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        IWebElement element = await Driver.FindElementAsync(By.XPath("//form[@name='someForm']/input[@id='username']"));
        String originalValue = await element.GetAttributeAsync("value");
        Assert.That(originalValue, Is.EqualTo("change"));

        await element.ClearAsync();
        await element.SendKeysAsync("some text");

        element = await Driver.FindElementAsync(By.XPath("//form[@name='someForm']/input[@id='username']"));
        String newFormValue = await element.GetAttributeAsync("value");
        Assert.That(newFormValue, Is.EqualTo("some text"));
    }

    [Test]
    public async Task ShouldBeAbleToAlterTheContentsOfAFileUploadInputElement()
    {
        string testFileName = string.Format("test-{0}.txt", Guid.NewGuid().ToString("D"));
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement uploadElement = await Driver.FindElementAsync(By.Id("upload"));
        Assert.That(await uploadElement.GetAttributeAsync("value"), Is.Null.Or.Empty);

        string filePath = System.IO.Path.Combine(EnvironmentManager.Instance.CurrentDirectory, testFileName);
        System.IO.FileInfo inputFile = new System.IO.FileInfo(filePath);
        System.IO.StreamWriter inputFileWriter = inputFile.CreateText();
        inputFileWriter.WriteLine("Hello world");
        inputFileWriter.Close();

        await uploadElement.SendKeysAsync(inputFile.FullName);

        string uploadElementValue = await uploadElement.GetAttributeAsync("value");
        System.IO.FileInfo outputFile = new System.IO.FileInfo(uploadElementValue.Replace('\\', System.IO.Path.DirectorySeparatorChar));
        Assert.That(inputFile.Name, Is.EqualTo(outputFile.Name));
        inputFile.Delete();
    }

    [Test]
    public async Task ShouldBeAbleToSendKeysToAFileUploadInputElementInAnXhtmlDocument()
    {
        // IE before 9 doesn't handle pages served with an XHTML content type, and just prompts for to
        // download it
        if (await TestUtilities.IsOldIE(Driver))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlFormPage);
        IWebElement uploadElement = await Driver.FindElementAsync(By.Id("file"));
        Assert.That(await uploadElement.GetAttributeAsync("value"), Is.Empty);

        string testFileName = string.Format("test-{0}.txt", Guid.NewGuid().ToString("D"));
        string filePath = System.IO.Path.Combine(EnvironmentManager.Instance.CurrentDirectory, testFileName);
        System.IO.FileInfo inputFile = new System.IO.FileInfo(filePath);
        System.IO.StreamWriter inputFileWriter = inputFile.CreateText();
        inputFileWriter.WriteLine("Hello world");
        inputFileWriter.Close();

        await uploadElement.SendKeysAsync(inputFile.FullName);

        string uploadElementValue = await uploadElement.GetAttributeAsync("value");
        System.IO.FileInfo outputFile = new System.IO.FileInfo(uploadElementValue.Replace('\\', System.IO.Path.DirectorySeparatorChar));
        Assert.That(outputFile.Name, Is.EqualTo(inputFile.Name));
        inputFile.Delete();
    }

    [Test]
    [IgnoreBrowser(Browser.Safari, "Driver does not allow uploading same file multiple times.")]
    public async Task ShouldBeAbleToUploadTheSameFileTwice()
    {
        string testFileName = string.Format("test-{0}.txt", Guid.NewGuid().ToString("D"));
        string filePath = System.IO.Path.Combine(EnvironmentManager.Instance.CurrentDirectory, testFileName);
        System.IO.FileInfo inputFile = new System.IO.FileInfo(filePath);
        System.IO.StreamWriter inputFileWriter = inputFile.CreateText();
        inputFileWriter.WriteLine("Hello world");
        inputFileWriter.Close();

        for (int i = 0; i < 2; ++i)
        {
            await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
            IWebElement uploadElement = await Driver.FindElementAsync(By.Id("upload"));
            Assert.That(await uploadElement.GetAttributeAsync("value"), Is.Null.Or.EqualTo(string.Empty));

            await uploadElement.SendKeysAsync(inputFile.FullName);
            await uploadElement.SubmitAsync();

            // Explicitly wait next page to be loaded, Firefox is not handling elements submitting
            await WaitForAsync(async () => (await Driver.GetUrlAsync()).EndsWith("resultPage.html"), "We are not redirected to the resultPage after submitting web element");
        }

        inputFile.Delete();
        // If we get this far, then we're all good.
    }

    [Test]
    public async Task SendingKeyboardEventsShouldAppendTextInInputs()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("working"));
        await element.SendKeysAsync("Some");
        String value = await element.GetAttributeAsync("value");
        Assert.That(value, Is.EqualTo("Some"));

        await element.SendKeysAsync(" text");
        value = await element.GetAttributeAsync("value");
        Assert.That(value, Is.EqualTo("Some text"));
    }

    [Test]
    public async Task SendingKeyboardEventsShouldAppendTextInInputsWithExistingValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("inputWithText"));
        await element.SendKeysAsync(". Some text");
        string value = await element.GetAttributeAsync("value");

        Assert.That(value, Is.EqualTo("Example text. Some text"));
    }

    [Test]
    public async Task SendingKeyboardEventsShouldAppendTextInTextAreas()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("withText"));

        await element.SendKeysAsync(". Some text");
        String value = await element.GetAttributeAsync("value");

        Assert.That(value, Is.EqualTo("Example text. Some text"));
    }

    [Test]
    public async Task EmptyTextBoxesShouldReturnAnEmptyStringNotNull()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement emptyTextBox = await Driver.FindElementAsync(By.Id("working"));
        Assert.That(await emptyTextBox.GetAttributeAsync("value"), Is.Empty);

        IWebElement emptyTextArea = await Driver.FindElementAsync(By.Id("emptyTextArea"));
        Assert.That(await emptyTextBox.GetAttributeAsync("value"), Is.Empty);
    }

    [Test]
    public async Task HandleFormWithJavascriptAction()
    {
        string url = Urls.WhereIs("form_handling_js_submit.html");
        await Driver.Navigate().GoToUrlAsync(url);
        IWebElement element = await Driver.FindElementAsync(By.Id("theForm"));
        await element.SubmitAsync();
        IAlert alert = await WaitForAsync<IAlert>(async () =>
        {
            try
            {
                return await Driver.SwitchTo().AlertAsync();
            }
            catch (NoAlertPresentException)
            {
                return null;
            }
        }, "No alert found before timeout.");

        string text = await alert.GetTextAsync();
        await alert.DismissAsync();

        // The form is submitted once the alert has closed, and its page must not arrive during the next test.
        await WaitForAsync(async () => (await Driver.GetUrlAsync()).Contains("submitted_page.html"), "The form was not submitted");

        Assert.That(text, Is.EqualTo("Tasty cheese"));
    }

    [Test]
    public async Task ShouldWaitForTheNextPageAfterSubmittingAForm()
    {
        RequireBiDi();
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        await (await Driver.FindElementAsync(By.Name("login"))).SubmitAsync();

        Assert.That(await Driver.GetTitleAsync(), Is.EqualTo("We Arrive Here"));
    }

    [Test]
    public async Task CanClickOnASubmitButton()
    {
        await CheckSubmitButton("internal_explicit_submit");
    }

    [Test]
    public async Task CanClickOnASubmitButtonNestedSpan()
    {
        await CheckSubmitButton("internal_span_submit");
    }

    [Test]
    public async Task CanClickOnAnImplicitSubmitButton()
    {
        await CheckSubmitButton("internal_implicit_submit");
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE does not support the HTML5 'form' attribute on <button> elements")]
    public async Task CanClickOnAnExternalSubmitButton()
    {
        await CheckSubmitButton("external_explicit_submit");
    }

    [Test]
    [IgnoreBrowser(Browser.IE, "IE does not support the HTML5 'form' attribute on <button> elements")]
    public async Task CanClickOnAnExternalImplicitSubmitButton()
    {
        await CheckSubmitButton("external_implicit_submit");
    }

    [Test]
    [IgnoreTarget("net48", "Cannot create inline page with UrlBuilder")]
    public async Task CanSubmitFormWithSubmitButtonIdEqualToSubmit()
    {
        string blank = Urls.CreateInlinePage(new InlinePage()
            .WithTitle("Submitted Successfully!"));
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithBody(string.Format("<form action='{0}'>", blank),
            "  <input type='submit' id='submit' value='Submit'>",
            "</form>")));

        await (await Driver.FindElementAsync(By.Id("submit"))).SubmitAsync();
        await WaitForAsync(TitleToBe("Submitted Successfully!"), "Title was not expected value");
    }

    [Test]
    [IgnoreTarget("net48", "Cannot create inline page with UrlBuilder")]
    public async Task CanSubmitFormWithSubmitButtonNameEqualToSubmit()
    {
        string blank = Urls.CreateInlinePage(new InlinePage()
            .WithTitle("Submitted Successfully!"));
        await Driver.Navigate().GoToUrlAsync(Urls.CreateInlinePage(new InlinePage()
            .WithBody(string.Format("<form action='{0}'>", blank),
            "  <input type='submit' name='submit' value='Submit'>",
            "</form>")));

        await (await Driver.FindElementAsync(By.Name("submit"))).SubmitAsync();
        await WaitForAsync(TitleToBe("Submitted Successfully!"), "Title was not expected value");
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    public async Task ShouldBeAbleToClearTextFromInputElements()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("working"));
        await element.SendKeysAsync("Some text");
        String value = await element.GetAttributeAsync("value");
        Assert.That(value, Is.Not.Empty);

        await element.ClearAsync();
        value = await element.GetAttributeAsync("value");

        Assert.That(value, Is.Empty);
    }

    [Test]
    public async Task ShouldBeAbleToClearTextFromTextAreas()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        IWebElement element = await Driver.FindElementAsync(By.Id("withText"));
        await element.SendKeysAsync("Some text");
        String value = await element.GetAttributeAsync("value");
        Assert.That(value, Is.Not.Empty);

        await element.ClearAsync();
        value = await element.GetAttributeAsync("value");

        Assert.That(value, Is.Empty);
    }

    private async Task CheckSubmitButton(string buttonId)
    {
        await Driver.Navigate().GoToUrlAsync(Urls.WhereIs("click_tests/html5_submit_buttons.html"));
        string name = "Gromit";

        await (await Driver.FindElementAsync(By.Id("name"))).SendKeysAsync(name);
        await (await Driver.FindElementAsync(By.Id(buttonId))).ClickAsync();

        await WaitForAsync(TitleToBe("Submitted Successfully!"), "Browser title is not 'Submitted Successfully!'");

        Assert.That(await Driver.GetUrlAsync(), Does.Contain("name=" + name), "URL does not contain 'name=" + name + "'. Actual URL:" + await Driver.GetUrlAsync());
    }

    private Func<Task<bool>> TitleToBe(string desiredTitle)
    {
        return async () =>
        {
            return await Driver.GetTitleAsync() == desiredTitle;
        };
    }
}
