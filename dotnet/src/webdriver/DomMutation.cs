// <copyright file="DomMutation.cs" company="Selenium Committers">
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

namespace OpenQA.Selenium;

/// <summary>
/// A change to a document. Each property that the kind of change has no counterpart for is <see langword="null"/>.
/// </summary>
public sealed class DomMutation
{
    internal DomMutation(DomMutationKind kind, IWebElement target, string? windowHandle)
    {
        this.Kind = kind;
        this.Target = target;
        this.WindowHandle = windowHandle;
    }

    /// <summary>
    /// Gets the kind of change.
    /// </summary>
    public DomMutationKind Kind { get; }

    /// <summary>
    /// Gets the element that changed: the element whose attribute changed, the element whose children changed, or the
    /// element that holds the text that changed.
    /// </summary>
    public IWebElement Target { get; }

    /// <summary>
    /// Gets the name of the attribute that changed.
    /// </summary>
    public string? AttributeName { get; internal set; }

    /// <summary>
    /// Gets the value the attribute had, or <see langword="null"/> if it has just been added.
    /// </summary>
    public string? OldValue { get; internal set; }

    /// <summary>
    /// Gets the value the attribute has, or <see langword="null"/> if it has just been removed.
    /// </summary>
    public string? NewValue { get; internal set; }

    /// <summary>
    /// Gets the text before it changed.
    /// </summary>
    public string? OldData { get; internal set; }

    /// <summary>
    /// Gets the text after it changed.
    /// </summary>
    public string? NewData { get; internal set; }

    /// <summary>
    /// Gets the elements that were added. Other nodes, such as text, are left out.
    /// </summary>
    public IReadOnlyList<IWebElement>? AddedElements { get; internal set; }

    /// <summary>
    /// Gets the elements that were removed. Other nodes, such as text, are left out.
    /// </summary>
    public IReadOnlyList<IWebElement>? RemovedElements { get; internal set; }

    /// <summary>
    /// Gets the handle of the window the change happened in, which for a frame is the window that contains it.
    /// </summary>
    public string? WindowHandle { get; }
}
