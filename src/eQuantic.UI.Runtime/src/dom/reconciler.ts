/**
 * eQuantic.UI Runtime - Efficient DOM Reconciliation
 *
 * Implements a virtual DOM diffing and patching algorithm
 * to minimize DOM operations and preserve state.
 */

import { HtmlNode, EventHandler } from '../core/types';
import { plainBag } from '../utils/dictionary';

/** Whether a bag holds `key` itself, never through its prototype. */
const hasOwn = (bag: object, key: string): boolean => Object.prototype.hasOwnProperty.call(bag, key);
import { keepSectionValues } from './section-values';
import { claimedByShortcut } from './shortcuts';

/**
 * The MOUNT hook: a reserved `events` key that is not a DOM event — the reconciler calls it once,
 * with the element, right after that element is in the document. It exists because some contracts
 * (TextEntry.Autofocus) need the real node the moment it appears, and a lowering has no other way
 * to reach it. Deferred by a microtask so the element is attached (creation and insertion are
 * separate steps of the same synchronous render).
 */
export const MOUNTED_HOOK = 'eq:mounted';

/** The mark a click handler of the runtime's own carries when it needs the event (#1081): see
 * {@link clickWithEvent}. */
const WANTS_THE_EVENT = Symbol('eq:wantsTheEvent');

/**
 * A click handler that is handed the event, which a click is not by default: C# declares `OnClick` as an
 * `Action`, so the page calls a click handler with nothing, and an event passed to a transpiled method
 * would fill its first optional parameter. The runtime's own lowering marks the one click that needs the
 * event, as the sheet's does to find the cell a reader activated (#1081); nothing an app writes is marked.
 */
export function clickWithEvent<T extends (event: MouseEvent) => void>(handler: T): T {
  (handler as unknown as Record<symbol, boolean>)[WANTS_THE_EVENT] = true;
  return handler;
}

/**
 * The server's mark on a subtree it laid out on widths it could not MEASURE (the C#
 * `WebLoweringVisitor.UnmeasuredMark`, written as a data attribute): it has no fonts, so a
 * component whose geometry is text geometry was built on zeros there. Hydration draws that subtree
 * rather than adopting it.
 */
export const UNMEASURED_MARK = 'data-eq-unmeasured';

function runMountHook(element: Element, handler: EventHandler): void {
  const run = () => (handler as unknown as (el: Element) => void)(element);
  // After the next FRAME, not just the next microtask: an element that appears inside a layer which
  // is itself transitioning from `visibility:hidden` is not focusable until the style lands, and
  // `focus()` on a hidden element silently does nothing. A timer backstop covers hidden tabs, where
  // no frame is ever coming.
  if (typeof requestAnimationFrame === 'function') {
    let done = false;
    const once = () => {
      if (done) return;
      done = true;
      run();
    };
    requestAnimationFrame(once);
    setTimeout(once, 50);
    return;
  }
  if (typeof queueMicrotask === 'function') queueMicrotask(run);
  else Promise.resolve().then(run);
}

/**
 * Hydration result for debugging
 */
export interface HydrationResult {
  success: boolean;
  attachedListeners: number;
  warnings: string[];
  /**
   * What the client's tree said differently from the server's markup, which hydration wrote over in
   * silence (#1302): a text, an attribute. Recorded so a page's test can say the two disagreed (#1775),
   * since a label the browser drew blank over the server's text is a page that broke only once it
   * hydrated. Empty when the two agree.
   */
  differences: HydrationDifference[];
}

/** One place where the client's tree and the server's markup said different things (#1775). */
export interface HydrationDifference {
  /** A text node's content, one attribute of an element, or an element only the server wrote. */
  kind: 'text' | 'attribute' | 'element';
  /** The element, as a path from the hydrated root (`div > section:nth-child(2) > p`). */
  where: string;
  /** The attribute's name; absent for a text. */
  name?: string;
  /** What the server wrote (an element's tag), or null where it wrote nothing. */
  server: string | null;
  /** What the client's tree says, or null where it says nothing (an empty text is ''). */
  client: string | null;
}

/** Whether two class attributes name the same classes, whatever their order: CSS reads them as a set. */
function sameClasses(server: string | null, client: string | null): boolean {
  const classes = (value: string | null) => [...new Set((value ?? '').split(/\s+/).filter(Boolean))].sort().join(' ');
  return classes(server) === classes(client);
}

/** The element as a path a reader can find: each step its tag, with its place among same-tag siblings. */
function pathOf(element: Element | null): string {
  const steps: string[] = [];
  for (let at = element; at && at.parentElement && at.tagName.toLowerCase() !== 'body'; at = at.parentElement) {
    if (at.id) {
      steps.unshift(`${at.tagName.toLowerCase()}#${at.id}`);
      break;
    }
    const same = Array.from(at.parentElement.children).filter((child) => child.tagName === at!.tagName);
    const step = at.tagName.toLowerCase();
    steps.unshift(same.length > 1 ? `${step}:nth-of-type(${same.indexOf(at) + 1})` : step);
  }
  return steps.join(' > ');
}

/** What an element with words of its own holds, once asked. */
const heldWithItsWords = new WeakMap<HtmlNode, HtmlNode[]>();

/**
 * What an element holds in the document. Words of its own (C# `HtmlNode.TextContent`), which the server writes before its
 * children, are a text before them, and one with a text that follows, as the browser reads the two. The node stays as the
 * app made it, and the app may read it again.
 */
export function childrenOf(node: HtmlNode): HtmlNode[] {
  const children = node.children ?? [];
  if (!node.textContent || node.tag === '#text') return children;
  let held = heldWithItsWords.get(node);
  if (!held) {
    const next = children[0]?.tag === '#text' ? children[0] : null;
    const words = node.textContent + (next?.textContent ?? '');
    held = [{ tag: '#text', attributes: {}, events: {}, children: [], textContent: words }, ...children.slice(next ? 1 : 0)];
    heldWithItsWords.set(node, held);
  }
  return held;
}

/** Whether what `element` holds is its own to say: a custom element's script wrote it, or a person writes in it. */
const saysItself = (element: Element): boolean =>
  element.localName.includes('-') || (element as Partial<HTMLElement>).isContentEditable === true;

/**
 * Moves an element the reconciler keeps to its new place among its siblings, keeping what a move would take from it
 * (#2500). `insertBefore` takes a node out and puts it back, and the browser drops the focus of what it takes out
 * (measured in Chromium and in happy-dom), so a keyed item the person was in lost its focus when a rebuild reordered
 * its list. `moveBefore` moves the node whole where the browser has it; elsewhere the focus is given back to the
 * element that held it, without scrolling to it.
 */
function moveKept(parent: Node, node: Node, anchor: Node | null): void {
  const movable = parent as Node & { moveBefore?: (node: Node, child: Node | null) => void };
  if (typeof movable.moveBefore === 'function' && node.isConnected && parent.isConnected) {
    try {
      movable.moveBefore(node, anchor);
      return;
    } catch {
      // A node `moveBefore` refuses (another document, a parent it cannot hold) moves the old way.
    }
  }
  const held = focusedIn(node);
  parent.insertBefore(node, anchor);
  if (held && node.ownerDocument?.activeElement !== held) held.focus({ preventScroll: true });
}

/** The element that holds the focus where it is `node` or inside it, else null. */
function focusedIn(node: Node): HTMLElement | null {
  const active = node.ownerDocument?.activeElement as HTMLElement | null | undefined;
  return active && active !== node.ownerDocument?.body && node.contains(active) ? active : null;
}

const HEADING = /^h[1-6]$/;

export class Reconciler {
  private eventListeners: WeakMap<Element, Map<string, EventHandler>> = new WeakMap();

  /**
   * Elements that currently have attached listeners. WeakMap is not iterable,
   * so this companion set lets dispose() actually detach listeners from the DOM.
   */
  private trackedElements: Set<Element> = new Set();

  private static readonly SVG_NS = 'http://www.w3.org/2000/svg';

  /**
   * HTML boolean attributes: presence means true, absence means false.
   * The value string is irrelevant — `disabled="false"` still disables.
   */
  private static readonly BOOLEAN_ATTRS = new Set([
    'disabled',
    'checked',
    'selected',
    'readonly',
    'multiple',
    'required',
    'hidden',
    'open',
    'autofocus',
    'autoplay',
    'controls',
    'loop',
    'muted',
    'novalidate',
    'formnovalidate',
    'reversed',
    'async',
    'defer',
    'nomodule',
    'playsinline',
    'allowfullscreen',
    'default',
    'ismap',
    'itemscope',
  ]);

  /** Boolean attributes whose matching DOM property name is not the lowercase attribute name. */
  private static readonly BOOLEAN_PROP = new Map<string, string>([
    ['readonly', 'readOnly'],
    ['novalidate', 'noValidate'],
    ['formnovalidate', 'formNoValidate'],
    ['nomodule', 'noModule'],
    ['ismap', 'isMap'],
    ['playsinline', 'playsInline'],
    ['allowfullscreen', 'allowFullscreen'],
  ]);

  /**
   * Whether a node must be created in the SVG namespace. True for an <svg>
   * root, and for any descendant of an SVG element except a <foreignObject>
   * subtree (whose children switch back to the HTML namespace).
   */
  private isSvgContext(node: HtmlNode, parent?: Node): boolean {
    if (node.tag === 'svg') return true;
    const el = parent as Element | null;
    return !!el && el.namespaceURI === Reconciler.SVG_NS && el.localName !== 'foreignObject';
  }

  /**
   * Reconcile (diff and patch) old and new virtual DOM trees
   */
  reconcile(
    parentElement: Element,
    oldNode: HtmlNode | null,
    newNode: HtmlNode | null,
    index: number = 0,
  ): void {
    const currentElement = parentElement.childNodes[index] as HTMLElement | Text | null;

    // Case 1: No old node - create new element
    if (!oldNode && newNode) {
      const newElement = this.createDomElement(newNode, parentElement);
      if (currentElement) {
        parentElement.insertBefore(newElement, currentElement);
      } else {
        parentElement.appendChild(newElement);
      }
      return;
    }

    // Case 2: No new node - remove old element (exit motion defers a departing overlay layer)
    if (!newNode) {
      if (currentElement) {
        this.removeChildWithExit(parentElement, currentElement);
      }
      return;
    }

    // At this point, both oldNode and newNode are guaranteed to be non-null
    if (!oldNode || !newNode) {
      return; // This should never happen, but satisfies TypeScript
    }

    // Case 2b: the DOM is MISSING a node the tree says is there. An EMPTY text node writes nothing into
    // HTML, so one the tree holds is not in the served page. The lowerings write none (`textLeaves`, #2100),
    // and an escape hatch's tree still may: every later patch then landed on `undefined` and returned in
    // silence, so a text that began empty never showed the words it was given. Create what is missing instead.
    if (!currentElement) {
      parentElement.appendChild(this.createDomElement(newNode, parentElement));
      return;
    }

    // Case 3: Different node types - replace
    if (this.isDifferentNodeType(oldNode, newNode)) {
      if (oldNode.key === newNode.key && HEADING.test(oldNode.tag) && HEADING.test(newNode.tag)) {
        this.writeAtLevel(parentElement, currentElement as Element, oldNode, newNode);
        return;
      }
      const newElement = this.createDomElement(newNode, parentElement);
      if (currentElement) {
        this.cleanupEventListeners(currentElement);
        parentElement.replaceChild(newElement, currentElement);
      } else {
        parentElement.appendChild(newElement);
      }
      return;
    }

    // Case 4: Same node type - update in place
    if (currentElement) {
      // Text nodes
      if (newNode.tag === '#text') {
        if (oldNode.textContent !== newNode.textContent) {
          currentElement.textContent = newNode.textContent || '';
        }
        return;
      }

      // Comment nodes
      if (newNode.tag === '#comment') {
        const text = plainBag(newNode.attributes).text || '';
        if (currentElement instanceof Comment) {
          if (currentElement.textContent !== text) {
            currentElement.textContent = text;
          }
        }
        return;
      }

      // Element nodes
      // Element (not HTMLElement) — SVG icons are SVGElement and must reconcile too.
      if (currentElement instanceof Element) {
        // `plainBag`: a node a consumer's C# built carries the runtime's Dictionary (types.ts).
        this.updateAttributes(currentElement, plainBag(oldNode.attributes), plainBag(newNode.attributes));
        this.updateEventListeners(currentElement, plainBag(oldNode.events), plainBag(newNode.events));
        this.reconcileChildren(currentElement, childrenOf(oldNode), childrenOf(newNode));
        this.showWhatThePageHolds(currentElement, newNode);
      }
    }
  }

  /**
   * Writes a heading at its new level (#2675). A level is the element's tag, so a title that goes from level 1 to 2
   * needs another element, and it alone is new: what the heading held moves into it and is updated there, as in a
   * heading that kept its level. So a link in the title is still the element a dialog opened from it gives the focus
   * back to, and it keeps the focus a person had on it, given back without scrolling because the browser drops the
   * focus of what it moves.
   */
  private writeAtLevel(parentElement: Element, heading: Element, oldNode: HtmlNode, newNode: HtmlNode): void {
    const held = focusedIn(heading);
    const written = this.createDomElement({ ...newNode, children: [] }, parentElement) as HTMLElement;
    written.append(...Array.from(heading.childNodes));
    this.cleanupEventListeners(heading);
    parentElement.replaceChild(written, heading);
    (held === heading ? written : held)?.focus({ preventScroll: true });
    this.reconcileChildren(written, oldNode.children || [], newNode.children || []);
  }

  /**
   * A text control the page controls shows what the page holds. The attribute is only the default:
   * once a person has typed, what the control shows lives on its `.value`, and the old tree says
   * nothing about it. Comparing tree to tree, a page that reset a field in the same render as the
   * typing that filled it held `""` both times, wrote nothing, and left the typed text showing over
   * an empty field (#1026). So the live value is what is compared, for a control with an `input`
   * handler: one without has no page behind it, and stays what the person made it. A textarea's
   * attribute is no value at all, and its text child stops counting the moment it is typed in.
   */
  private showWhatThePageHolds(element: Element, node: HtmlNode): void {
    if (!(element instanceof HTMLInputElement || element instanceof HTMLTextAreaElement)) return;
    if (!hasOwn(plainBag(node.events), 'input')) return;
    const held =
      element instanceof HTMLTextAreaElement
        ? childrenOf(node).map((child) => child.textContent ?? '').join('')
        : plainBag(node.attributes)['value'];
    if (held !== undefined && element.value !== held) element.value = held;
  }

  /**
   * Check if nodes are different types
   */
  private isDifferentNodeType(oldNode: HtmlNode, newNode: HtmlNode): boolean {
    return oldNode.tag !== newNode.tag || oldNode.key !== newNode.key;
  }

  /**
   * Create a DOM element from virtual node
   */
  createDomElement(node: HtmlNode, parent?: Node): Node {
    // Text node
    if (node.tag === '#text') {
      return document.createTextNode(node.textContent || '');
    }

    // Comment node
    if (node.tag === '#comment') {
      return document.createComment(plainBag(node.attributes).text || '');
    }

    // Create element. SVG tags must use the SVG namespace, otherwise the
    // browser creates inert HTMLUnknownElements that never render.
    const element: Element = this.isSvgContext(node, parent)
      ? document.createElementNS(Reconciler.SVG_NS, node.tag)
      : document.createElement(node.tag);

    // Set attributes
    if (node.attributes) {
      for (const [key, value] of Object.entries(plainBag(node.attributes))) {
        if (value !== undefined && value !== null) {
          this.applyAttribute(element, key, value);
        }
      }
    }

    // Attach event handlers
    if (node.events) {
      this.attachEventListeners(element, plainBag(node.events));
    }

    // Render children (pass this element as parent to propagate SVG context)
    for (const child of childrenOf(node)) {
      element.appendChild(this.createDomElement(child, element));
    }

    return element;
  }

  /**
   * Apply attribute or property to element
   */
  private applyAttribute(element: Element, key: string, value: any): void {
    if (value === undefined || value === null) {
      element.removeAttribute(key);
      if (
        key === 'value' &&
        (element instanceof HTMLInputElement || element instanceof HTMLTextAreaElement)
      ) {
        element.value = '';
      }
      if (key === 'checked' && element instanceof HTMLInputElement) {
        element.checked = false;
      }
      return;
    }

    const strValue = String(value);

    // Boolean attributes: a falsy value must remove the attribute, never emit
    // `disabled="false"` (which still disables) or check on `checked="false"`.
    if (Reconciler.BOOLEAN_ATTRS.has(key)) {
      const on = value !== false && strValue !== 'false';
      if (on) {
        element.setAttribute(key, '');
      } else {
        element.removeAttribute(key);
      }
      const prop = Reconciler.BOOLEAN_PROP.get(key) ?? key;
      if (prop in element) {
        (element as unknown as Record<string, unknown>)[prop] = on;
      }
      return;
    }

    element.setAttribute(key, strValue);

    if (
      key === 'value' &&
      (element instanceof HTMLInputElement || element instanceof HTMLTextAreaElement)
    ) {
      element.value = strValue;
    }
  }

  /**
   * Update element attributes (only changed ones)
   */
  private updateAttributes(
    element: Element,
    oldAttrs: Record<string, string | undefined>,
    newAttrs: Record<string, string | undefined>,
  ): void {
    // Remove old attributes. Own keys only: `in` walks the prototype, so a key a dictionary may
    // hold ("toString", "constructor") stayed present after the next node dropped it.
    for (const key of Object.keys(oldAttrs)) {
      if (!hasOwn(newAttrs, key)) {
        this.applyAttribute(element, key, null);
      }
    }

    // Set new/updated attributes
    for (const [key, value] of Object.entries(newAttrs)) {
      const oldValue = hasOwn(oldAttrs, key) ? oldAttrs[key] : undefined;
      if (value !== oldValue) {
        this.applyAttribute(element, key, value);
      }
    }
  }

  /**
   * Attach event listeners to element
   */
  private attachEventListeners(element: Element, events: Record<string, EventHandler>): void {
    const elementListeners = new Map<string, EventHandler>();
    for (const [eventName, handler] of Object.entries(events)) {
      if (!handler) continue;
      if (eventName === MOUNTED_HOOK) {
        runMountHook(element, handler);
        continue;
      }

      const wrappedHandler = this.createEventHandler(eventName, handler);
      element.addEventListener(eventName, wrappedHandler as unknown as EventListener);
      elementListeners.set(eventName, wrappedHandler as unknown as EventHandler);
    }

    if (elementListeners.size > 0) {
      this.eventListeners.set(element, elementListeners);
      this.trackedElements.add(element);
    }
  }

  /**
   * Update event listeners (remove old, add new)
   */
  private updateEventListeners(
    element: Element,
    oldEvents: Record<string, EventHandler>,
    newEvents: Record<string, EventHandler>,
  ): void {
    const elementListeners = this.eventListeners.get(element) || new Map<string, EventHandler>();

    // Remove old event listeners, by own key as the attributes are.
    for (const eventName of Object.keys(oldEvents)) {
      if (!hasOwn(newEvents, eventName)) {
        const wrapped = elementListeners.get(eventName);
        if (wrapped) {
          element.removeEventListener(eventName, wrapped as unknown as EventListener);
          elementListeners.delete(eventName);
        }
      }
    }

    // Add new/updated event listeners
    for (const [eventName, handler] of Object.entries(newEvents)) {
      const oldHandler = hasOwn(oldEvents, eventName) ? oldEvents[eventName] : undefined;
      // The mount hook is not a DOM event: it fires once, when the element first carries it (a
      // re-render that keeps the hook must NOT re-run it — autofocus would steal focus back).
      if (eventName === MOUNTED_HOOK) {
        if (!oldHandler && handler) runMountHook(element, handler);
        continue;
      }

      // If handler changed, remove old and add new
      if (handler !== oldHandler) {
        // Remove old
        const oldWrapped = elementListeners.get(eventName);
        if (oldWrapped) {
          element.removeEventListener(eventName, oldWrapped as unknown as EventListener);
          elementListeners.delete(eventName);
        }

        // Add new
        if (handler) {
          const wrappedHandler = this.createEventHandler(eventName, handler);
          element.addEventListener(eventName, wrappedHandler as unknown as EventListener);
          elementListeners.set(eventName, wrappedHandler as unknown as EventHandler);
        }
      }
    }

    if (elementListeners.size > 0) {
      this.eventListeners.set(element, elementListeners);
      this.trackedElements.add(element);
    } else {
      this.eventListeners.delete(element);
      this.trackedElements.delete(element);
    }
  }

  /**
   * Create a standardized event handler wrapper
   */
  private createEventHandler(eventName: string, handler: EventHandler): (e: Event) => void {
    return (e: Event) => {
      // 0. A key a Shortcut took reaches no element's own handler (see claimedByShortcut). Escape
      // closing the code editor's find bar also reached the editor, which released its Tab.
      if (eventName === 'keydown' && claimedByShortcut(e)) return;

      // 1. Value Change Events (Input, Change)
      if (eventName === 'change' || eventName === 'input') {
        const value = this.extractEventValue(e);
        (handler as (value: any) => void)(value);
        return;
      }

      // 2. Void events — C# declares OnClick/OnSubmit as Action, so no argument crosses. Click
      // keeps the browser's defaults (a label click must still toggle its checkbox); submit does
      // NOT: OnSubmit is C#'s hand on the form (validate, call a server action), so the browser's
      // own navigate-away submission never runs — the declarative-framework norm. A form that
      // wants native submission simply has no OnSubmit.
      if (eventName === 'click') {
        if ((handler as unknown as Record<symbol, boolean>)[WANTS_THE_EVENT]) handler(e);
        else (handler as () => void)();
        return;
      }
      if (eventName === 'submit') {
        e.preventDefault();
        (handler as () => void)();
        return;
      }

      // 3. General Events
      handler(e);
    };
  }

  /**
   * Extract meaningful value from an event target
   */
  private extractEventValue(e: Event): any {
    const target = e.target as HTMLElement;

    if (target instanceof HTMLInputElement) {
      if (target.type === 'checkbox') {
        return target.checked;
      }
      if (target.type === 'number') {
        return target.valueAsNumber; // Native number support
      }
      if (target.type === 'file') {
        return target.files; // File support
      }
      return target.value;
    }

    if (target instanceof HTMLTextAreaElement) {
      return target.value;
    }

    if (target instanceof HTMLSelectElement) {
      if (target.multiple) {
        return Array.from(target.selectedOptions).map((opt) => opt.value);
      }
      return target.value;
    }

    // Custom elements or contenteditable could go here
    return (target as any).value;
  }

  /**
   * Reconcile children arrays
   */
  /**
   * Reconcile children using Keyed Diffing (Longest Increasing Subsequence)
   * This algorithm is optimized for moving nodes instead of recreating them.
   */
  /**
   * Reconcile children using Keyed Diffing (Longest Increasing Subsequence)
   * This algorithm is optimized for moving nodes instead of recreating them.
   */
  private reconcileChildren(
    parentElement: Element,
    oldChildren: HtmlNode[],
    newChildren: HtmlNode[],
  ): void {
    const oldCh = oldChildren || [];
    const newCh = newChildren || [];

    let oldStartIdx = 0;
    let newStartIdx = 0;
    let oldEndIdx = oldCh.length - 1;
    let newEndIdx = newCh.length - 1;

    let oldStartNode = oldCh[0];
    let newStartNode = newCh[0];
    let oldEndNode = oldCh[oldEndIdx];
    let newEndNode = newCh[newEndIdx];

    const childNodes = parentElement.childNodes;

    // 1. Sync head (prefix optimization)
    while (oldStartIdx <= oldEndIdx && newStartIdx <= newEndIdx) {
      if (!this.isSameKey(oldStartNode, newStartNode)) break;
      this.reconcile(parentElement, oldStartNode, newStartNode, oldStartIdx);
      oldStartNode = oldCh[++oldStartIdx];
      newStartNode = newCh[++newStartIdx];
    }

    // 2. Sync tail (suffix optimization)
    while (oldStartIdx <= oldEndIdx && newStartIdx <= newEndIdx) {
      if (!this.isSameKey(oldEndNode, newEndNode)) break;
      // Note: Reconcile uses index. For suffix, we need to pass the *actual* DOM index.
      // Since we haven't modified the list yet, `childNode[index]` works if index is from start.
      // But `oldEndIdx` is relative to the *whole* list.
      // Correct reconciliation needs the DOM element.
      // Ideally, `reconcile` should accept the element directly to avoid index lookup ambiguity.
      // However, reusing existing `reconcile`: it looks up `childNodes[index]`.
      // `childNodes` length matches `oldCh.length` currently.
      // So `oldEndIdx` is valid.
      this.reconcile(parentElement, oldEndNode, newEndNode, oldEndIdx);
      oldEndNode = oldCh[--oldEndIdx];
      newEndNode = newCh[--newEndIdx];
    }

    // 3. Mount new nodes if old list is exhausted
    if (oldStartIdx > oldEndIdx) {
      if (newStartIdx <= newEndIdx) {
        // Anchor is the node *after* the new range we are inserting.
        // Logic: newEndIdx has been decremented. So the node at `newEndIdx + 1` (in the new List)
        // corresponds to a node that is already consistent in the DOM (the start of the suffix).
        // BUT we need the DOM node anchor.
        // We know `newEndIdx + 1` in `newCh` is `newCh[newEndIdx + 1]`.
        // Where is it in the DOM?
        // It's the node currently at `oldEndIdx + 1`?
        // Since we processed the tail, `childNodes` at the end are sync'd.
        // So `childNodes[newEndIdx + 1]` relative to current DOM state?
        // Actually, `childNodes.length` is static so far.
        // The anchor node is `childNodes[oldEndIdx + 1]`.
        // Wait, `oldEndIdx` was decremented. So `oldEndIdx + 1` points to the first node of the suffix.
        const anchorIndex = oldEndIdx + 1;
        const anchor = anchorIndex < childNodes.length ? childNodes[anchorIndex] : null;

        while (newStartIdx <= newEndIdx) {
          const newNode = newCh[newStartIdx++];
          const dom = this.createDomElement(newNode, parentElement);
          parentElement.insertBefore(dom, anchor);
        }
      }
    }
    // 4. Remove old nodes if new list is exhausted
    else if (newStartIdx > newEndIdx) {
      // Remove backwards to avoid index shifting issues
      while (oldStartIdx <= oldEndIdx) {
        const nodeToRemove = childNodes[oldEndIdx];
        if (nodeToRemove) {
          this.removeChildWithExit(parentElement, nodeToRemove);
        }
        oldEndIdx--;
      }
    } else {
      // 5. Unknown sequence - efficient move using LIS
      // s1 (old length) unused
      const s2 = newEndIdx - newStartIdx + 1;

      const keyMap = new Map<string | number, number>();
      for (let i = newStartIdx; i <= newEndIdx; i++) {
        const key = newCh[i].key;
        if (key != null) keyMap.set(key, i);
      }

      // 0 means new node must be mounted
      // >0 means (oldIndex + 1)
      const newIndexToOldIndexMap = new Int32Array(s2);

      // Map to store reference to DOM nodes for new indices (needed for moves)
      const newIndexToNodeMap = new Map<number, Node>();

      let moved = false;
      let maxNewIndexSoFar = 0;

      // Map matching nodes and Patch
      const toRemove: Node[] = [];

      for (let i = oldStartIdx; i <= oldEndIdx; i++) {
        const oldNode = oldCh[i];
        let newIndex: number | undefined;

        if (oldNode.key != null) {
          newIndex = keyMap.get(oldNode.key);
        } else {
          // Try to find keyless match
          for (let j = 0; j < s2; j++) {
            if (newIndexToOldIndexMap[j] === 0 && newCh[newStartIdx + j].key == null) {
              newIndex = newStartIdx + j;
              break;
            }
          }
        }

        if (newIndex !== undefined) {
          // Match found
          newIndexToOldIndexMap[newIndex - newStartIdx] = i + 1;
          if (newIndex >= maxNewIndexSoFar) {
            maxNewIndexSoFar = newIndex;
          } else {
            moved = true;
          }
          // Patch using the current DOM index (i)
          // Store DOM node for logic later (i corresponds to childNodes index before removals)
          this.reconcile(parentElement, oldNode, newCh[newIndex], i);
          // Asked after the patch: a node of another tag took its place, and what stood there anchors nothing.
          newIndexToNodeMap.set(newIndex, childNodes[i]);
        } else {
          // No match, mark for removal
          const node = childNodes[i];
          if (node) toRemove.push(node);
        }
      }

      // Remove unmatched nodes (exit motion defers departing overlay layers)
      for (const node of toRemove) {
        this.removeChildWithExit(parentElement, node);
      }

      // Move and Mount
      if (moved) {
        const seq = this.getSequence(newIndexToOldIndexMap);
        let j = seq.length - 1;

        // Find the initial anchor (start of Suffix)
        // Since we removed unrelated nodes, Suffix is at childNodes[something].
        // But simpler: just initialize nextAnchor from suffix.
        // We know suffix moves backwards from oldEndIdx (original).
        // If we look at childNodes, it is: [Prefix (stable), Middle (mixed), Suffix (stable)].
        // oldStartIdx now points to start of middle (after prefix).
        // Since we removed nodes, indices changed.

        // Standard Vue 3 approach:
        // iterate i from s2-1 to 0.
        // next node index = newStartIdx + i + 1.
        // If next node index < newCh.length, anchor = newIndexToNodeMap.get(next index)?
        // OR we can just keep a `nextAnchor` var that we update every iteration.

        let nextAnchor: Node | null = null;
        if (newEndIdx + 1 < newCh.length) {
          // Suffix exists.
          // The first node of suffix is...
          // We can't easily find it via map because it wasn't mapped (skipped in step 2).
          // But we know it's at the end of the current DOM list?
          // Actually, if we use `childNodes.item(childNodes.length - suffixLength)`, we can find it.
          // OR simpler:
          // Since we know Suffix is stable at the end.
          // `childNodes[childNodes.length - (newCh.length - 1 - newEndIdx)]`
          // Let's rely on `nextAnchor` updating in the loop.
          // For the first iteration (last item in middle), anchor is first item of suffix.
          // Which is `childNodes[end]`.
          // Because we only removed items from middle.
          // `childNodes` has: Prefix + RemainingMiddle + Suffix.
          // We are inserting/moving Middle items before Suffix.
          // So `nextAnchor` initially = `childNodes[childNodes.length - suffixCount]`?
          // Or simpler: `nextAnchor = parentElement.childNodes[oldEndIdx + 1 - removedCount]`.
          // Hard to calculate.

          // Better: `nextAnchor` = parentElement.childNodes[parentElement.childNodes.length - (newCh.length - 1 - newEndIdx)] ? No.

          // Let's rely on reference from `newIndexToNodeMap`? No, Suffix not in map.

          // WAIT. If we assume Suffix optimization logic worked,
          // `oldEndIdx` points to the last element of the Middle.
          // `oldEndIdx + 1` is start of Suffix.
          // But we removed nodes using `removeChild`.
          // However, `childNodes` list shrinks. Suffix shifts left.
          // But Suffix nodes are still effectively at the end.
          // Can we just grab `childNodes[childNodes.length - countOfSuffix]`? YES.
          const suffixCount = newCh.length - 1 - newEndIdx;
          if (suffixCount > 0) {
            nextAnchor = childNodes[childNodes.length - suffixCount];
          }
        }

        // Iterate backwards
        for (let i = s2 - 1; i >= 0; i--) {
          const currentNewIndex = newStartIdx + i;

          if (newIndexToOldIndexMap[i] === 0) {
            // New node - Mount
            const newNode = newCh[currentNewIndex];
            const dom = this.createDomElement(newNode, parentElement);
            parentElement.insertBefore(dom, nextAnchor);
            // Update map for future anchors?
            newIndexToNodeMap.set(currentNewIndex, dom);
            nextAnchor = dom;
          } else {
            // Move or Stay
            const dom = newIndexToNodeMap.get(currentNewIndex);
            if (dom) {
              if (j < 0 || i !== seq[j]) {
                // Move!
                moveKept(parentElement, dom, nextAnchor);
              } else {
                // Stay (in LIS)
                j--;
              }
              nextAnchor = dom;
            }
          }
        }
      } else {
        // Not moved, just mount new ones (fallback for non-moved but inserted items)
        // Wait, if !moved, logic above doesn't run?
        // But what if we have insertions?
        // `if (moved)` covers reordering.
        // If not moved, we still might have `0` in `newIndexToOldIndexMap` (insertions).
        // Does `moved` track insertions?
        // `moved` tracks `newIndex < pos`. Order violation.
        // If we just insert `[A, B]` -> `[A, C, B]`.
        // A(0->0). C(new). B(1->2).
        // B index 2. pos = 0. 2 > 0. moved = false?
        // `pos` tracks `maxNewIndex`.
        // A: 0. pos=0.
        // B: 2. pos=2.
        // `moved` false.
        // So we enter `else`.
        // We MUST verify insertions in `else` block.
        // Iterate backwards and insert missing ones.

        let nextAnchor: Node | null = null;
        // Same anchor logic as above
        const suffixCount = newCh.length - 1 - newEndIdx;
        if (suffixCount > 0) {
          nextAnchor = childNodes[childNodes.length - suffixCount];
        }

        for (let i = s2 - 1; i >= 0; i--) {
          const currentNewIndex = newStartIdx + i;
          if (newIndexToOldIndexMap[i] === 0) {
            const newNode = newCh[currentNewIndex];
            const dom = this.createDomElement(newNode, parentElement);
            parentElement.insertBefore(dom, nextAnchor);
            nextAnchor = dom;
          } else {
            // Update anchor
            // We need the DOM element to be the anchor for the *previous* item.
            // Since it's not moved, it is in the DOM.
            // We can get it from Map.
            const dom = newIndexToNodeMap.get(currentNewIndex);
            if (dom) nextAnchor = dom;
          }
        }
      }
    }
  }

  // Optimized reconcile function for the 'Unknown Sequence' block with DOM mapping
  // Redefining just the block 5 logic to be actually runnable
  // Note: I will replace the whole method content in the tool call, this comment is just internal thought.
  // The actual replacement string will contain the corrected logic.

  private isSameKey(n1: HtmlNode, n2: HtmlNode): boolean {
    return n1.tag === n2.tag && n1.key === n2.key;
  }

  private getSequence(arr: Int32Array): number[] {
    const p = arr.slice();
    const result = [0];
    let i, j, u, v, c;
    const len = arr.length;
    for (i = 0; i < len; i++) {
      const arrI = arr[i];
      if (arrI !== 0) {
        j = result[result.length - 1];
        if (arr[j] < arrI) {
          p[i] = j;
          result.push(i);
          continue;
        }
        u = 0;
        v = result.length - 1;
        while (u < v) {
          c = ((u + v) / 2) | 0;
          if (arr[result[c]] < arrI) {
            u = c + 1;
          } else {
            v = c;
          }
        }
        if (arrI < arr[result[u]]) {
          if (u > 0) {
            p[i] = result[u - 1];
          }
          result[u] = i;
        }
      }
    }
    u = result.length;
    v = result[u - 1];
    while (u-- > 0) {
      result[u] = v;
      v = p[v];
    }
    return result;
  }

  /**
   * Cleanup event listeners for element and its children
   */
  /**
   * Spec §06 EXIT MOTION — removal with deferral: a departing `.eq-overlay` layer that carries
   * presence subtrees (`[data-eq-exit]`) is REPARENTED to document.body (position:fixed keeps it
   * visually identical) while the reverse animation plays, then removed on animationend (with a
   * timeout backstop covering the reduced-motion crossfade clock). Reparenting — instead of leaving
   * it in place — is what keeps the parent's childNodes/index math exact for the rest of the diff.
   * Listeners are cleaned FIRST and pointer-events disabled: the departed subtree is pixels only.
   * Anything else removes immediately.
   */
  private removeChildWithExit(parentElement: HTMLElement | Element, node: Node): void {
    this.cleanupEventListeners(node);
    if (node instanceof HTMLElement && node.classList.contains('eq-overlay')) {
      const exits = node.querySelectorAll('[data-eq-exit]');
      if (exits.length > 0) {
        // Asked in its place, before it leaves it: the direction, the faces, the ink and the spacing of the section
        // the layer was opened in stand on elements above it, and under the body it would read the page's.
        keepSectionValues(node, node);
        parentElement.removeChild(node);
        node.setAttribute('data-eq-exiting', '');
        node.style.pointerEvents = 'none';
        // A layer leaving is a layer CLOSED: its trap markers go with its listeners, so the pass that
        // closed it gives the focus back to its invoker. It is removed on animationend, outside any pass,
        // and kept marked it was never reconciled as closed: the focus it held fell to the body (#2020).
        node.removeAttribute('data-eq-trap');
        node.querySelectorAll('[data-eq-trap]').forEach((trap) => trap.removeAttribute('data-eq-trap'));
        document.body.appendChild(node);

        let pending = exits.length;
        const done = () => {
          if (--pending <= 0 && node.parentNode) node.remove();
        };
        exits.forEach((el) => {
          el.classList.add(
            el.getAttribute('data-eq-exit') === 'slideup'
              ? 'eq-presence-exit-slideup'
              : 'eq-presence-exit-fade',
          );
          el.addEventListener('animationend', done, { once: true });
        });
        // Backstop: covers the longer of the exit clocks (Fast 100 / reduced crossfade 120) plus
        // slack — fires when animations are globally disabled and animationend never arrives.
        setTimeout(() => {
          if (node.parentNode) node.remove();
        }, 260);
        return;
      }
    }
    parentElement.removeChild(node);
  }

  private cleanupEventListeners(node: Node): void {
    if (node instanceof Element) {
      // Remove listeners for this element
      const elementListeners = this.eventListeners.get(node);
      if (elementListeners) {
        for (const [eventName, handler] of elementListeners.entries()) {
          node.removeEventListener(eventName, handler as unknown as EventListener);
        }
        this.eventListeners.delete(node);
        this.trackedElements.delete(node);
      }

      // Recursively cleanup children
      for (let i = 0; i < node.childNodes.length; i++) {
        this.cleanupEventListeners(node.childNodes[i]);
      }
    }
  }

  /**
   * Hydrate existing DOM with event listeners from virtual DOM.
   * This is used for SSR hydration where the HTML is already rendered by the server.
   * Instead of replacing the DOM, we walk the existing elements and attach event listeners.
   */
  hydrate(
    existingElement: Node,
    virtualNode: HtmlNode,
    result: HydrationResult = { success: true, attachedListeners: 0, warnings: [], differences: [] },
  ): HydrationResult {
    // Text node: the client's text, when the server wrote another (#1302).
    if (virtualNode.tag === '#text') {
      if (existingElement.nodeType !== Node.TEXT_NODE) {
        result.warnings.push(`Expected text node, found ${existingElement.nodeName}`);
        result.success = false;
        return result;
      }
      const text = virtualNode.textContent ?? '';
      if (existingElement.textContent !== text) {
        result.differences.push({
          kind: 'text',
          where: pathOf(existingElement.parentElement),
          server: existingElement.textContent,
          client: text,
        });
        existingElement.textContent = text;
      }
      return result;
    }

    // Comment node - nothing to hydrate
    if (virtualNode.tag === '#comment') {
      return result;
    }

    // Element node - attach events and recurse children (Element covers SVG icons too).
    if (!(existingElement instanceof Element)) {
      result.warnings.push(
        `Expected Element for tag '${virtualNode.tag}', found ${existingElement.nodeName}`,
      );
      result.success = false;
      return result;
    }

    // DRAWN, not adopted: the server built this subtree on widths it could not measure. Adopting it
    // kept those zeros for good, because nothing below this line touches the server's markup, and
    // every code block the server sent kept a 12px gutter. Checked before the tag, because what
    // the server wrote in there is a draft the client replaces, not a tree it has to agree with.
    if (existingElement.hasAttribute(UNMEASURED_MARK)) {
      existingElement.replaceWith(
        this.createDomElement(virtualNode, existingElement.parentNode ?? undefined),
      );
      // Its listeners are attached all the same, and the diagnostics count them as the adopted
      // path does.
      result.attachedListeners += Reconciler.listenersIn(virtualNode);
      return result;
    }

    // Validate tag match
    if (existingElement.tagName.toLowerCase() !== virtualNode.tag.toLowerCase()) {
      result.warnings.push(
        `Tag mismatch: expected '${virtualNode.tag}', found '${existingElement.tagName.toLowerCase()}'`,
      );
      result.success = false;
      return result;
    }

    // Attach event listeners
    if (virtualNode.events) {
      const events = plainBag(virtualNode.events);
      this.attachEventListeners(existingElement, events);
      result.attachedListeners += Object.keys(events).length;
    }

    // The attributes become the CLIENT'S (#1302). The tree hydration keeps is the client's, so the
    // next render diffs against it, and an attribute the server decided otherwise (a button it drew
    // disabled because a capability is absent where it renders) would stay as the server wrote it for
    // good. Same structure, other attributes: the DOM is made to say what the client's tree says.
    // FRAMEWORK MARKERS are the one exception: `data-eq-*` attributes are client infrastructure
    // (after-pass sweeps find their elements by them), not content, and one the server wrote that the
    // client's tree does not name stays, while one the client names is written.
    // A field the person already used is the other: a value typed or a box ticked before the runtime
    // loaded is theirs, and writing the client's value would set the property and throw it away.
    const wanted = { ...plainBag(virtualNode.attributes) };
    const written: Record<string, string | undefined> = {};
    for (const attribute of Array.from(existingElement.attributes)) {
      if (attribute.name.startsWith('data-eq-') && !hasOwn(wanted, attribute.name)) continue;
      written[attribute.name] = attribute.value;
    }
    for (const name of Reconciler.usedByThePerson(existingElement)) {
      delete wanted[name];
      delete written[name];
    }
    for (const name of new Set([...Object.keys(written), ...Object.keys(wanted)])) {
      // A framework marker is the client's infrastructure, which the server has no reason to write.
      if (name.startsWith('data-eq-')) continue;
      const server = hasOwn(written, name) && written[name] !== undefined ? String(written[name]) : null;
      const client = hasOwn(wanted, name) && wanted[name] !== undefined && wanted[name] !== null
        ? String(wanted[name]) : null;
      if (server !== client && !(name === 'class' && sameClasses(server, client))) {
        result.differences.push({ kind: 'attribute', where: pathOf(existingElement), name, server, client });
      }
    }
    this.updateAttributes(existingElement, written, wanted);

    // Recursively hydrate children. Both sides must use the SAME skip rule, otherwise
    // a virtual text node the server collapsed/omitted shifts the index alignment and the
    // following elements fail to hydrate. The DOM side drops whitespace-only text and
    // comments; mirror that on the virtual side.
    const virtualChildren = childrenOf(virtualNode).filter(
      (node) =>
        (node.tag !== '#text' && node.tag !== '#comment') ||
        (node.tag === '#text' && !!node.textContent?.trim()),
    );
    const existingChildren = Array.from(existingElement.childNodes).filter(
      (node) =>
        node.nodeType === Node.ELEMENT_NODE ||
        (node.nodeType === Node.TEXT_NODE && node.textContent?.trim()),
    );

    for (let i = 0; i < virtualChildren.length; i++) {
      const virtualChild = virtualChildren[i];
      const existingChild = existingChildren[i];

      if (!existingChild) {
        result.warnings.push(`Missing child at index ${i} for tag '${virtualNode.tag}'`);
        result.success = false;
        continue;
      }

      this.hydrate(existingChild, virtualChild, result);
    }

    // What the server wrote past the client's children is recorded (#1775). Words of its own leave the document: a
    // text the client draws with none is no node of its tree, so nothing would ever write over them, and the next words
    // would stand beside them (#2100). A custom element's and an editable one's are not the server's to begin with.
    for (let i = virtualChildren.length; i < existingChildren.length; i++) {
      const extra = existingChildren[i];
      result.differences.push(
        extra.nodeType === Node.TEXT_NODE
          ? { kind: 'text', where: pathOf(existingElement), server: extra.textContent, client: '' }
          : { kind: 'element', where: pathOf(existingElement), server: (extra as Element).tagName.toLowerCase(), client: null },
      );
      if (extra.nodeType === Node.TEXT_NODE && !saysItself(existingElement)) existingElement.removeChild(extra);
    }

    return result;
  }

  /**
   * The field attributes a person changed on a served element before hydration: the live property
   * stands apart from the default the server's markup gave it.
   */
  private static usedByThePerson(element: Element): string[] {
    if (element instanceof HTMLInputElement) {
      const used: string[] = [];
      if (element.value !== element.defaultValue) used.push('value');
      if (element.checked !== element.defaultChecked) used.push('checked');
      return used;
    }
    if (element instanceof HTMLTextAreaElement && element.value !== element.defaultValue) return ['value'];
    return [];
  }

  /** How many listeners a virtual subtree carries, counted the way the adopted path counts them. */
  private static listenersIn(node: HtmlNode): number {
    let count = Object.keys(plainBag(node.events)).length;
    for (const child of node.children ?? []) count += Reconciler.listenersIn(child);
    return count;
  }

  /**
   * Hydrate a container with the root virtual node.
   * The container should have SSR-rendered HTML as its content.
   */
  hydrateRoot(container: HTMLElement, virtualNode: HtmlNode): HydrationResult {
    const result: HydrationResult = { success: true, attachedListeners: 0, warnings: [], differences: [] };

    // Get the first element child of the container (the SSR root)
    const existingRoot = container.firstElementChild;
    if (!existingRoot) {
      result.warnings.push('No existing element to hydrate');
      result.success = false;
      return result;
    }

    return this.hydrate(existingRoot, virtualNode, result);
  }

  /**
   * Cleanup all event listeners (Reset tracking)
   */
  dispose(): void {
    // Detach every tracked listener from its DOM node so handlers (and whatever
    // they close over) are not left attached to live elements.
    for (const element of this.trackedElements) {
      const elementListeners = this.eventListeners.get(element);
      if (elementListeners) {
        for (const [eventName, handler] of elementListeners.entries()) {
          element.removeEventListener(eventName, handler as unknown as EventListener);
        }
      }
    }
    this.trackedElements.clear();
    this.eventListeners = new WeakMap();
  }

  /**
   * Total number of currently attached event listeners across all tracked elements.
   */
  getEventListenerCount(): number {
    let count = 0;
    for (const element of this.trackedElements) {
      count += this.eventListeners.get(element)?.size ?? 0;
    }
    return count;
  }
}

/**
 * Global reconciler instance
 */
let globalReconciler: Reconciler | null = null;

/**
 * Get or create the global reconciler
 */
export function getReconciler(): Reconciler {
  if (!globalReconciler) {
    globalReconciler = new Reconciler();
  }
  return globalReconciler;
}

/**
 * Reset the global reconciler (useful for testing)
 */
export function resetReconciler(): void {
  if (globalReconciler) {
    globalReconciler.dispose();
  }
  globalReconciler = null;
}
