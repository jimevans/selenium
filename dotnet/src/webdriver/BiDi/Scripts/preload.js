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
// Runs in every new document before the page's own scripts, in a sandbox: the page cannot see it or change what it
// uses. In turn, it cannot see properties that the page has set on elements.
//
// It creates globalThis.__selenium, whose functions do work that a classic browser driver does inside the browser.

import clear from '../../../../../javascript/atoms/dist/typescript/clear.js'
import findElements from '../../../../../javascript/atoms/dist/typescript/find-elements.js'
import getText from '../../../../../javascript/atoms/dist/typescript/get-text.js'
import isDisplayed from '../../../../../javascript/atoms/dist/typescript/is-displayed.js'
import * as elements from './elements.js'
import * as input from './input.js'
import * as navigation from './navigation.js'
import { prepareClick } from './click.js'
import { observeAttributes, stopObservingAttributes } from './mutations.js'
import { classicError, createAnswer, createErrorAnswer, readArguments } from './values.js'

const functions = { ...elements, ...input, ...navigation, clear, findElements, getText, isDisplayed, prepareClick }

// Calls a function by name. The values are its arguments as JSON text, followed by the nodes that it refers to.
async function call(name, json, ...nodes) {
  try {
    return createAnswer(await functions[name](...readArguments(json, nodes)), false)
  } catch (error) {
    // This is how the atoms report classic errors.
    return createErrorAnswer(typeof error.code === 'string' ? classicError(error.code, error.message) : error, false)
  }
}

if (!globalThis.__selenium) {
  globalThis.__selenium = { call, observeAttributes, stopObservingAttributes }
  navigation.startCounting()
}
