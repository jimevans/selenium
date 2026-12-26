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
// Arguments and results cross the connection as JSON text, with a list of the nodes it refers to. BiDi's own
// serialization would lose values that classic WebDriver keeps, such as those of a DOMRect, an object with toJSON, or
// one that is referenced twice.

const REFERENCE = '__seleniumRef'

// The spec's collections, and DOMTokenList, which classic drivers also return as a list.
const LISTS = [
  'Array',
  'Arguments',
  'DOMTokenList',
  'FileList',
  'HTMLAllCollection',
  'HTMLCollection',
  'HTMLFormControlsCollection',
  'HTMLOptionsCollection',
  'NodeList',
  'RadioNodeList',
]

// Creates an error that classic WebDriver has a code for.
export function classicError(code, message) {
  return Object.assign(new Error(message), { seleniumError: code })
}

// Reads arguments, putting nodes in place of the references to them.
export function readArguments(json, nodes) {
  return JSON.parse(json, (key, value) => {
    if (!value || typeof value !== 'object' || typeof value[REFERENCE] !== 'number') {
      return value
    }
    const node = nodes[value[REFERENCE]]
    // Firefox keeps the last few documents, whose elements still count as connected.
    if (!node || !node.isConnected || node.ownerDocument !== document) {
      throw value.shadow
        ? classicError('detached shadow root', 'The shadow root is no longer attached to the document')
        : classicError('stale element reference', 'The element is not in the current document')
    }
    return node
  })
}

// Creates an answer: a status, whether a navigation began (null if that is not known yet), then either the result as JSON text followed by the nodes
// it refers to, or a message.
export function createAnswer(result, navigated) {
  const nodes = []
  const text = write(result, [], nodes)
  return ['ok', navigated, text, ...nodes]
}

// Creates the answer for a script that failed.
export function createErrorAnswer(error, navigated) {
  if (error && error.seleniumError) {
    return [error.seleniumError, navigated, error.message]
  }
  const text = error && error.message !== undefined ? error.message : String(error)
  const stack = error && error.stack ? '\n' + error.stack : ''
  return ['javascript error', navigated, 'javascript error: ' + text + stack]
}

// The JSON is put together by hand because some pages add a toJSON of their own to arrays.
function write(value, parents, nodes) {
  switch (typeof value) {
    case 'undefined':
    case 'symbol':
      return 'null'
    case 'boolean':
      return String(value)
    case 'number':
      return Number.isFinite(value) ? String(value) : 'null'
    case 'bigint':
      throw new TypeError('A BigInt cannot be returned')
    case 'string':
      return JSON.stringify(value)
  }
  if (value === null) {
    return 'null'
  }

  const kind = getNodeKind(value)
  if (kind) {
    // Chrome only gives the ID of a node the first time it appears.
    if (!nodes.includes(value)) {
      nodes.push(value)
    }
    return `{"${REFERENCE}":${nodes.indexOf(value)},"kind":"${kind}"}`
  }

  if (parents.includes(value)) {
    throw new TypeError('The returned object refers to itself')
  }
  const path = [...parents, value]
  if (isList(value)) {
    const items = []
    for (let i = 0; i < value.length; i++) {
      items.push(write(value[i], path, nodes))
    }
    return `[${items.join(',')}]`
  }
  if (typeof value.toJSON === 'function') {
    return write(value.toJSON(), path, nodes)
  }
  const properties = Object.keys(value).map((key) => `${JSON.stringify(key)}:${write(value[key], path, nodes)}`)
  return `{${properties.join(',')}}`
}

function getNodeKind(value) {
  if (isWindow(value)) {
    return 'window'
  }
  if (value.nodeType === 1 && typeof value.nodeName === 'string') {
    if (!value.isConnected) {
      throw classicError('stale element reference', 'The returned element is not in the document')
    }
    return 'element'
  }
  return value.nodeType === 11 && value.host ? 'shadow' : null
}

function isWindow(value) {
  try {
    return value.window === value
  } catch (e) {
    return false
  }
}

function isList(value) {
  return (
    Array.isArray(value) ||
    (ArrayBuffer.isView(value) && 'length' in value) ||
    LISTS.includes(Object.prototype.toString.call(value).slice(8, -1))
  )
}
