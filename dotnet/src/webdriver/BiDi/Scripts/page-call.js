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
// Runs a script in the page itself, where it can see what the page has set on elements and windows. This cannot be
// part of the preload script: the page would be able to find it, and to change it.

import { createAnswer, createErrorAnswer, readArguments } from './values.js'

// values holds the arguments as JSON text, followed by the nodes that it refers to.
export default async function callInPage(script, [json, ...nodes], usesCallback) {
  // Null means that it is not known yet, and the page has to be asked.
  let navigated = false
  const onNavigate = (event) =>
    queueMicrotask(() => {
      navigated = navigated || (!event.defaultPrevented && event.downloadRequest == null)
    })
  // A form that a script submits navigates only after the script has ended. This event comes at once. It bubbles, and
  // also comes when a page only reads a form, so it proves nothing by itself.
  const onFormData = () => {
    navigated = navigated || null
  }
  const canListen = globalThis.navigation && navigation.addEventListener
  let values
  try {
    values = readArguments(json, nodes)
  } catch (error) {
    return createErrorAnswer(error, navigated)
  }
  if (canListen) {
    navigation.addEventListener('navigate', onNavigate)
  }
  addEventListener('formdata', onFormData, true)
  try {
    // An error from the script itself is left to fail the BiDi command, which reports its stack frames.
    const result = usesCallback ? await callWithCallback(script, values) : await script.apply(window, values)
    try {
      return createAnswer(result, navigated)
    } catch (error) {
      return createErrorAnswer(error, navigated)
    }
  } finally {
    removeEventListener('formdata', onFormData, true)
    if (canListen) {
      navigation.removeEventListener('navigate', onNavigate)
    }
  }
}

// The script is called outside the promise's executor, so that an error it throws at once keeps its own stack frames:
// Firefox reports an error thrown in an executor with the frames of the code that awaited the promise instead.
function callWithCallback(script, values) {
  let finish
  let fail
  const done = new Promise((resolve, reject) => {
    finish = resolve
    fail = reject
  })
  Promise.resolve(script.apply(window, [...values, finish])).catch(fail)
  return done
}
