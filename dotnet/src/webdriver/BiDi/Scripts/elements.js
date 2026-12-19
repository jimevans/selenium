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
import { classicError } from './values.js'

const BOOLEAN_ATTRIBUTES = [
  'allowfullscreen',
  'allowpaymentrequest',
  'allowusermedia',
  'async',
  'autofocus',
  'autoplay',
  'checked',
  'compact',
  'complete',
  'controls',
  'declare',
  'default',
  'defaultchecked',
  'defaultselected',
  'defer',
  'disabled',
  'ended',
  'formnovalidate',
  'hidden',
  'indeterminate',
  'iscontenteditable',
  'ismap',
  'itemscope',
  'loop',
  'multiple',
  'muted',
  'nohref',
  'nomodule',
  'noresize',
  'noshade',
  'novalidate',
  'nowrap',
  'open',
  'paused',
  'playsinline',
  'pubdate',
  'readonly',
  'required',
  'reversed',
  'scoped',
  'seamless',
  'seeking',
  'selected',
  'truespeed',
  'typemustmatch',
  'willvalidate',
]

// Does nothing. Calling it is enough to find out whether its arguments are still in the document.
export function checkArguments() {}

// Searches by XPath when the browser's own search fails, to support the namespaces that the document declares and to
// tell a bad expression from any other problem.
export function findByXPath(expression, root) {
  try {
    const resolver = document.createNSResolver(document.documentElement)
    const found = document.evaluate(
      expression,
      root || document,
      resolver,
      XPathResult.ORDERED_NODE_SNAPSHOT_TYPE,
      null,
    )
    const nodes = []
    for (let i = 0; i < found.snapshotLength; i++) {
      nodes.push(found.snapshotItem(i))
    }
    return nodes
  } catch (error) {
    throw classicError('invalid selector', 'invalid selector: ' + error.message)
  }
}

export function getActiveElement() {
  const active = document.activeElement || document.body
  if (!active) {
    throw classicError('no such element', 'The document has no active element')
  }
  return active
}

export function getPageSource() {
  const root = document.documentElement
  return root ? root.outerHTML || new XMLSerializer().serializeToString(document) : ''
}

export function getTagName(element) {
  return element.tagName.toLowerCase()
}

export function getDomAttribute(element, name) {
  if (BOOLEAN_ATTRIBUTES.includes(name.toLowerCase())) {
    return element.hasAttribute(name) ? 'true' : null
  }
  return element.getAttribute(name)
}

export function getCssValue(element, name) {
  const style = getComputedStyle(element)
  return style ? style.getPropertyValue(name) : ''
}

export function isEnabled(element) {
  const type = document.contentType
  if (/xml/.test(type) && type !== 'application/xhtml+xml') {
    return false
  }
  return !element.matches(':disabled')
}

export function isSelected(element) {
  if (element.localName === 'option') {
    return element.selected
  }
  return element.localName === 'input' && ['checkbox', 'radio'].includes(element.type) && element.checked
}

// Gets the position of an element in the document.
export function getRect(element) {
  const { x, y, width, height } = element.getBoundingClientRect()
  return { x: x + scrollX, y: y + scrollY, width, height }
}

// Gets the position of an element in the part of the document that is in view.
export function getViewportRect(element) {
  const { x, y, width, height } = element.getBoundingClientRect()
  return { x, y, width, height }
}

export function getViewportSize() {
  return { width: innerWidth, height: innerHeight }
}

export function getFrameByIndex(index) {
  if (index < 0 || index >= window.length) {
    throw classicError('no such frame', 'No frame at index ' + index)
  }
  return window[index]
}

export function getFrameByElement(element) {
  if (!element.contentWindow) {
    throw classicError('no such frame', 'The element is not a frame')
  }
  return element.contentWindow
}

// Finds where a frame's content starts in the document that holds it.
export function getFrameOffset(element) {
  const rect = element.getBoundingClientRect()
  const style = getComputedStyle(element)
  return {
    x: rect.x + element.clientLeft + parseFloat(style.paddingLeft),
    y: rect.y + element.clientTop + parseFloat(style.paddingTop),
  }
}

// Brings an element into view, unless all of it is.
export function scrollIntoView(element) {
  const rect = element.getBoundingClientRect()
  if (rect.top < 0 || rect.left < 0 || rect.bottom > innerHeight || rect.right > innerWidth) {
    element.scrollIntoView({ behavior: 'instant', block: 'end', inline: 'nearest' })
  }
}
