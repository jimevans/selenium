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
import { scrollIntoView } from './elements.js'
import { resetNavigations } from './navigation.js'
import { classicError } from './values.js'

// Gets ready for a sequence of actions. Returns where each element is, as the point a pointer would move to. Scrolling
// from an element first brings it into view, as classic drivers do, so that ScrollToElement works. So does moving to an
// element whose center a pointer could not reach.
export function prepareActions(elements, scrolled) {
  resetNavigations()
  scrolled.forEach(scrollIntoView)
  elements.forEach(bringWithinReach)
  return elements.map((element) => {
    const rect = element.getClientRects()[0] || element.getBoundingClientRect()
    let left = Math.max(0, rect.left)
    let right = Math.min(innerWidth, rect.right)
    let top = Math.max(0, rect.top)
    let bottom = Math.min(innerHeight, rect.bottom)
    if (right < left || bottom < top) {
      ;({ left, right, top, bottom } = rect)
    }
    return { x: Math.floor((left + right) / 2), y: Math.floor((top + bottom) / 2) }
  })
}

// Scrolls an element into view if a pointer could not reach its center, for example because a parent that overflows
// hides it. Chromedriver does this for a pointer that moves to an element; Chrome's BiDi input and geckodriver do not,
// so the pointer lands on whatever hides the element.
// TODO: once browsers implement a BiDi action that scrolls an element into view, put that action at the start of the
// action sequences for clicking, dragging and typing, and remove this from prepareActions.
function bringWithinReach(element) {
  const rect = element.getBoundingClientRect()
  const hit = element.ownerDocument.elementFromPoint(rect.left + rect.width / 2, rect.top + rect.height / 2)
  if (!hit || !element.contains(hit)) {
    element.scrollIntoView({ behavior: 'instant', block: 'nearest', inline: 'nearest' })
  }
}

// Selects an option as a click would. The list that shows it is not part of the page, so the mouse cannot.
export function selectOption(element) {
  const list = element.closest('select')
  const mouse = (type) =>
    list.dispatchEvent(new MouseEvent(type, { bubbles: true, cancelable: true, view: list.ownerDocument.defaultView }))
  const change = (type) => list.dispatchEvent(new Event(type, { bubbles: true }))
  const group = element.parentNode
  const isDisabled = element.disabled || list.disabled || (group.localName === 'optgroup' && group.disabled)

  list.scrollIntoView({ behavior: 'instant', block: 'nearest', inline: 'nearest' })
  mouse('mouseover')
  mouse('mousemove')
  mouse('mousedown')
  list.focus()
  if (element.localName === 'option' && !isDisabled) {
    const before = element.selected
    element.selected = list.multiple ? !before : true
    if (element.selected !== before) {
      change('input')
      change('change')
    }
  }
  mouse('mouseup')
  mouse('click')
}

// Does what Element Send Keys requires before keys are pressed. Returns "file" for a file input, "set" if the value was
// set because the control cannot be typed into, and "type" otherwise.
export function prepareSendKeys(element, text, strictFileInteractability) {
  resetNavigations()
  if (element.localName === 'input' && element.type === 'file') {
    if (!element.multiple && text.includes('\n')) {
      throw classicError('invalid argument', 'The element can not hold multiple files')
    }
    if (strictFileInteractability) {
      focusControl(element)
    }
    return 'file'
  }
  if (element.localName === 'input' && ['color', 'range'].includes(element.type)) {
    element.focus()
    element.value = text
    element.dispatchEvent(new Event('input', { bubbles: true }))
    element.dispatchEvent(new Event('change', { bubbles: true }))
    return 'set'
  }

  scrollIntoView(element)
  if (element.isContentEditable || document.designMode === 'on') {
    focusEditable(element)
  } else {
    focusControl(element)
  }
  return 'type'
}

function focusEditable(element) {
  const selection = getSelection()
  const isFocused =
    document.hasFocus() && element.contains(document.activeElement) && element.contains(selection.focusNode)
  // The body counts as active even when the frame it is in does not have the focus.
  window.focus()
  let host = element
  while (host.parentElement && host.parentElement.isContentEditable) {
    host = host.parentElement
  }
  if (!host.contains(document.activeElement) || document.activeElement === document.body) {
    host.focus()
  }
  if (!isFocused) {
    const range = document.createRange()
    range.selectNodeContents(element)
    range.collapse(false)
    selection.removeAllRanges()
    selection.addRange(range)
  }
}

function focusControl(element) {
  const root = element.getRootNode()
  const isActive = () => root.activeElement === element
  if (isActive()) {
    return
  }
  if (document.activeElement && document.activeElement !== document.body) {
    document.activeElement.blur()
  }
  element.focus()
  if (!isActive() && element !== document.body && element !== document.documentElement) {
    throw classicError('element not interactable', 'The element cannot be reached by keyboard')
  }
  if (typeof element.value === 'string' && element.setSelectionRange) {
    try {
      element.setSelectionRange(element.value.length, element.value.length)
    } catch (e) {
      // Not every kind of input has a caret.
    }
  }
}
