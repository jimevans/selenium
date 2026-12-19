// <copyright file="JavaScriptExceptionTests.cs" company="Selenium Committers">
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
namespace OpenQA.Selenium.Tests;

[TestFixture]
public class JavaScriptExceptionTests
{
    [Test]
    public void ShouldHaveNoScriptFramesWhenTheDriverReportsAStackTraceAsText()
    {
        // Classic WebDriver over HTTP reports the stack trace as text, in a form each driver chooses.
        ErrorResponse response = new ErrorResponse(new Dictionary<string, object> { ["message"] = "javascript error: x", ["stacktrace"] = "functionB@page.html:1:1" });

        JavaScriptException error = new JavaScriptException(response.Message, response.StackTrace);

        Assert.That(error.ScriptStackTrace, Is.Empty);
        Assert.That(error.StackTrace, Is.Null);
    }

    [Test]
    public void ShouldListTheScriptFramesBeforeTheDotNetFrames()
    {
        JavaScriptException error = new JavaScriptException("javascript error: x", [new StackTraceElement { MethodName = "functionB", FileName = "page.html", LineNumber = 2, ColumnNumber = 7 }]);

        Assert.That(error.StackTrace, Is.EqualTo("   at functionB (page.html:2:7)" + System.Environment.NewLine));
    }
}
