// <copyright file="ScriptErrorTests.cs" company="Selenium Committers">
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
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using OpenQA.Selenium.Remote;

namespace OpenQA.Selenium.Tests.BiDi;

[TestFixture]
public class ScriptErrorTests : BiDiTestFixture
{
    private RemoteWebDriver driver;

    [SetUp]
    public async Task CreateDriver()
    {
        driver = await CreateDriverAsync();
    }

    [Test]
    public async Task ShouldReportTheStackFramesOfAFailedScript()
    {
        RemoteEnd.Answer("script.callFunction", CreateException("functionB", "functionA", "", "callInPage", ""));

        JavaScriptException error = await Assert.ThrowsAsync<JavaScriptException>(async () => await ((IJavaScriptExecutor)driver).ExecuteScriptAsync("functionA();"));

        Assert.That(error.Message, Does.Contain("Error: errormessage"));
        Assert.That(error.ScriptStackTrace.Select(frame => frame.MethodName), Is.EqualTo(new[] { "functionB", "functionA", "" }));
        Assert.That(error.ScriptStackTrace[0].FileName, Is.EqualTo("http://localhost/page.html"));
        Assert.That(error.ScriptStackTrace[0].LineNumber, Is.EqualTo(1));
        Assert.That(error.ScriptStackTrace[0].ColumnNumber, Is.EqualTo(11));
        Assert.That(error.StackTrace, Does.StartWith("   at functionB (http://localhost/page.html:1:11)"));
        Assert.That(error.StackTrace, Does.Contain("   at <anonymous> (http://localhost/page.html:3:31)"));
        Assert.That(error.StackTrace, Does.Not.Contain("callInPage"));
    }

    [Test]
    public async Task ShouldLeaveOutTheCallbackCallerOfAFailedAsynchronousScript()
    {
        RemoteEnd.Answer("script.callFunction", CreateException("functionB", "", "callWithCallback", "callInPage", ""));

        JavaScriptException error = await Assert.ThrowsAsync<JavaScriptException>(async () => await ((IJavaScriptExecutor)driver).ExecuteAsyncScriptAsync("functionB();"));

        Assert.That(error.ScriptStackTrace.Select(frame => frame.MethodName), Is.EqualTo(new[] { "functionB", "" }));
    }

    [Test]
    public async Task ShouldReportAFailedScriptWithoutStackFrames()
    {
        RemoteEnd.Answer("script.callFunction", CreateException());

        JavaScriptException error = await Assert.ThrowsAsync<JavaScriptException>(async () => await ((IJavaScriptExecutor)driver).ExecuteScriptAsync("throw 'x';"));

        Assert.That(error.ScriptStackTrace, Is.Empty);
        Assert.That(error.StackTrace, Does.Not.Contain("<anonymous>"));
    }

    private static JsonObject CreateException(params string[] functionNames)
    {
        JsonArray frames = [];
        for (int i = 0; i < functionNames.Length; i++)
        {
            frames.Add(new JsonObject
            {
                ["functionName"] = functionNames[i],
                ["url"] = "http://localhost/page.html",
                ["lineNumber"] = i,
                ["columnNumber"] = 10 + (10 * i),
            });
        }

        return new JsonObject
        {
            ["type"] = "exception",
            ["realm"] = "realm-1",
            ["exceptionDetails"] = new JsonObject
            {
                ["columnNumber"] = 10,
                ["lineNumber"] = 0,
                ["text"] = "Error: errormessage",
                ["exception"] = new JsonObject { ["type"] = "error" },
                ["stackTrace"] = new JsonObject { ["callFrames"] = frames },
            },
        };
    }
}
