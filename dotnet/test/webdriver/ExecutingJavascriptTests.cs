// <copyright file="ExecutingJavascriptTests.cs" company="Selenium Committers">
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
using OpenQA.Selenium.Testing.NUnit.Environment;

namespace OpenQA.Selenium.Tests;

[TestFixture]
public class ExecutingJavascriptTests : DriverTestFixture
{
    [Test]
    public async Task ShouldBeAbleToExecuteSimpleJavascriptAndReturnAString()
    {
        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        object result = await ExecuteScript("return document.title;");

        Assert.That(result, Is.InstanceOf<string>());
        Assert.That(result, Is.EqualTo("XHTML Test Page"));
    }

    [Test]
    public async Task ShouldBeAbleToExecuteSimpleJavascriptAndReturnALong()
    {
        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        object result = await ExecuteScript("return document.title.length;");

        Assert.That(result, Is.InstanceOf<long>());
        Assert.That((long)result, Is.EqualTo((long)"XHTML Test Page".Length));
    }

    [Test]
    public async Task ShouldBeAbleToExecuteSimpleJavascriptAndReturnAWebElement()
    {
        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        object result = await ExecuteScript("return document.getElementById('id1');");

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<IWebElement>());
    }

    [Test]
    public async Task ShouldBeAbleToExecuteSimpleJavascriptAndReturnABoolean()
    {
        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        object result = await ExecuteScript("return true;");

        Assert.That(result, Is.Not.Null);
        Assert.That(result, Is.InstanceOf<bool>());
        Assert.That((bool)result, Is.True);
    }

    [Test]
    public async Task ShouldBeAbleToExecuteSimpleJavascriptAndReturnAStringArray()
    {
        if (!(Driver is IJavaScriptExecutor))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        List<object> expectedResult = new List<object>();
        expectedResult.Add("zero");
        expectedResult.Add("one");
        expectedResult.Add("two");
        object result = await ExecuteScript("return ['zero', 'one', 'two'];");
        Assert.That(result, Is.InstanceOf<ReadOnlyCollection<object>>());
        ReadOnlyCollection<object> list = (ReadOnlyCollection<object>)result;
        Assert.That(list, Is.EqualTo(expectedResult.AsReadOnly()));
    }

    [Test]
    public async Task ShouldBeAbleToExecuteSimpleJavascriptAndReturnAnArray()
    {
        if (!(Driver is IJavaScriptExecutor))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        List<object> expectedResult = new List<object>();
        expectedResult.Add("zero");
        List<object> subList = new List<object>();
        subList.Add(true);
        subList.Add(false);
        expectedResult.Add(subList.AsReadOnly());
        object result = await ExecuteScript("return ['zero', [true, false]];");
        Assert.That(result, Is.InstanceOf<ReadOnlyCollection<object>>());
        Assert.That(result, Is.EqualTo(expectedResult.AsReadOnly()));
    }

    [Test]
    public async Task ShouldBeAbleToExecuteJavascriptAndReturnABasicObjectLiteral()
    {
        if (!(Driver is IJavaScriptExecutor))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        object result = await ExecuteScript("return {abc: '123', tired: false};");
        Assert.That(result, Is.InstanceOf<Dictionary<string, object>>());
        Dictionary<string, object> map = (Dictionary<string, object>)result;

        Dictionary<string, object> expected = new Dictionary<string, object>();
        expected.Add("abc", "123");
        expected.Add("tired", false);

        Assert.That(map, Has.Count.EqualTo(expected.Count), "Expected:<" + expected.Count + ">, but was:<" + map.Count + ">");
        foreach (string expectedKey in expected.Keys)
        {
            Assert.That(map, Does.ContainKey(expectedKey));
            Assert.That(map[expectedKey], Is.EqualTo(expected[expectedKey]));
        }
    }

    [Test]
    public async Task ShouldBeAbleToExecuteSimpleJavascriptAndReturnAnObjectLiteral()
    {
        if (!(Driver is IJavaScriptExecutor))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        Dictionary<string, object> expectedPerson = new Dictionary<string, object>();
        expectedPerson.Add("first", "John");
        expectedPerson.Add("last", "Doe");
        Dictionary<string, object> expectedResult = new Dictionary<string, object>();
        expectedResult.Add("foo", "bar");
        List<object> subList = new List<object>() { "a", "b", "c" };
        expectedResult.Add("baz", subList.AsReadOnly());
        expectedResult.Add("person", expectedPerson);

        object result = await ExecuteScript(
            "return {foo:'bar', baz: ['a', 'b', 'c'], " +
                "person: {first: 'John',last: 'Doe'}};");
        Assert.That(result, Is.InstanceOf<Dictionary<string, object>>());

        Dictionary<string, object> map = (Dictionary<string, object>)result;
        Assert.That(map, Has.Count.EqualTo(3));
        foreach (string expectedKey in expectedResult.Keys)
        {
            Assert.That(map, Does.ContainKey(expectedKey));
        }

        Assert.That(map["foo"], Is.EqualTo("bar"));
        Assert.That((ReadOnlyCollection<object>)map["baz"], Is.EqualTo((ReadOnlyCollection<object>)expectedResult["baz"]));

        Dictionary<string, object> person = (Dictionary<string, object>)map["person"];
        Assert.That(person, Has.Count.EqualTo(2));
        Assert.That(person["first"], Is.EqualTo("John"));
        Assert.That(person["last"], Is.EqualTo("Doe"));
    }

    [Test]
    public async Task ShouldBeAbleToExecuteSimpleJavascriptAndReturnAComplexObject()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        object result = await ExecuteScript("return window.location;");

        Assert.That(result, Is.InstanceOf<Dictionary<string, object>>());
        Dictionary<string, object> map = (Dictionary<string, object>)result;
        Assert.That(map["protocol"], Is.EqualTo("http:"));
        Assert.That(map["href"], Is.EqualTo(Urls.JavascriptPage));
    }

    [Test]
    public async Task PassingAndReturningALongShouldReturnAWholeNumber()
    {
        if (!(Driver is IJavaScriptExecutor))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        long expectedResult = 1L;
        object result = await ExecuteScript("return arguments[0];", expectedResult);
        Assert.That(result, Is.InstanceOf<int>().Or.InstanceOf<long>());
        Assert.That(result, Is.EqualTo((long)expectedResult));
    }

    [Test]
    public async Task PassingAndReturningADoubleShouldReturnADecimal()
    {
        if (!(Driver is IJavaScriptExecutor))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        double expectedResult = 1.2;
        object result = await ExecuteScript("return arguments[0];", expectedResult);
        Assert.That(result, Is.InstanceOf<float>().Or.InstanceOf<double>());
        Assert.That(result, Is.EqualTo((double)expectedResult));
    }

    [Test]
    public async Task ShouldThrowAnExceptionWhenTheJavascriptIsBad()
    {
        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        Assert.That(async () => await ExecuteScript("return squiggle();"), Throws.InstanceOf<WebDriverException>());
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, ".NET language bindings do not properly parse JavaScript stack trace")]
    [IgnoreBrowser(Browser.Edge, ".NET language bindings do not properly parse JavaScript stack trace")]
    [IgnoreBrowser(Browser.Firefox, ".NET language bindings do not properly parse JavaScript stack trace")]
    [IgnoreBrowser(Browser.IE, ".NET language bindings do not properly parse JavaScript stack trace")]
    [IgnoreBrowser(Browser.Safari, ".NET language bindings do not properly parse JavaScript stack trace")]
    public async Task ShouldThrowAnExceptionWithMessageAndStacktraceWhenTheJavascriptIsBad()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);
        string js = "function functionB() { throw Error('errormessage'); };"
                    + "function functionA() { functionB(); };"
                    + "functionA();";

        Assert.That(
           async () => await ExecuteScript(js),
           Throws.InstanceOf<WebDriverException>()
           .With.Message.Contains("errormessage")
           .And.Property(nameof(WebDriverException.StackTrace)).Contains("functionB"));
    }

    [Test]
    public async Task ShouldBeAbleToCallFunctionsDefinedOnThePage()
    {
        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        await ExecuteScript("displayMessage('I like cheese');");
        string text = await (await Driver.FindElementAsync(By.Id("result"))).GetTextAsync();

        Assert.That(text.Trim(), Is.EqualTo("I like cheese"));
    }

    [Test]
    public async Task ShouldBeAbleToPassAStringAsAnArgument()
    {
        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        string text = (string)await ExecuteScript("return arguments[0] == 'Hello!' ? 'Hello!' : 'Goodbye!';", "Hello!");
        Assert.That(text, Is.EqualTo("Hello!"));
    }

    [Test]
    public async Task ShouldBeAbleToPassABooleanAsAnArgument()
    {

        string function = "return arguments[0] == true ? true : false;";

        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        bool result = (bool)await ExecuteScript(function, true);
        Assert.That(result, Is.True);

        result = (bool)await ExecuteScript(function, false);
        Assert.That(result, Is.False);
    }

    [Test]
    public async Task ShouldBeAbleToPassANumberAsAnArgument()
    {
        string functionTemplate = "return arguments[0] == {0} ? {0} : 0;";

        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        string function = string.Format(functionTemplate, 3);
        long result = (long)await ExecuteScript(function, 3);
        Assert.That(result, Is.EqualTo(3));

        function = string.Format(functionTemplate, -3);
        result = (long)await ExecuteScript(function, -3);
        Assert.That(result, Is.EqualTo(-3));

        function = string.Format(functionTemplate, 2147483647);
        result = (long)await ExecuteScript(function, 2147483647);
        Assert.That(result, Is.EqualTo(2147483647));

        function = string.Format(functionTemplate, -2147483647);
        result = (long)await ExecuteScript(function, -2147483647);
        Assert.That(result, Is.EqualTo(-2147483647));
    }

    [Test]

    public async Task ShouldBeAbleToPassAWebElementAsArgument()
    {
        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement button = await Driver.FindElementAsync(By.Id("plainButton"));
        string value = (string)await ExecuteScript("arguments[0]['flibble'] = arguments[0].getAttribute('id'); return arguments[0]['flibble'];", button);

        Assert.That(value, Is.EqualTo("plainButton"));
    }

    [Test]
    public async Task PassingArrayAsOnlyArgumentShouldFlattenArray()
    {
        if (!(Driver is IJavaScriptExecutor))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        object[] array = new object[] { "zero", 1, true, 3.14159 };
        long length = (long)await ExecuteScript("return arguments[0].length", array);
        Assert.That(length, Is.EqualTo(array.Length));
    }

    [Test]
    public async Task ShouldBeAbleToPassAnArrayAsAdditionalArgument()
    {
        if (!(Driver is IJavaScriptExecutor))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        object[] array = new object[] { "zero", 1, true, 3.14159, false };
        long length = (long)await ExecuteScript("return arguments[1].length", "string", array);
        Assert.That(length, Is.EqualTo(array.Length));
    }

    [Test]
    public async Task ShouldBeAbleToPassACollectionAsArgument()
    {
        if (!(Driver is IJavaScriptExecutor))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        List<object> collection = new List<object>();
        collection.Add("Cheddar");
        collection.Add("Brie");
        collection.Add(7);
        long length = (long)await ExecuteScript("return arguments[0].length", collection);
        Assert.That(length, Is.EqualTo(collection.Count));
    }

    [Test]
    public async Task ShouldThrowAnExceptionIfAnArgumentIsNotValid()
    {
        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        Assert.That(
            async () => await ExecuteScript("return arguments[0];", Driver),
            Throws.ArgumentException.With.Message.StartsWith("Argument is of an illegal type: "));
    }

    [Test]
    public async Task ShouldBeAbleToPassInMoreThanOneArgument()
    {
        if (!(Driver is IJavaScriptExecutor))
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        string result = (string)await ExecuteScript("return arguments[0] + arguments[1];", "one", "two");

        Assert.That(result, Is.EqualTo("onetwo"));
    }

    [Test]
    public async Task ShouldBeAbleToGrabTheBodyOfFrameOnceSwitchedTo()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.RichTextPage);

        await Driver.SwitchTo().FrameAsync("editFrame");
        IWebElement body = (IWebElement)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return document.body");

        Assert.That(await body.GetTextAsync(), Is.Empty);
    }

    // This is a duplicate test of ShouldBeAbleToExecuteScriptAndReturnElementsList.
    // It's here and commented only to make comparison with the Java language bindings
    // tests easier.
    //[Test]
    //public void testShouldBeAbleToReturnAnArrayOfWebElements()
    //{
    //    driver.Url = formsPage;

    //    ReadOnlyCollection<IWebElement> items = (ReadOnlyCollection<IWebElement>)((IJavaScriptExecutor)driver)
    //        .ExecuteScript("return document.getElementsByName('snack');");

    //    Assert.That(items.Count, Is.Not.EqualTo(0));
    //}

    [Test]
    public async Task JavascriptStringHandlingShouldWorkAsExpected()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        string value = (string)await ExecuteScript("return '';");
        Assert.That(value, Is.Empty);

        value = (string)await ExecuteScript("return undefined;");
        Assert.That(value, Is.Null);

        value = (string)await ExecuteScript("return ' '");
        Assert.That(value, Is.EqualTo(" "));
    }

    [Test]
    public async Task ShouldBeAbleToExecuteABigChunkOfJavascriptCode()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        string path = System.IO.Path.Combine(EnvironmentManager.Instance.CurrentDirectory, ".." + System.IO.Path.DirectorySeparatorChar + "..");
        string[] fileList = System.IO.Directory.GetFiles(path, "jquery-1.2.6.min.js", System.IO.SearchOption.AllDirectories);
        if (fileList.Length > 0)
        {
            string jquery = System.IO.File.ReadAllText(fileList[0]);
            Assert.That(jquery, Has.Length.GreaterThan(50000));
            await ExecuteScript(jquery, null);
        }
    }

    [Test]
    [IgnoreBrowser(Browser.Edge, "Edge sessions do not use WebDriver BiDi yet")]
    [IgnoreBrowser(Browser.IE, "IE does not support WebDriver BiDi")]
    [IgnoreBrowser(Browser.Safari, "Safari does not support WebDriver BiDi")]
    public async Task ShouldBeAbleToPinJavascriptCodeAndExecuteRepeatedly()
    {
        RequireBiDi();
        await using IJavaScriptEngine jsEngine = new JavaScriptEngine(Driver);

        await Driver.Navigate().GoToUrlAsync(Urls.XhtmlTestPage);

        PinnedScript script = await jsEngine.PinScriptAsync("return document.title;");
        for (int i = 0; i < 5; i++)
        {
            object result = await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(script);

            Assert.That(result, Is.InstanceOf<string>());
            Assert.That(result, Is.EqualTo("XHTML Test Page"));
        }

        await jsEngine.UnpinScriptAsync(script);

        Assert.That(
            async () => await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(script),
            Throws.TypeOf<JavaScriptException>());
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    [IgnoreBrowser(Browser.Edge, "Edge sessions do not use WebDriver BiDi yet")]
    [IgnoreBrowser(Browser.IE, "IE does not support WebDriver BiDi")]
    [IgnoreBrowser(Browser.Safari, "Safari does not support WebDriver BiDi")]
    public async Task ShouldBeAbleToAddInitializationScriptAndExecuteOnNewDocument()
    {
        const string ScriptValue = "alert('notice')";
        const string ScriptName = "AlertScript";

        RequireBiDi();
        await using IJavaScriptEngine jsEngine = new JavaScriptEngine(Driver);

        var initScript = await jsEngine.AddInitializationScriptAsync(ScriptName, ScriptValue);

        Assert.That(initScript, Is.Not.Null);
        Assert.That(initScript.ScriptSource, Is.EqualTo(ScriptValue));
        Assert.That(initScript.ScriptName, Is.EqualTo(ScriptName));
        Assert.That(initScript.ScriptId, Is.Not.Null);

        await jsEngine.StartEventMonitoringAsync();

        await Driver.Navigate().RefreshAsync();
        await (await Driver.SwitchTo().AlertAsync()).AcceptAsync();

        Assert.That(jsEngine.InitializationScripts, Does.Contain(initScript));
        await jsEngine.RemoveInitializationScriptAsync(ScriptName);

        await Driver.Navigate().RefreshAsync();
        Assert.That(async () => await (await Driver.SwitchTo().AlertAsync()).AcceptAsync(), Throws.TypeOf<NoAlertPresentException>());

        Assert.That(jsEngine.InitializationScripts, Does.Not.Contain(initScript));

        await jsEngine.AddInitializationScriptAsync(ScriptName, ScriptValue);

        await Driver.Navigate().RefreshAsync();
        await (await Driver.SwitchTo().AlertAsync()).AcceptAsync();
        Assert.That(jsEngine.InitializationScripts, Does.Contain(initScript));

        await jsEngine.ClearInitializationScriptsAsync();

        await Driver.Navigate().RefreshAsync();
        Assert.That(async () => await (await Driver.SwitchTo().AlertAsync()).AcceptAsync(), Throws.TypeOf<NoAlertPresentException>());
        Assert.That(jsEngine.InitializationScripts, Is.Empty);

        await jsEngine.AddInitializationScriptAsync(ScriptName, ScriptValue);
        await Driver.Navigate().RefreshAsync();
        await (await Driver.SwitchTo().AlertAsync()).AcceptAsync();

        await jsEngine.ClearAllAsync();
        await Driver.Navigate().RefreshAsync();
        Assert.That(async () => await (await Driver.SwitchTo().AlertAsync()).AcceptAsync(), Throws.TypeOf<NoAlertPresentException>());
        Assert.That(jsEngine.InitializationScripts, Is.Empty);
    }

    [Test]
    [NeedsFreshDriver(IsCreatedAfterTest = true)]
    [IgnoreBrowser(Browser.Edge, "Edge sessions do not use WebDriver BiDi yet")]
    [IgnoreBrowser(Browser.IE, "IE does not support WebDriver BiDi")]
    [IgnoreBrowser(Browser.Safari, "Safari does not support WebDriver BiDi")]
    public async Task ShouldBeAbleToAddAndRemoveScriptCallbackBinding()
    {
        const string ScriptValue = "alert('Hello world')";
        const string ScriptName = "alert";

        RequireBiDi();
        await using IJavaScriptEngine jsEngine = new JavaScriptEngine(Driver);

        var executedBindings = new List<string>();
        jsEngine.JavaScriptCallbackExecuted += AddToList;
        await jsEngine.AddInitializationScriptAsync(ScriptName, ScriptValue);
        await jsEngine.StartEventMonitoringAsync();

        await Driver.Navigate().RefreshAsync();
        await (await Driver.SwitchTo().AlertAsync()).AcceptAsync();

        await jsEngine.AddScriptCallbackBindingAsync(ScriptName);

        await Driver.Navigate().RefreshAsync();
        Assert.That(async () => await (await Driver.SwitchTo().AlertAsync()).AcceptAsync(), Throws.TypeOf<NoAlertPresentException>());

        // The callback is reported on a connection of its own, so it can arrive after the page has loaded.
        await WaitForAsync(() => Task.FromResult(executedBindings.Contains(ScriptName)), "The callback was not reported");
        int oldCount = executedBindings.Count;
        await Driver.Navigate().RefreshAsync();

        await WaitForAsync(() => Task.FromResult(executedBindings.Count > oldCount), "The callback was not reported again");
        Assert.That(jsEngine.ScriptCallbackBindings, Does.Contain(ScriptName));
        oldCount = executedBindings.Count;

        await jsEngine.RemoveScriptCallbackBindingAsync(ScriptName);
        Assert.That(jsEngine.ScriptCallbackBindings, Is.Empty);
        await jsEngine.AddScriptCallbackBindingAsync(ScriptName);
        Assert.That(jsEngine.ScriptCallbackBindings, Does.Contain(ScriptName));
        await jsEngine.ClearScriptCallbackBindingsAsync();
        Assert.That(jsEngine.ScriptCallbackBindings, Is.Empty);

        jsEngine.JavaScriptCallbackExecuted -= AddToList;
        await Driver.Navigate().RefreshAsync();
        Assert.That(executedBindings, Has.Count.EqualTo(oldCount));

        void AddToList(object sender, JavaScriptCallbackExecutedEventArgs e) => executedBindings.Add(e.BindingName);
    }

    [Test]
    public async Task ShouldBeAbleToExecuteScriptAndReturnElementsList()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);
        String scriptToExec = "return document.getElementsByName('snack');";

        object resultObject = await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(scriptToExec);

        ReadOnlyCollection<IWebElement> resultsList = (ReadOnlyCollection<IWebElement>)resultObject;

        Assert.That(resultsList, Is.Not.Empty);
    }

    [Test]
    public async Task ShouldBeAbleToCreateAPersistentValue()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        await ExecuteScript("document.alerts = []");
        await ExecuteScript("document.alerts.push('hello world');");
        string text = (string)await ExecuteScript("return document.alerts.shift()");

        Assert.That(text, Is.EqualTo("hello world"));
    }

    [Test]
    public async Task ShouldBeAbleToHandleAnArrayOfElementsAsAnObjectArray()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.FormsPage);

        ReadOnlyCollection<IWebElement> forms = await Driver.FindElementsAsync(By.TagName("form"));
        object[] args = new object[] { forms };

        string name = (string)await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return arguments[0][0].tagName", args);

        Assert.That(name, Is.EqualTo("form").IgnoreCase);
    }

    [Test]
    public async Task ShouldBeAbleToPassADictionaryAsAParameter()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        List<int> nums = new List<int>() { 1, 2 };
        Dictionary<string, object> args = new Dictionary<string, object>();
        args["bar"] = "test";
        args["foo"] = nums;

        object res = await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return arguments[0]['foo'][1]", args);

        Assert.That((long)res, Is.EqualTo(2));
    }

    [Test]
    public async Task ShouldThrowAnExceptionWhenArgumentsWithStaleElementPassed()
    {
        if (Driver is not IJavaScriptExecutor executor)
        {
            return;
        }

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        IWebElement el = await Driver.FindElementAsync(By.Id("oneline"));

        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Dictionary<string, object> args = new Dictionary<string, object>();
        args["key"] = new object[] { "a", new object[] { "zero", 1, true, 3.14159, false, el }, "c" };
        Assert.That(
            async () => await executor.ExecuteScriptAsync("return undefined;", args),
            Throws.TypeOf<StaleElementReferenceException>());
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Browser does not return Date object.")]
    [IgnoreBrowser(Browser.Edge, "Browser does not return Date object.")]
    public async Task ShouldBeAbleToReturnADateObject()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        string date = (string)await ExecuteScript("return new Date();");
        DateTime.Parse(date);
    }

    [Test]
    [IgnoreBrowser(Browser.Chrome, "Driver returns object that allows getting text.")]
    [IgnoreBrowser(Browser.Edge, "Driver returns object that allows getting text.")]
    [IgnoreBrowser(Browser.Firefox, "Driver does not return the documentElement object.")]
    [IgnoreBrowser(Browser.IE, "Driver does not return the documentElement object.")]
    [IgnoreBrowser(Browser.Safari, "Driver does not return the documentElement object.")]
    public async Task ShouldReturnDocumentElementIfDocumentIsReturned()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        object value = await ExecuteScript("return document");

        Assert.That(value, Is.InstanceOf<IWebElement>());
        Assert.That(await ((IWebElement)value).GetTextAsync(), Does.Contain("A single line of text"));
    }

    [Test]
    public async Task ShouldHandleObjectThatThatHaveToJSONMethod()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        object value = await ExecuteScript("return window.performance.timing");

        Assert.That(value, Is.InstanceOf<Dictionary<string, object>>());
    }

    [Test]
    public async Task ShouldHandleRecursiveStructures()
    {
        await Driver.Navigate().GoToUrlAsync(Urls.SimpleTestPage);

        Assert.That(
            async () => await ExecuteScript(
                """
                var obj1 = {};
                var obj2 = {};
                obj1['obj2'] = obj2;
                obj2['obj1'] = obj1;
                return obj1
                """
                ),
            Throws.TypeOf<JavaScriptException>());
    }

    //------------------------------------------------------------------
    // Tests below here are not included in the Java test suite
    //------------------------------------------------------------------
    [Test]
    [NeedsFreshDriver(IsCreatedBeforeTest = true, IsCreatedAfterTest = true)]
    [Ignore("Reason for ignore: Failure indicates hang condition, which would break the test suite. Really needs a timeout set.")]
    public void ShouldThrowExceptionIfExecutingOnNoPage()
    {
        Assert.That(
            async () => await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync("return 1;"),
            Throws.InstanceOf<WebDriverException>());
    }

    [Test]
    public async Task ExecutingLargeJavaScript()
    {
        string script = """
            // stolen from injectableSelenium.js in WebDriver
            var browserbot = {

                triggerEvent: function(element, eventType, canBubble, controlKeyDown, altKeyDown, shiftKeyDown, metaKeyDown) {
                    canBubble = (typeof(canBubble) == undefined) ? true : canBubble;

                    if (element.fireEvent && element.ownerDocument && element.ownerDocument.createEventObject) {
                        // IE
                        var evt = this.createEventObject(element, controlKeyDown, altKeyDown, shiftKeyDown, metaKeyDown);
                        element.fireEvent('on' + eventType,evt);
                    } else {
                        var evt = document.createEvent('HTMLEvents');

                        try {
                            evt.shiftKey = shiftKeyDown;
                            evt.metaKey = metaKeyDown;
                            evt.altKey = altKeyDown;
                            evt.ctrlKey = controlKeyDown;
                        } catch(e) {
                            // Nothing sane to do
                        }

                        evt.initEvent(eventType, canBubble, true);
                        return element.dispatchEvent(evt);
                    }
                },

                getVisibleText: function() {
                    var selection = getSelection();
                    var range = document.createRange();
                    range.selectNodeContents(document.documentElement);
                    selection.addRange(range);

                    var string = selection.toString();
                    selection.removeAllRanges();

                    return string;
                },

                getOuterHTML: function(element) {
                    if(element.outerHTML) {
                        return element.outerHTML;
                    } else if(typeof(XMLSerializer) != undefined) {
                        return new XMLSerializer().serializeToString(element);
                    } else {
                        throw "can't get outerHTML in this browser";
                    }
                }
            };

            return browserbot.getOuterHTML.apply(browserbot, arguments);
            """;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement element = await Driver.FindElementAsync(By.TagName("body"));
        object x = await ExecuteScript(script, element);
    }

    [Test]

    public async Task ShouldBeAbleToPassMoreThanOneStringAsArguments()
    {
        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        string text = (string)await ExecuteScript("return arguments[0] + arguments[1] + arguments[2] + arguments[3];", "Hello,", " ", "world", "!");

        Assert.That(text, Is.EqualTo("Hello, world!"));
    }

    [Test]
    public async Task ShouldBeAbleToPassMoreThanOneBooleanAsArguments()
    {

        string function = "return (arguments[0] ? 'True' : 'False') + (arguments[1] ? 'True' : 'False');";

        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        string text = (string)await ExecuteScript(function, true, true);
        Assert.That(text, Is.EqualTo("TrueTrue"));

        text = (string)await ExecuteScript(function, false, true);
        Assert.That(text, Is.EqualTo("FalseTrue"));

        text = (string)await ExecuteScript(function, true, false);
        Assert.That(text, Is.EqualTo("TrueFalse"));

        text = (string)await ExecuteScript(function, false, false);
        Assert.That(text, Is.EqualTo("FalseFalse"));
    }

    [Test]
    public async Task ShouldBeAbleToPassMoreThanOneNumberAsArguments()
    {
        string function = "return arguments[0]+arguments[1];";

        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        long result = (long)await ExecuteScript(function, 30, 12);
        Assert.That(result, Is.EqualTo(42));

        result = (long)await ExecuteScript(function, -30, -12);
        Assert.That(result, Is.EqualTo(-42));

        result = (long)await ExecuteScript(function, 2147483646, 1);
        Assert.That(result, Is.EqualTo(2147483647));

        result = (long)await ExecuteScript(function, -2147483646, -1);
        Assert.That(result, Is.EqualTo(-2147483647));

    }

    [Test]
    public async Task ShouldBeAbleToPassADoubleAsAnArgument()
    {
        string function = "return arguments[0];";

        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        double result = (double)await ExecuteScript(function, (double)4.2);
        Assert.That(result, Is.EqualTo(4.2));

        result = (double)await ExecuteScript(function, (double)-4.2);
        Assert.That(result, Is.EqualTo(-4.2));

        result = (double)await ExecuteScript(function, (float)4.2);
        Assert.That(result, Is.EqualTo(4.2));

        result = (double)await ExecuteScript(function, (float)-4.2);
        Assert.That(result, Is.EqualTo(-4.2));

        result = (long)await ExecuteScript(function, (double)4.0);
        Assert.That(result, Is.EqualTo(4));

        result = (long)await ExecuteScript(function, (double)-4.0);
        Assert.That(result, Is.EqualTo(-4));
    }

    [Test]
    public async Task ShouldBeAbleToPassMoreThanOneDoubleAsArguments()
    {
        String function = "return arguments[0]+arguments[1];";

        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        double result = (double)await ExecuteScript(function, 30.1, 12.1);
        Assert.That(result, Is.EqualTo(42.2));

        result = (double)await ExecuteScript(function, -30.1, -12.1);
        Assert.That(result, Is.EqualTo(-42.2));

        result = (double)await ExecuteScript(function, 2147483646.1, 1.0);
        Assert.That(result, Is.EqualTo(2147483647.1));

        result = (double)await ExecuteScript(function, -2147483646.1, -1.0);
        Assert.That(result, Is.EqualTo(-2147483647.1));

    }

    [Test]
    public async Task ShouldBeAbleToPassMoreThanOneWebElementAsArguments()
    {
        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);
        IWebElement button = await Driver.FindElementAsync(By.Id("plainButton"));
        IWebElement dynamo = await Driver.FindElementAsync(By.Id("dynamo"));
        string value = (string)await ExecuteScript("arguments[0]['flibble'] = arguments[0].getAttribute('id'); return arguments[0]['flibble'] + arguments[1].innerHTML;", button, dynamo);

        Assert.That(value, Is.EqualTo("plainButtonWhat's for dinner?"));
    }

    [Test]
    public async Task ShouldBeAbleToPassInMixedArguments()
    {
        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        IWebElement dynamo = await Driver.FindElementAsync(By.Id("dynamo"));
        string result = (string)await ExecuteScript("return arguments[0].innerHTML + arguments[1].toString() + arguments[2].toString() + arguments[3] + arguments[4]",
            dynamo,
            42,
            4.2,
            "Hello, World!",
            true);

        Assert.That(result, Is.EqualTo("What's for dinner?424.2Hello, World!true"));

    }

    [Test]
    public async Task ShouldBeAbleToPassInAndRetrieveDates()
    {
        string function = "displayMessage(arguments[0]);";

        if (!(Driver is IJavaScriptExecutor))
            return;

        await Driver.Navigate().GoToUrlAsync(Urls.JavascriptPage);

        await ExecuteScript(function, "2014-05-20T20:00:00+08:00");
        IWebElement element = await Driver.FindElementAsync(By.Id("result"));
        string text = await element.GetTextAsync();
        Assert.That(text, Is.EqualTo("2014-05-20T20:00:00+08:00"));
    }

    private async Task<object> ExecuteScript(String script, params Object[] args)
    {
        object toReturn = await ((IJavaScriptExecutor)Driver).ExecuteScriptAsync(script, args);
        return toReturn;
    }
}
