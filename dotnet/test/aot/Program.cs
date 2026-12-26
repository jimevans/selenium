// <copyright file="Program.cs" company="Selenium Committers">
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

using System.Runtime.CompilerServices;
using OpenQA.Selenium.BiDi;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Chromium;
using OpenQA.Selenium.Edge;
using OpenQA.Selenium.Firefox;
using OpenQA.Selenium.Interactions;
using WebDriverBiDi;
using WebDriverBiDi.Chromium.Cdp;
using WebDriverBiDi.Firefox.WebExtension;

namespace OpenQA.Selenium.Aot;

/// <summary>
/// Uses a real browser from a native application, where reflection is off and unused code has been removed. It covers
/// each kind of data that Selenium reads or writes; the browser tests cover behavior.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Runs the checks over BiDi, then over classic HTTP.
    /// </summary>
    /// <param name="args">The name of the browser, its path, and the path of its driver.</param>
    /// <returns>Zero if everything worked.</returns>
    public static async Task<int> Main(string[] args)
    {
        if (RuntimeFeature.IsDynamicCodeSupported)
        {
            Console.Error.WriteLine("This has to be published as a native application to prove anything.");
            return 1;
        }

        using PageServer server = new();
        foreach (bool usesBiDi in new[] { true, false })
        {
            Console.WriteLine(usesBiDi ? "WebDriver BiDi" : "Classic HTTP");
            WebDriver driver = await StartAsync(args[0], Path.GetFullPath(args[1]), Path.GetFullPath(args[2]), usesBiDi);
            try
            {
                Check("protocol", driver.Capabilities.HasCapability("webSocketUrl"), usesBiDi);
                await CheckElementsAsync(driver, server.Address);
                await CheckScriptsAsync(driver);
                await CheckWindowsAsync(driver);
                await CheckSettingsAsync(driver);
                await CheckErrorsAsync(driver);
                if (usesBiDi)
                {
                    await CheckScriptApiAsync(driver);
                    await CheckNetworkAsync(driver, server.Address);
                    await CheckVendorModuleAsync(driver, args[0]);
                }
            }
            finally
            {
                await driver.QuitAsync();
            }
        }

        Console.WriteLine("Everything worked.");
        return 0;
    }

    private static async Task<WebDriver> StartAsync(string browser, string browserPath, string driverPath, bool usesBiDi)
    {
        if (browser == "chrome")
        {
            ChromeOptions chromeOptions = new() { BinaryLocation = browserPath, UseWebSocketUrl = usesBiDi };
            chromeOptions.AddArguments("--headless", "--no-sandbox", "--disable-dev-shm-usage");
            chromeOptions.AddUserProfilePreference("intl.accept_languages", "en");
            return await ChromeDriver.CreateAsync(chromeOptions, ChromeDriverService.CreateDefaultService(driverPath));
        }

        if (browser == "edge")
        {
            EdgeOptions edgeOptions = new() { BinaryLocation = browserPath, UseWebSocketUrl = usesBiDi };
            edgeOptions.AddArguments("--headless", "--no-sandbox", "--disable-dev-shm-usage");
            edgeOptions.AddUserProfilePreference("intl.accept_languages", "en");
            return await EdgeDriver.CreateAsync(edgeOptions, EdgeDriverService.CreateDefaultService(driverPath));
        }

        FirefoxOptions firefoxOptions = new() { BinaryLocation = browserPath, UseWebSocketUrl = usesBiDi };
        firefoxOptions.AddArgument("-headless");
        firefoxOptions.SetPreference("intl.accept_languages", "en");
        return await FirefoxDriver.CreateAsync(firefoxOptions, FirefoxDriverService.CreateDefaultService(driverPath));
    }

    private static async Task CheckElementsAsync(WebDriver driver, string address)
    {
        await driver.Navigate().GoToUrlAsync(address);
        Check("title", await driver.GetTitleAsync(), "AOT");

        IWebElement heading = await driver.FindElementAsync(By.ClassName("heading"));
        Check("text", await heading.GetTextAsync(), "Native");
        Check("tag name", await heading.GetTagNameAsync(), "h1");
        Check("attribute", await heading.GetAttributeAsync("class"), "heading");
        Check("size", (await heading.GetSizeAsync()).Width > 0, true);
        Check("hidden element", await (await driver.FindElementAsync(By.Id("hidden"))).IsDisplayedAsync(), false);
        Check("several elements", (await driver.FindElementsAsync(By.TagName("input"))).Count, 2);
        Check("link", await (await driver.FindElementAsync(By.LinkText("A link"))).GetDomAttributeAsync("href"), "#end");
        IWebElement below = await driver.FindElementAsync(RelativeBy.WithLocator(By.TagName("select")).Below(heading));
        Check("relative locator", await below.GetDomPropertyAsync("id"), "color");

        IWebElement name = await driver.FindElementAsync(By.Id("name"));
        await name.ClearAsync();
        await name.SendKeysAsync("new");
        Check("typing", await name.GetDomPropertyAsync("value"), "new");

        IWebElement box = await driver.FindElementAsync(By.Id("agree"));
        await box.ClickAsync();
        Check("click", await box.IsSelectedAsync(), true);
        await new Actions(driver).MoveToElement(box).Click().PerformAsync();
        Check("actions", await box.IsSelectedAsync(), false);
    }

    private static async Task CheckScriptsAsync(WebDriver driver)
    {
        Dictionary<string, object> sent = new() { ["list"] = new object[] { 1, 2.5, "three", true }, ["inner"] = new Dictionary<string, object> { ["key"] = "value" } };
        Dictionary<string, object?> received = (Dictionary<string, object?>)(await driver.ExecuteScriptAsync("return arguments[0];", [sent]))!;
        Check("script list", string.Join(' ', (IEnumerable<object>)received["list"]!), "1 2.5 three True");
        Check("script object", ((Dictionary<string, object?>)received["inner"]!)["key"], "value");
        Check("asynchronous script", await driver.ExecuteAsyncScriptAsync("arguments[1](arguments[0] + 1);", [41]), 42L);

        IWebElement body = (IWebElement)(await driver.ExecuteScriptAsync("return document.body;"))!;
        Check("script element", await driver.ExecuteScriptAsync("return arguments[0].localName;", [body]), "body");
    }

    private static async Task CheckWindowsAsync(WebDriver driver)
    {
        await driver.SwitchTo().FrameAsync(await driver.FindElementAsync(By.Id("frame")));
        Check("frame", await (await driver.FindElementAsync(By.Id("inner"))).GetTextAsync(), "Inside");
        await driver.SwitchTo().DefaultContentAsync();

        string first = await driver.GetCurrentWindowHandleAsync();
        await driver.SwitchTo().NewWindowAsync(WindowType.Tab);
        Check("windows", (await driver.GetWindowHandlesAsync()).Count, 2);
        await driver.CloseAsync();
        await driver.SwitchTo().WindowAsync(first);

        await (await driver.FindElementAsync(By.Id("alert"))).ClickAsync();
        IAlert alert = await driver.SwitchTo().AlertAsync();
        Check("alert", await alert.GetTextAsync(), "Name?");
        await alert.SendKeysAsync("somebody");
        await alert.AcceptAsync();
        Check("alert answer", await driver.ExecuteScriptAsync("return window.answer;"), "somebody");

        Check("screenshot", (await driver.GetScreenshotAsync()).AsByteArray.Length > 0, true);
        Check("print", (await driver.PrintAsync(new PrintOptions())).AsByteArray.Length > 0, true);
    }

    private static async Task CheckSettingsAsync(WebDriver driver)
    {
        ICookieJar cookies = driver.Manage().Cookies;
        await cookies.AddCookieAsync(new Cookie("flavor", "oatmeal", null, "/", DateTime.Now.AddDays(1)));
        Check("cookie", (await cookies.GetCookieNamedAsync("flavor"))?.Value, "oatmeal");
        await cookies.DeleteAllCookiesAsync();
        Check("cookies", (await cookies.GetAllCookiesAsync()).Count, 0);

        ITimeouts timeouts = driver.Manage().Timeouts();
        await timeouts.SetPageLoadAsync(TimeSpan.FromSeconds(100));
        Check("timeout", await timeouts.GetPageLoadAsync(), TimeSpan.FromSeconds(100));
    }

    private static async Task CheckErrorsAsync(WebDriver driver)
    {
        string error = "nothing";
        try
        {
            await driver.FindElementAsync(By.Id("missing"));
        }
        catch (NoSuchElementException ex)
        {
            error = ex.GetType().Name;
        }

        Check("error", error, nameof(NoSuchElementException));
    }

    private static async Task CheckScriptApiAsync(WebDriver driver)
    {
        IScript script = driver.Script;
        await using EventRecorder<ConsoleMessage> messages = new();
        await using EventRecorder<DomMutation> changes = new();
        await using ScriptHandler console = await script.AddConsoleMessageHandlerAsync(messages.Add);
        await using ScriptHandler mutations = await script.AddDomMutationHandlerAsync(changes.Add, new DomMutationHandlerOptions { Types = DomMutationTypes.Attributes });

        PinnedScript pinned = await script.PinAsync("(cheese) => { console.log(cheese); document.body.title = cheese; return cheese }");
        await driver.Navigate().RefreshAsync();
        Check("pinned script", await script.ExecuteAsync(pinned, "cheese"), "cheese");
        Check("console message", (await messages.WaitForAsync(_ => true, TimeSpan.FromSeconds(30))).Text, "cheese");
        Check("changed attribute", (await changes.WaitForAsync(_ => true, TimeSpan.FromSeconds(30))).NewValue, "cheese");
        await script.UnpinAsync(pinned);
    }

    private static async Task CheckNetworkAsync(WebDriver driver, string address)
    {
        INetwork network = ((IHasNetwork)driver).Network;
        await network.AddRequestHandlerAsync(request => request.Headers["X-Selenium-Test"] = "added");
        string? sent = null;
        await network.AddResponseHandlerAsync(response =>
        {
            if (response.Request.Url == address)
            {
                sent = response.Request.Headers["X-Selenium-Test"];
            }
        });
        await driver.Navigate().GoToUrlAsync(address);
        Check("network", sent, "added");
    }

    private static async Task CheckVendorModuleAsync(WebDriver driver, string browser)
    {
        BiDiDriver connection = BiDiConnection.For(driver);
        if (browser == "firefox")
        {
            FirefoxWebExtensionModule extensions = connection.GetModule<FirefoxWebExtensionModule>(FirefoxWebExtensionModule.FirefoxWebExtensionModuleName);
            Check("extensions", (await extensions.ListExtensionsAsync()).Extensions is not null, true);
            return;
        }

        CdpModule cdp = connection.GetModule<CdpModule>(CdpModule.CdpModuleName);
        SendCommandCommandResult version = await cdp.SendCommandAsync(new SendCommandCommandParameters("Browser.getVersion"));
        Check("CDP module", version.Result["product"] is string, true);

        Dictionary<string, object?> call = new()
        {
            ["functionDeclaration"] = "function(list) { return list.concat(this.location.pathname.length > 0) }",
            ["returnByValue"] = true,
            ["objectId"] = Read(await ((ChromiumDriver)driver).ExecuteCdpCommandAsync("Runtime.evaluate", new() { ["expression"] = "window" }), "result", "objectId"),
            ["arguments"] = new object[] { new Dictionary<string, object> { ["value"] = new object[] { 1, 2.5, "three" } } },
        };
        object? list = Read(await ((ChromiumDriver)driver).ExecuteCdpCommandAsync("Runtime.callFunctionOn", call), "result", "value");
        Check("CDP command", string.Join(' ', (object[])list!), "1 2.5 three True");
    }

    private static object? Read(object? value, params string[] path)
    {
        foreach (string name in path)
        {
            value = ((Dictionary<string, object?>)value!)[name];
        }

        return value;
    }

    private static void Check(string name, object? actual, object? expected)
    {
        if (!Equals(actual, expected))
        {
            throw new InvalidOperationException($"{name}: expected '{expected}' but got '{actual}'");
        }

        Console.WriteLine($"  {name}");
    }
}
