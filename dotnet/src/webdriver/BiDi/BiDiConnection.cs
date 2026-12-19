// <copyright file="BiDiConnection.cs" company="Selenium Committers">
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

using System.ComponentModel;
using WebDriverBiDi;

namespace OpenQA.Selenium.BiDi;

/// <summary>
/// Gives access to the WebDriver BiDi connection of a session.
/// </summary>
/// <remarks>
/// <para><b>This is not a supported API.</b> It exposes the library that Selenium uses internally, which can change or
/// be replaced in any release, without a deprecation period. Use the methods of the driver wherever they exist.</para>
/// <para>The connection is the one that the driver itself uses. Ending its session, or removing subscriptions that were
/// not added by the caller, will break the driver.</para>
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class BiDiConnection
{
    /// <summary>
    /// Gets the connection that a driver uses.
    /// </summary>
    /// <param name="driver">The driver, or an object that wraps it.</param>
    /// <returns>The connection.</returns>
    /// <exception cref="ArgumentNullException">If <paramref name="driver"/> is <see langword="null"/>.</exception>
    /// <exception cref="WebDriverException">If the session does not use WebDriver BiDi.</exception>
    [CLSCompliant(false)]
    public static BiDiDriver For(IWebDriver driver)
    {
        ArgumentNullException.ThrowIfNull(driver);
        IWebDriver unwrapped = driver;
        while (unwrapped is IWrapsDriver wrapper)
        {
            unwrapped = wrapper.WrappedDriver;
        }

        return ((unwrapped as IHasCommandExecutor)?.CommandExecutor as BiDiCommandExecutor)?.Connection
            ?? throw new WebDriverException("The session does not use WebDriver BiDi.");
    }
}
