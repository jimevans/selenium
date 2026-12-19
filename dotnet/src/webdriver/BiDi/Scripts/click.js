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
import { resetNavigations } from './navigation.js'
import { classicError } from './values.js'

// How long a scrollbar stays over the edge of the page after scrolling, with plenty to spare.
const SCROLLBAR_LIMIT = 2000

// Does what Element Click requires before the mouse is used. Returns the point to click, or "option" if the element
// has to be selected with selectOption instead.
export async function prepareClick(element) {
  resetNavigations()
  if (element.localName === 'input' && element.type === 'file') {
    throw classicError('invalid argument', 'A file input cannot be clicked. Send the path of a file to it instead.')
  }
  if (isInSelect(element)) {
    return 'option'
  }
  if (!findRect(element)) {
    throw classicError('element not interactable', 'The element has no size and location')
  }

  const target = element.localName === 'area' ? findImage(element) : element
  const isInFrame = window.parent !== window
  let visible = new DOMRect(0, 0, innerWidth, innerHeight)
  let point = findPoint(element, visible)
  let found = findElementAt(point)
  // A frame can show all of an element while the page around the frame does not. Only an observer can tell.
  const isCutOff = isInFrame && (await observe(target)).intersectionRatio < 1
  if (isCutOff || !isWhollyInView(element) || !receivesClick(element, found)) {
    // Something fixed to an edge of the page can cover the element, so more than one position may be needed.
    for (const block of ['center', 'end', 'start']) {
      target.scrollIntoView({ behavior: 'instant', block, inline: 'nearest' })
      if (isInFrame) {
        visible = (await observe(target)).intersectionRect
      }
      point = findPoint(element, visible)
      found = findElementAt(point)
      if (receivesClick(element, found)) {
        break
      }
    }
  }
  if (!point) {
    throw classicError('element not interactable', 'The element could not be scrolled into view')
  }

  // Scrolling shows a scrollbar over the edge of the page for about a second. It is part of whatever scrolls.
  const limit = performance.now() + SCROLLBAR_LIMIT
  while (!receivesClick(element, found) && found && found.contains(element) && performance.now() < limit) {
    await new Promise((resolve) => setTimeout(resolve, 20))
    found = findElementAt(point)
  }
  if (!receivesClick(element, found)) {
    throw classicError(
      'element click intercepted',
      `Element ${describe(element)} is not clickable at point (${point.x}, ${point.y}). ` +
        `Other element would receive the click: ${found ? describe(found) : 'none'}`,
    )
  }
  return point
}

function isInSelect(element) {
  if (element.localName !== 'option' && element.localName !== 'optgroup') {
    return false
  }
  const list = element.closest('select, datalist')
  if (!list || list.localName !== 'select') {
    return false
  }
  if (!list.getClientRects().length) {
    throw classicError('element not interactable', 'The list that holds the option is not displayed')
  }
  return true
}

// Finds the first part of an element that has a size, which can belong to one of its children.
function findRect(element) {
  if (element.localName === 'area') {
    return findAreaRect(element)
  }
  const own = [...element.getClientRects()].find((rect) => rect.width > 0 && rect.height > 0)
  if (own) {
    return own
  }
  for (const child of element.children) {
    const rect = findRect(child)
    if (rect) {
      return rect
    }
  }
  return null
}

function findImage(area) {
  const map = area.closest('map')
  return map && document.querySelector(`img[usemap="#${CSS.escape(map.name)}"]`)
}

function findAreaRect(area) {
  const image = findImage(area)
  if (!image) {
    return null
  }
  const box = image.getBoundingClientRect()
  const numbers = area.coords.split(/[\s,]+/).map(Number)
  if (area.shape === 'circle') {
    const [x, y, radius] = numbers
    return new DOMRect(box.x + x - radius, box.y + y - radius, 2 * radius, 2 * radius)
  }
  if (area.shape === 'default' || numbers.length < 4) {
    return box
  }
  const xs = numbers.filter((_, i) => i % 2 === 0)
  const ys = numbers.filter((_, i) => i % 2 === 1)
  const x = Math.min(...xs)
  const y = Math.min(...ys)
  return new DOMRect(box.x + x, box.y + y, Math.max(...xs) - x, Math.max(...ys) - y)
}

// Finds the middle of the part of an element that is inside a rectangle.
function findPoint(element, visible) {
  const rect = findRect(element)
  if (!rect) {
    return null
  }
  const left = Math.max(visible.left, rect.left)
  const right = Math.min(visible.right, rect.right)
  const top = Math.max(visible.top, rect.top)
  const bottom = Math.min(visible.bottom, rect.bottom)
  if (right <= left || bottom <= top) {
    return null
  }
  return { x: Math.floor((left + right) / 2), y: Math.floor((top + bottom) / 2) }
}

function isWhollyInView(element) {
  const rect = findRect(element)
  return rect.top >= 0 && rect.left >= 0 && rect.bottom <= innerHeight && rect.right <= innerWidth
}

function findElementAt(point) {
  if (!point) {
    return null
  }
  let found = document.elementFromPoint(point.x, point.y)
  while (found && found.shadowRoot) {
    const inner = found.shadowRoot.elementFromPoint(point.x, point.y)
    if (!inner || inner === found) {
      break
    }
    found = inner
  }
  return found
}

function receivesClick(element, found) {
  if (element.localName === 'area') {
    return true
  }
  const root = element.getRootNode()
  if (root instanceof ShadowRoot && root.mode === 'closed') {
    return true
  }
  for (let node = found; node; node = node.assignedSlot || node.parentNode || node.host) {
    if (node === element) {
      return true
    }
  }
  return false
}

function observe(element) {
  return new Promise((resolve) => {
    const observer = new IntersectionObserver((entries) => {
      observer.disconnect()
      resolve(entries[0])
    })
    observer.observe(element)
  })
}

function describe(element) {
  const text = element.cloneNode(false).outerHTML || element.nodeName
  return element.childNodes.length && text.includes('></') ? text.replace('></', '>...</') : text
}
