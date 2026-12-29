/**
 * The web half of the one focus walk (#1897): one `FocusManager` for the document, the transpiled twin of the C# one
 * Photon drives, so Tab, Shift+Tab, a node's `NextFocus` and `RequestFocus` land where the same code says on both
 * targets. The precedent is the gesture arena (`dom/gesture-arena.ts`): a mechanism of the vocabulary that a document
 * driver feeds and obeys.
 *
 * - THE SNAPSHOT. When a Tab, a request or a focus change arrives, the stops are read from the document: the one
 *   selector and its filters (`dom/focusables.ts`: hidden, inert, exiting, the adaptive gates asked then, #1833), in
 *   document order, plus the element that holds the focus wherever it stands, so a walk from a control Tab does not
 *   reach (a cell of a roving composite) goes on from its place as the browser's would. Each stop
 *   carries the chain of focus nodes it stands under, outermost first, read from its `data-eq-focus` hosts (each asked
 *   for its node through `eq-focus`, as a detector is asked for its recognizers through `eq-gestures`) and its
 *   `data-eq-trap` layers (a modal, open layer is a closed-loop scope the driver keeps at the layer's element).
 * - MODAL LAYERS (#1899). Every marked layer is handed to the manager, bottom to top, with whether its arm is on screen.
 *   A layer is found from the document after each pass, not declared with a path: the marker is byte-identical in the
 *   server's and the browser's lowering, so hydration compares equal, and a layer that stops being marked (closed,
 *   unmounted, or leaving with its exit animation) is a close. Which control takes the focus as it opens, what it gives
 *   back as it closes, and to which control, are the manager's answers. The focus goes INTO a layer in the frame after
 *   the pass, or a dialog a key opened would have its first control pressed by the rest of that key. A layer kept mounted
 *   for its motion is visible by then: its `visibility` transitions on the way out alone (#2913). It comes BACK in the pass. A focus that lands
 *   behind the topmost layer by a way Tab does not take (a press on the page, a return from the browser's chrome, an
 *   app's own `focus()`) is brought back by the same question.
 * - TAB. A window `keydown` in the bubble phase, for a Tab nothing prevented (a focused control that consumed it, a
 *   code editor indenting, keeps it, #598), asks `Traverse` and focuses the answer. At the root's edge the answer
 *   leaves the page: the browser's own Tab runs, with whatever it could land on past the edge held out of its walk for
 *   that one key, as Flutter's web root lets the browser take the focus out of its view. ENTRY is the browser's too:
 *   with nothing focused and no modal layer up, the first Tab goes from the browser's own starting point (a click in
 *   the page's text, a fragment, a return from its chrome), which the page cannot read, in document order minus the
 *   stops the walk skips, held out for that key; from where it lands, the walk's order drives. A modal layer keeps the
 *   walk's own entry, since the trap must hold the keyboard.
 * - CONTENT THE MANAGER DOES NOT OWN stays reachable in the browser's order: an escape hatch's raw `input` or link, a
 *   `select`, a media element's controls are stops of the snapshot like any other, since they are focusable elements
 *   in document order. An `iframe` is a stop too, but the outer page cannot walk the document inside it: when Tab goes
 *   on to the frame, the browser's own Tab is let run, with what the walk passes over on the way held out of it, which
 *   enters the frame's document at its first control (its last, going back), and past the frame's last control the
 *   browser gives the focus back to the outer document, where the focus listener reports it. A frame that Tab would not
 *   reach (a closed loop wrapping onto it, a request) is focused as an element. A box that scrolls is a stop where the
 *   engine makes it one, which differs between Chromium and Firefox (`scrollersUnder`, #2823).
 * - WRITES ARE ADOPTED. A `focusin`/`focusout` listener reports the stop that holds the focus, whatever moved it (a
 *   press, a field the browser focused, the sortable's refocus), and the manager notifies every node
 *   whose focus changed. A stop that left with the focus in it is found at the next write.
 * - REQUESTS wait for the write that follows them (#1829): `TakeRequest` is applied in the `afterWrite` pass, and a
 *   request made when no write is coming schedules that pass itself. Whether one is coming
 *   is read once the code that asked has run, since a request inside a `setState`'s mutation precedes its render.
 * - THE WINDOW (#1900). While another window, another app or the browser's own bars have the keyboard the manager is
 *   suspended: no node has the focus, and the stop that had it keeps it for every decision made meanwhile.
 * - A FIELD'S CARET (#1900). A script's `focus()` leaves it before the text, so a landing puts it where the browser's Tab
 *   or a platform's autofocus would (`placeTheCaret`).
 *
 * The browser decides what it can focus: a stop that refuses `focus()` (a control a stylesheet hides, a closed layer
 * fading out) is left out of the walk for that key, and the walk asks again.
 */
import { FocusManager } from '../shared/components/FocusManager';
import { FocusAttachment } from '../shared/components/FocusAttachment';
import { FocusNode } from '../shared/components/FocusNode';
import { FocusScopeNode } from '../shared/components/FocusScopeNode';
import { ModalLayer } from '../shared/components/ModalLayer';
import { TraversalStop } from '../shared/components/TraversalStop';
import type { FocusMove } from '../shared/components/FocusMove';
import { Rect } from '../shared/value-types';
import type { NodeState } from '../shared/node-states';
import { DISPOSABLE } from '../utils/protocols';
import { afterWrite, cancelAfterWrite } from '../shared/after-write';
import { renderPending, scheduleRenderFlush } from '../core/render-scheduler';
import {
  Arms, browserFocusablesUnder, focusablesUnder, mayTakeFocusBack, movesAStop, onScreen, READ_FROM, scrollersUnder,
} from './focusables';
import { commitFocus, setFocusCommit, setFocusDriverInstaller, takeEarlyOpener } from './focus-commit';
import { inTheNextFrame } from './next-frame';

/** What marks a stop's chain: a `Focus` or `FocusScope` host, or a modal, open layer. */
const MARKS = '[data-eq-focus], [data-eq-trap]';
/** A modal, open layer. */
const LAYER = '[data-eq-trap]';
/** The textarea a code surface or a sheet takes the keyboard through (`lowering/text-door.ts`), and the surface. */
const TEXT_DOOR = 'textarea.eq-code-input';
const TEXT_SURFACE = '[data-eq-code], [data-eq-sheet]';

/** How the driver asks a `Focus` or `FocusScope` host for its node: the lowering's handler fills it. */
export interface FocusHostAnswer {
  attachment: FocusAttachment | null;
}

/**
 * The node a `Focus` or a `FocusScope` given none keeps at its position, as Flutter's `Focus` makes one in its `State`
 * (C# twin: Photon's `FocusNodeState`): it outlives every build of the node standing there and leaves with it.
 */
export class FocusNodeState implements NodeState {
  /** Disposed when its position leaves the tree (`node-states.ts`). */
  static readonly $interfaces = DISPOSABLE;

  private node: FocusNode | null = null;
  private scope: FocusScopeNode | null = null;

  /** The app's node, or the one kept here. */
  nodeFor(given: FocusNode | null | undefined): FocusNode {
    return given ?? (this.node ??= new FocusNode());
  }

  /** The app's scope, or the one kept here. */
  scopeFor(given: FocusScopeNode | null | undefined): FocusScopeNode {
    return given ?? (this.scope ??= new FocusScopeNode());
  }

  dispose(): void {
    this.node = null;
    this.scope = null;
  }
}

/** The stops as one key or one report reads them. */
interface Snapshot {
  /** The stops' elements, in document order. */
  readonly elements: readonly Element[];
  /** The topmost modal layer on screen, or null. */
  readonly layer: Element | null;
}

/** What one read of the document found: what a snapshot is built from, whatever the focus is on. */
interface PageRead {
  /** The modal layers, and the stops of Tab, in document order. */
  readonly layers: readonly Element[];
  readonly stops: readonly Element[];
  /** The innermost mark around each element asked about so far, or null. */
  readonly marks: Map<Element, Element | null>;
  readonly arms: Arms;
}

/** The chain of a stop under no focus node or layer, shared by all of them. */
const NONE: FocusAttachment[] = [];

let installed = false;
let manager: FocusManager | null = null;
/** The closed-loop scope of each modal layer, kept at the layer's element. */
let layers = new WeakMap<Element, FocusScopeNode>();
/** The modal layers of the last snapshot, and the ones that stopped being marked since the last commit. */
let open: readonly Element[] = [];
let leaving: Element[] = [];
/** The modal layers as the last commit found them: a layer still being written pulls no focus into it. */
let committed: readonly Element[] = [];
/** Whether a node asked for the focus since the last commit. */
let asked = false;
/** Whether a request waits for a write that is coming. */
let waiting = false;
/** Whether the last snapshot held a focus node: the next write must look, since one may have left with the focus. */
let holdsNodes = false;
/** Whether the driver is moving the focus itself: it reports once it is done, not from inside the move. */
let moving = false;
/** Whether the focus may have moved with nothing listening: before the install, or on a page with no node to tell. */
let unheard = true;
/** The elements the focus has been on: where the caret stands in a field among them is the person's. */
let visited = new WeakSet<Element>();
/** The last read of the document, until something in it moves a stop, and what tells it did. */
let page: PageRead | null = null;
let observer: MutationObserver | null = null;
/** Which install the driver is in: a request scheduled before a reset belongs to the install that is gone. */
let generation = 0;

function theManager(): FocusManager {
  if (manager === null) {
    manager = new FocusManager(true, boxOf);
    manager.requestAsked = askedForFocus;
  }
  return manager;
}

/**
 * The box a stop is drawn in, in the window's coordinates (#1898): the manager asks only while it decides a move by
 * direction, so Tab and a focus report read no geometry, and the layout the write just settled is read once per stop.
 */
function boxOf(position: unknown): Rect {
  const element = position as Element;
  // A code surface and a sheet take the keyboard through a textarea a pixel wide that follows the caret: the stop is
  // drawn as the surface around it, which is the box Photon keeps for it.
  const drawn = element.matches(TEXT_DOOR) ? (element.closest(TEXT_SURFACE) ?? element) : element;
  const box = drawn.getBoundingClientRect();
  return new Rect(box.left, box.top, box.width, box.height);
}

/** Installs the driver: the first `Focus`, `FocusScope` or modal layer the document shows does it. */
export function installFocusManager(): void {
  if (installed || typeof window === 'undefined' || typeof document === 'undefined') return;
  installed = true;
  window.addEventListener('keydown', onKeyDown);
  document.addEventListener('focusin', onFocusIn);
  document.addEventListener('focusout', onFocusOut);
  window.addEventListener('blur', onWindowBlur);
  window.addEventListener('focus', onWindowFocus);
  setFocusCommit(commitFocusNodes);
  // A page opened behind another window or in another tab loses nothing, so no `blur` says it has no keyboard: its nodes
  // have the focus once the window does (C# twin: PhotonHost's FollowKeyboard, which reads where the app is).
  if (!document.hasFocus()) theManager().suspend();
}

// The light module the pass's end calls holds the installer, so a layer that opens once this module has loaded (a page's
// `Overlay` lowering imported it) installs the driver at once, and one that opens before asks for this module.
setFocusDriverInstaller(installFocusManager);

/** Test seam: removes the driver's listeners and forgets its manager. */
export function resetFocusManager(): void {
  if (typeof window === 'undefined' || typeof document === 'undefined') return;
  installed = false;
  generation++;
  window.removeEventListener('keydown', onKeyDown);
  document.removeEventListener('focusin', onFocusIn);
  document.removeEventListener('focusout', onFocusOut);
  window.removeEventListener('blur', onWindowBlur);
  window.removeEventListener('focus', onWindowFocus);
  setFocusCommit(null);
  cancelAfterWrite(commitFocus);
  manager = null;
  layers = new WeakMap();
  open = [];
  leaving = [];
  committed = [];
  asked = false;
  waiting = false;
  holdsNodes = false;
  moving = false;
  unheard = true;
  visited = new WeakSet();
  observer?.disconnect();
  observer = null;
  page = null;
}

/**
 * After a pass is written (and after a request made between passes): the manager is handed the stops as the write
 * left them, told where the focus is, and what a node asked for is applied, so a control the same state change removed
 * is gone before the focus moves (#1829).
 */
export function commitFocusNodes(): void {
  if (!installed || typeof document === 'undefined') return;
  // Taken whatever comes next: kept past its layer, it would be read as the opener of a later one.
  const early = takeEarlyOpener();
  if (!asked && !watching()) return;
  asked = false;
  const snapshot = attach(undefined, false, early?.opener);
  committed = open;
  if (early !== null) {
    theManager().focused(snapshot.elements.find((element) => element === early.opener) ?? null);
    // A focus held on the layer until this module arrived is there by nobody's choice, and the layer starts where it would.
    if (snapshot.layer !== null && focusedElement() === snapshot.layer) letGo(snapshot.layer as HTMLElement);
  }
  arriveWhereThePageStarted();
  report(snapshot);
  const move = theManager().takeRequest();
  if (move !== null && !apply(move)) {
    if (move.replaces !== null) {
      // The field in the place of the one somebody was typing in takes no keyboard (a stylesheet hides it): nothing has it.
      report(snapshot);
    } else if (move.to === move.opener) {
      // The browser refuses what had the focus when the layer opened (a link that lost its address meanwhile): it is no
      // stop any more, and the control at its place gets the focus.
      report(attach(new Set([move.to as Element])));
      const instead = theManager().takeRequest();
      if (instead !== null) apply(instead);
    }
  }
  leaving = [];
}

/**
 * The field the browser focused as it parsed the server's page (`autofocus`) has had the focus since before anything
 * listened, with its caret before the text. Nobody has been in it yet, so it is arrived at again, as a request arrives
 * at a field: its own handlers hear it, and its caret goes to the end (#1900).
 */
function arriveWhereThePageStarted(): void {
  const active = focusedElement();
  if (active === null || visited.has(active) || !active.hasAttribute('autofocus') || !isUntouched(active)) return;
  moving = true;
  try {
    active.blur();
    active.focus({ preventScroll: true });
  } finally {
    moving = false;
  }
  placeTheCaret(active, false);
}

/** Takes the focus off `element` as the driver's own move: nothing is reported from inside it. */
function letGo(element: HTMLElement): void {
  moving = true;
  try {
    element.blur();
  } finally {
    moving = false;
  }
}

/**
 * Whether a report could tell anyone anything: the last snapshot held a focus node, the document holds a `Focus` or
 * `FocusScope` host or a modal layer now, or the manager keeps an opener. Once installed the driver stays for the
 * document's life, so a page without any (a sheet whose roving cells take the focus on every arrow) must not pay a
 * snapshot for every focus change.
 */
function watching(): boolean {
  return holdsNodes || theManager().keepsAnOpener || document.querySelector(MARKS) !== null;
}

/** A node asked for the focus between writes: the pass after the next write applies it, or one of its own. */
function askedForFocus(): void {
  asked = true;
  if (waiting) return;
  waiting = true;
  // Whether a render is coming is read once the code that asked has run to its end: a request made inside a
  // `setState`'s mutation comes before the render that `setState` asks for, and read there it found none, so the
  // focus moved before the write that removed the field holding it (#1897).
  // A reset between the ask and its callbacks ends them: the install they were scheduled for is gone.
  const at = generation;
  queueMicrotask(() => {
    if (!installed || at !== generation) return;
    if (renderPending()) {
      // A render is coming: the request waits for its write, and asks again once that render has flushed.
      scheduleRenderFlush(() => {
        if (!installed || at !== generation) return;
        waiting = false;
        askedForFocus();
      });
      return;
    }
    waiting = false;
    afterWrite(commitFocus);
  });
}

/**
 * The document's stops and layers, read again only when something they are read from changed (#1900). Every field stands
 * on a node, so a page with one hands the manager its stops after every write, and a key typed in a field moves none of
 * them: read anew each time, a form of five hundred fields took five milliseconds a key. The browser says what changed,
 * whoever wrote it, and the window what it opens and closes.
 */
function readPage(): PageRead {
  if (observer === null) {
    observer = new MutationObserver(noteChanges);
    observer.observe(document, {
      subtree: true, childList: true, attributes: true, attributeOldValue: true,
      attributeFilter: [...READ_FROM, 'data-eq-focus', 'data-eq-trap'],
    });
  }
  noteChanges(observer.takeRecords());
  if (page?.arms.hold()) return page;
  const arms = new Arms();
  // One in a part of the page that is only drawn, a Hero's answer (#1561), takes nobody in.
  const layers = Array.from(document.querySelectorAll(LAYER)).filter((layer) => layer.closest('[inert]') === null);
  page = { layers, stops: focusablesUnder(document, arms), marks: new Map(), arms };
  return page;
}

/** Forgets the last read when a change among `records` may move a stop. */
function noteChanges(records: MutationRecord[]): void {
  if (page !== null && records.some(movesAStop)) page = null;
}

/** Reads the stops and hands them to the manager, leaving out the ones the browser refused this key. `opener` is one more
 * element a layer may give the focus back to, which the manager does not know yet. */
function attach(refused?: ReadonlySet<Element>, scrollers = false, opener?: Element | null): Snapshot {
  const { layers: marked, stops: found, marks, arms } = readPage();
  for (const known of open) if (!marked.includes(known)) leaving.push(known);
  open = marked;

  const elements = found.filter((element) => !refused?.has(element));
  // A Tab walks the scrollers the browser's own Tab stops at; a report or a write never needs them.
  if (scrollers) for (const scroller of scrollersUnder(document, arms)) if (!refused?.has(scroller)) insertInOrder(elements, scroller);
  // What has the focus is a stop whatever it is, but for a control of a layer that closed: it is on its way out, and
  // counted with the page's it would be the control at the place of an opener that is gone.
  const active = focusedElement();
  if (active !== null && !active.matches(LAYER) && !elements.includes(active) && !isLeaving(active)) insertInOrder(elements, active);
  // What a layer gives the focus back to need not be a stop of Tab's: a cell of a roving grid.
  const kept = theManager().openers as readonly Element[];
  for (const element of opener ? [...kept, opener] : kept) {
    if (element.matches(LAYER) || refused?.has(element) || elements.includes(element)) continue;
    if (mayTakeFocusBack(element, arms)) insertInOrder(elements, element);
  }

  const shown = marked.map((element) => new ModalLayer(scopeOfLayer(element), element, onScreen(element, arms)));
  let layer: Element | null = null;
  for (const one of shown) if (one.onScreen) layer = one.position as Element;

  // The nodes are asked for again whatever the document says: a build may give a host another, with nothing written.
  const chainOf = chainsUnder(marks, arms);
  const stops = elements.map((element) => new TraversalStop(element, chainOf(element), takesText(element)));
  holdsNodes = stops.some((stop) => stop.chain.length > 0);
  // The manager decides an autofocus as it takes the stops, so it must know who is typing now: what it was told last may
  // be a field the page has left since. An opener is told by the caller, once the stops are there.
  if (unheard && opener === undefined) theManager().focused(active);
  unheard = false;
  theManager().attach(stops, shown);
  return { elements, layer };
}

/** Tells the manager which stop holds the focus now (the modal layer itself when it does), or none. A control of a layer
 * that has closed holds it only until the layer is gone, so nothing does. */
function report(snapshot: Snapshot): void {
  const active = focusedElement();
  if (active !== null) visited.add(active);
  const holds = active !== null && (active === snapshot.layer || snapshot.elements.includes(active)) && !isLeaving(active);
  theManager().focused(holds ? active : null);
}

/** Whether `element` stands in a layer that stopped being one since the last commit. */
function isLeaving(element: Element): boolean {
  return leaving.some((layer) => layer.contains(element));
}

/** The element that holds the focus, or null when it is on nothing (the body). */
function focusedElement(): Element | null {
  const active = document.activeElement;
  if (active === null || active === document.body || active === document.documentElement) return null;
  return active.isConnected ? active : null;
}

/** Puts `element` into `elements` at its place in document order. */
function insertInOrder(elements: Element[], element: Element): void {
  let low = 0;
  let high = elements.length;
  while (low < high) {
    const middle = (low + high) >> 1;
    if (elements[middle].compareDocumentPosition(element) & Node.DOCUMENT_POSITION_FOLLOWING) low = middle + 1;
    else high = middle;
  }
  elements.splice(low, 0, element);
}

/**
 * Answers the focus nodes an element stands under, outermost first: one list for every stop under the same marks. `marks`
 * keeps the innermost mark around each element, which the document's tree decides.
 */
function chainsUnder(marks: Map<Element, Element | null>, arms: Arms): (element: Element | null) => FocusAttachment[] {
  const chains = new Map<Element, FocusAttachment[]>();
  const chainOf = (element: Element | null): FocusAttachment[] => {
    if (element === null) return NONE;
    let mark = marks.get(element);
    if (mark === undefined) marks.set(element, (mark = element.closest(MARKS)));
    if (mark === null) return NONE;
    let chain = chains.get(mark);
    if (chain === undefined) {
      const within = chainOf(mark.parentElement);
      const attachment = attachmentOf(mark, arms);
      chains.set(mark, (chain = attachment === null ? within : [...within, attachment]));
    }
    return chain;
  };
  return chainOf;
}

/**
 * What a mark stands for: a layer's closed loop, or the node a host's latest build answers (none before hydration). A
 * layer in an arm the window hides holds nothing: a control the focus was left on in it walks on in the page (#1185).
 */
function attachmentOf(mark: Element, arms: Arms): FocusAttachment | null {
  if (mark.matches(LAYER)) return onScreen(mark, arms) ? new FocusAttachment(scopeOfLayer(mark), null, false) : null;
  const answer: FocusHostAnswer = { attachment: null };
  mark.dispatchEvent(new CustomEvent<FocusHostAnswer>('eq-focus', { detail: answer }));
  return answer.attachment;
}

/** The closed-loop scope a modal layer is, kept at its element while it stays. */
function scopeOfLayer(layer: Element): FocusScopeNode {
  let scope = layers.get(layer);
  if (scope === undefined) {
    scope = new FocusScopeNode();
    layers.set(layer, scope);
  }
  return scope;
}

function onKeyDown(event: KeyboardEvent): void {
  if (event.key !== 'Tab' || event.defaultPrevented || event.ctrlKey || event.altKey || event.metaKey) return;
  const forward = !event.shiftKey;
  const refused = new Set<Element>();
  for (;;) {
    const snapshot = attach(refused, true);
    report(snapshot);
    // ENTRY is the browser's: with nothing focused and no modal layer to hold the keyboard, the first Tab goes from the
    // browser's own starting point (a click in the page's text, a fragment, a return from its chrome, a frame left last),
    // which the page cannot read; the stops the walk would skip are held out of it, and the focus report adopts where
    // it lands. A modal layer keeps the walk's own entry: the trap holds the keyboard.
    if (focusedElement() === null && snapshot.layer === null) {
      holdOutOfTheWalk(forward, null);
      return;
    }
    const move = theManager().traverse(forward);
    if (move.leavesView) {
      holdOutOfTheWalk(forward, focusedElement());
      return;
    }
    const to = move.to as HTMLElement | null;
    // No stop at all, and no layer to hold the keyboard: the page is the browser's.
    if (to === null) return;
    // A Stop edge: the focus stays where it is.
    if (to === focusedElement()) {
      event.preventDefault();
      return;
    }
    // The browser's own Tab enters the frame's document, which the outer page cannot walk. One a stylesheet hides it would
    // pass, out of a closed loop too, so that one is asked for the focus below, refuses it, and the walk goes on.
    if (to instanceof HTMLIFrameElement && isDrawn(to) && leaveTheWayTo(to, snapshot, forward)) return;
    if (focusOn(to, true, true)) {
      event.preventDefault();
      return;
    }
    // The browser would not focus it (hidden by a stylesheet, a layer fading out): it is no stop for this key. A
    // refusal repeated ends the key: the modal layer itself, which no snapshot leaves out, keeps the keyboard held, and
    // nothing behind it takes it.
    if (refused.has(to)) {
      if (to === snapshot.layer) event.preventDefault();
      return;
    }
    refused.add(to);
  }
}

/**
 * Focuses `element` as the driver's own move, reported once it is made; false when the browser refused it. A walk's
 * move brings the element into view, as the browser's own Tab does; a request's leaves the scroll where it is
 * (`FocusMove.reveals`, as Flutter's `requestFocus` scrolls nothing), unless the element shows a caret: a field, or the
 * textarea a code surface or a sheet takes the keyboard through (C# twin: PhotonHost's `Land`). `walked` says a walk
 * landed on it, which is what decides where its caret goes.
 */
function focusOn(element: HTMLElement, reveal = true, walked = false): boolean {
  moving = true;
  try {
    element.focus(reveal || showsItsCaret(element) ? undefined : { preventScroll: true });
  } finally {
    moving = false;
  }
  if (document.activeElement !== element) return false;
  placeTheCaret(element, walked);
  refresh();
  return true;
}

/**
 * Where the caret stands in the field the driver landed on (#1900). The browser's own Tab selects all of a single-line
 * field's text, on every visit, and leaves a textarea at its caret, measured in Chromium and Firefox; a script's
 * `focus()`, which is how the driver lands, leaves the caret before the text on the first visit and where it was on the
 * later ones. So a walk selects as Tab does, and a request puts the caret at the end of a field nobody has been in,
 * where Flutter's and Photon's go. A field that selects on focus has selected already, and a surface's textarea holds
 * its model's caret.
 */
function placeTheCaret(element: Element, walked: boolean): void {
  if (element.matches(TEXT_DOOR)) return;
  if (walked) {
    if (element instanceof HTMLInputElement && showsItsCaret(element)) element.select();
    return;
  }
  if (visited.has(element) || !isUntouched(element)) return;
  const field = element as HTMLInputElement | HTMLTextAreaElement;
  field.setSelectionRange(field.value.length, field.value.length);
}

/** The field that took the place of the one somebody was typing in has its caret and its selection, which an element out
 * of the page still answers (#2836). */
function keepTheCaret(from: Element, to: Element): void {
  const left = from as HTMLInputElement | HTMLTextAreaElement;
  if (left.selectionStart === null || !('setSelectionRange' in to)) return;
  (to as HTMLInputElement | HTMLTextAreaElement).setSelectionRange(left.selectionStart, left.selectionEnd, left.selectionDirection ?? undefined);
}

/** Whether `element` is a field that holds text with its caret before it, where a field nobody has been in has it. An
 * input whose type has no selection (a number, an email) answers null for its own. */
function isUntouched(element: Element): element is HTMLInputElement | HTMLTextAreaElement {
  if (!(element instanceof HTMLInputElement || element instanceof HTMLTextAreaElement)) return false;
  return element.value.length > 0 && element.selectionStart === 0 && element.selectionEnd === 0;
}

/**
 * Leaves the way from the focus to `frame` to the browser's own Tab: what it could land on between the two, which the
 * walk passes over, is held out of this one key, and so is what the walk skips past the frame, where that Tab goes on
 * when the browser would not enter the frame and could not say so (`isDrawn`). Answers false, holding nothing, when that
 * Tab would not reach the frame: it stands the other way (a closed loop wrapping onto it), or nothing holds the focus.
 */
function leaveTheWayTo(frame: Element, snapshot: Snapshot, forward: boolean): boolean {
  const from = focusedElement();
  if (from === null || !isAhead(frame, from, forward)) return false;
  const manager = theManager();
  const passed = (element: Element) =>
    element !== frame &&
    isAhead(element, from, forward) &&
    (isAhead(frame, element, forward) || (!manager.walks(element) && !element.contains(from)));
  // The browser's own stops, and the snapshot's for the scrollers among them.
  holdOut([...browserFocusablesUnder(document), ...snapshot.elements].filter(passed));
  return true;
}

/** Whether the browser draws `frame`, as far as it says: one too old to be asked is taken to draw it. */
function isDrawn(frame: Element): boolean {
  return typeof frame.checkVisibility !== 'function' || frame.checkVisibility({ checkVisibilityCSS: true });
}

/** Whether `element` stands past `from` in the direction of the key, in document order. */
function isAhead(element: Element, from: Element, forward: boolean): boolean {
  const past = forward ? Node.DOCUMENT_POSITION_FOLLOWING : Node.DOCUMENT_POSITION_PRECEDING;
  return (from.compareDocumentPosition(element) & past) !== 0;
}

/**
 * The browser's own Tab runs for this key, at the root's edge from the focused element (`from`), or from its own
 * starting point when nothing holds the focus (`from` null): whatever it could land on in that direction that the walk
 * would never stop at (a control that skips traversal or may not take the focus, one in a layer leaving) is held out of
 * this one key. The walk's stops are `FocusManager.Walks`'s, the one rule; at the edge none is left in that direction,
 * or the walk would have answered it.
 */
function holdOutOfTheWalk(forward: boolean, from: Element | null): void {
  const manager = theManager();
  holdOut(
    browserFocusablesUnder(document).filter(
      (element) =>
        !manager.walks(element) && (from === null || (!element.contains(from) && isAhead(element, from, forward))),
    ),
  );
}

/**
 * Takes `elements` out of the browser's Tab with `tabindex="-1"` for this key, and gives them back once it is done. With
 * them goes a box that scrolls and becomes a stop because the only one it held was taken out: Chromium would stop there.
 */
function holdOut(elements: Element[]): void {
  if (elements.length === 0) return;
  const held = new Map<Element, string | null>();
  const hold = (element: Element) => {
    if (held.has(element)) return;
    held.set(element, element.getAttribute('tabindex'));
    element.setAttribute('tabindex', '-1');
  };
  const stops = scrollersUnder(document);
  elements.forEach(hold);
  for (const scroller of scrollersUnder(document)) if (!stops.includes(scroller)) hold(scroller);
  setTimeout(() => {
    for (const [element, tabIndex] of held) {
      // A write since (a render, the app) set the tabindex it wants: that one stands.
      if (element.getAttribute('tabindex') !== '-1') continue;
      if (tabIndex === null) element.removeAttribute('tabindex');
      else element.setAttribute('tabindex', tabIndex);
    }
  }, 0);
}

/** The input types that hold no text a caret stands in. */
const NO_CARET = new Set(['button', 'checkbox', 'color', 'file', 'hidden', 'image', 'radio', 'range', 'reset', 'submit']);

/** Whether `element` is a text field, whose caret is brought into view whatever gave it the keyboard. */
function showsItsCaret(element: Element): boolean {
  if (element instanceof HTMLTextAreaElement) return true;
  if (element instanceof HTMLInputElement) return !NO_CARET.has(element.type);
  return (element as HTMLElement).isContentEditable === true;
}

/** Whether what is typed goes to `element` while it has the focus, so an autofocus leaves it there: a text field, or a
 * frame, whose document the page cannot read. */
function takesText(element: Element): boolean {
  return element instanceof HTMLIFrameElement || showsItsCaret(element);
}

/**
 * Puts the focus into the modal layer on top, where the manager says it starts, unless it is inside already. A stop the
 * browser refuses is no stop, and the manager is asked again without it, as a Tab does; the layer itself is the last
 * answer.
 */
function enterTheLayer(): void {
  const refused = new Set<Element>();
  for (;;) {
    report(attach(refused));
    const to = (theManager().enterLayer()?.to ?? null) as HTMLElement | null;
    if (to === null || focusOn(to) || refused.has(to)) return;
    refused.add(to);
  }
}

/** Applies what a layer or a node asked for: its stop focused, brought into view when a walk asked for it, or the focus
 * taken away. The focus goes into a layer that opened in the next frame (see MODAL LAYERS above). False when the browser
 * refused the stop. */
function apply(move: FocusMove): boolean {
  if (move.enters) {
    const at = generation;
    inTheNextFrame(() => {
      if (installed && at === generation) enterTheLayer();
    });
    return true;
  }
  const to = move.to as HTMLElement | null;
  if (to !== null) {
    const landed = focusOn(to, move.reveals, move.reveals && move.opener === null);
    if (landed && move.replaces !== null) keepTheCaret(move.replaces as Element, to);
    return landed;
  }
  const active = focusedElement() as HTMLElement | null;
  moving = true;
  try {
    active?.blur?.();
  } finally {
    moving = false;
  }
  refresh();
  return true;
}

/** Reads the stops again and reports where the focus is. */
function refresh(): void {
  report(attach());
}

function onFocusIn(): void {
  if (moving) return;
  if (!watching()) {
    unheard = true;
    return;
  }
  const snapshot = attach();
  report(snapshot);
  if (snapshot.layer !== null && committed.includes(snapshot.layer) && theManager().enterLayer() !== null) enterTheLayer();
}

function onFocusOut(event: FocusEvent): void {
  // Moving to another element: its focusin reports it.
  if (moving || event.relatedTarget !== null) return;
  // Going nowhere (a blur) or out of the window, which keeps its focused element: read once the move is made.
  queueMicrotask(() => {
    if (!installed || focusedElement() !== null) return;
    if (watching()) refresh();
    else unheard = true;
  });
}

/**
 * The window lost the keyboard, and the page keeps its focused element (#1900). Gone to one of the page's own frames, the
 * document still has the focus, and the frame is what holds it. Gone to another window, another app or the browser's own
 * bars, no node has it until the window is back, as Flutter's and Photon's do on the desktop. Read once the browser has
 * settled where it went: during the event itself the frame is not the active element yet.
 */
function onWindowBlur(): void {
  const at = generation;
  setTimeout(() => {
    if (!installed || at !== generation) return;
    if (!document.hasFocus()) theManager().suspend();
    else if (watching()) refresh();
  }, 0);
}

/** The window has the keyboard again: so do the nodes of whatever has the focus in it now. */
function onWindowFocus(): void {
  theManager().resume();
  if (watching()) refresh();
}
