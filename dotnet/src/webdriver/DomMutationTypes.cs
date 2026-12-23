// <copyright file="DomMutationTypes.cs" company="Selenium Committers">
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
/// The kinds of change to the document that a DOM mutation handler reports.
/// </summary>
[Flags]
public enum DomMutationTypes
{
    /// <summary>
    /// No kind is named, which reports every kind.
    /// </summary>
    None = 0,

    /// <summary>
    /// Changes of attributes.
    /// </summary>
    Attributes = 1,

    /// <summary>
    /// Elements added and removed.
    /// </summary>
    ChildList = 2,

    /// <summary>
    /// Changes of text.
    /// </summary>
    CharacterData = 4,
}
