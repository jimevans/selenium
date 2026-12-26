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
// Chrome can answer a click before it announces the navigation that the click started, so when events are silent this
// count is the only way to know.
let count = 0

let documentMark

export function startCounting() {
  if (!globalThis.navigation) {
    return
  }
  globalThis.navigation.addEventListener('navigate', (event) => {
    // The page can cancel a navigation, and a download never shows a page. Both are known once its own listeners have
    // run. Nor is there a page to wait for if the document stays the same.
    queueMicrotask(() => {
      if (!event.defaultPrevented && event.downloadRequest == null && !event.destination.sameDocument) {
        count++
      }
    })
  })
}

// Forgets navigations that were already under way. Call it before input that might start one.
export function resetNavigations() {
  count = 0
}

// Lets the page's pending zero-delay work run, then says whether a navigation has begun since the last time this was
// asked. A navigation that led nowhere is so reported only once.
export async function hasNavigated() {
  await new Promise((resolve) => setTimeout(() => setTimeout(resolve, 0), 0))
  const navigated = count > 0
  count = 0
  return navigated
}

// Marks the document, so that getMarkedState can tell when another has taken its place. The mark is different each
// time, because an earlier document can come back from the browser's cache.
export function markDocument(mark) {
  documentMark = mark
}

// Returns null for the document that was marked, or how far a different one has loaded.
export function getMarkedState(mark) {
  return documentMark === mark ? null : document.readyState
}
