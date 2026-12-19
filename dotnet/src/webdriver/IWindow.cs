// <copyright file="IWindow.cs" company="Selenium Committers">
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

using System.Drawing;

namespace OpenQA.Selenium;

/// <summary>
/// Provides methods for getting and setting the size and position of the browser window.
/// </summary>
public interface IWindow
{
    /// <summary>
    /// Gets or sets the position of the browser window relative to the upper-left corner of the screen.
    /// </summary>
    /// <remarks>When setting this property, it should act as the JavaScript window.moveTo() method.</remarks>
    [Obsolete("Use GetPositionAsync or SetPositionAsync instead.")]
    Point Position { get; set; }

    /// <summary>
    /// Gets or sets the size of the outer browser window, including title bars and window borders.
    /// </summary>
    /// <remarks>When setting this property, it should act as the JavaScript window.resizeTo() method.</remarks>
    [Obsolete("Use GetSizeAsync or SetSizeAsync instead.")]
    Size Size { get; set; }

    /// <summary>
    /// Gets the position of the browser window relative to the upper-left corner of the screen.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>When setting this property, it should act as the JavaScript window.moveTo() method.</remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<Point> GetPositionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets the position of the browser window relative to the upper-left corner of the screen.
    /// </summary>
    /// <param name="value">The value to set.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>When setting this property, it should act as the JavaScript window.moveTo() method.</remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task SetPositionAsync(Point value, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the size of the outer browser window, including title bars and window borders.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>When setting this property, it should act as the JavaScript window.resizeTo() method.</remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task<Size> GetSizeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets the size of the outer browser window, including title bars and window borders.
    /// </summary>
    /// <param name="value">The value to set.</param>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <remarks>When setting this property, it should act as the JavaScript window.resizeTo() method.</remarks>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task SetSizeAsync(Size value, CancellationToken cancellationToken = default);

    /// <summary>
    /// Maximizes the current window if it is not already maximized.
    /// </summary>
    [Obsolete("Use MaximizeAsync instead.")]
    void Maximize();

    /// <summary>
    /// Maximizes the current window if it is not already maximized.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task MaximizeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Minimizes the current window if it is not already minimized.
    /// </summary>
    [Obsolete("Use MinimizeAsync instead.")]
    void Minimize();

    /// <summary>
    /// Minimizes the current window if it is not already minimized.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task MinimizeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets the current window to full screen if it is not already in that state.
    /// </summary>
    [Obsolete("Use FullScreenAsync instead.")]
    void FullScreen();

    /// <summary>
    /// Sets the current window to full screen if it is not already in that state.
    /// </summary>
    /// <param name="cancellationToken">A token that cancels waiting for the operation. The default is <see cref="CancellationToken.None"/>.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    Task FullScreenAsync(CancellationToken cancellationToken = default);
}
