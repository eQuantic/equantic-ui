/**
 * The lowering of a code surface (C# twin: `WebLoweringVisitor.Text.cs`, `LowerCodeSurface`).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { CodeSurfaceClipboard } from '../code-surface-clipboard';
import { tokenValue } from '../css-values';
import { MOUNTED_HOOK } from '../../dom/reconciler';
import { getPhotonTheme } from '../photon-context';
import { hashDeclaration, mergeAtomicDeclaration } from '../style-atomizer';
import type { CodeSurfaceModelLike, CodeSurfaceNode, PositionedNode } from '../nodes';
import type { KeyboardConventionValue } from '../enums.generated';
import { DISPOSABLE, nodeStateFor, positionOf, type NodeState } from '../node-states';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { cssCursor, element, prependClass, px } from './styles';
import { lowerNode } from './walk';
import { textLeaf } from './text';
import { numberItemRows } from './containers';
import { doorModifiers, focusSurface, focusedVersions, keyboardConvention, mark, openTextDoor, readAfterRender } from './text-door';

/**
 * The editable code surface. The child renders the lines and every mark under them — the active
 * line, the matches, the selection; this wraps them, paints the one mark that blinks (the caret) on
 * top of all of it, and holds the INPUT the keyboard types into.
 * <p>
 * Nothing about what a key or a click MEANS is decided here, and no column is turned into pixels:
 * the model (`ICodeSurfaceModel`, transpiled from the same C# the native host drives) answers both.
 * This file only turns DOM events into the arguments the model takes and paints the rectangles it
 * hands back.
 * </p>
 * <p>
 * TEXT comes through a textarea at the caret, never from `keydown`. A dead key (´ then a), an input
 * method's candidates, AltGr on a European layout, a phone's soft keyboard, dictation, the emoji
 * picker: each delivers its text as INPUT, and a surface that read characters off `keydown` lost
 * every one of them. So `keydown` carries only what the keymap claims as a command, and everything
 * else is left to become the `beforeinput`, the composition or the paste it really is. The textarea
 * holds nothing: what reaches it is taken out as an edit of the document.
 * </p>
 */
export function lowerCodeSurface(node: CodeSurfaceNode, context: LoweringContext, path: string): HtmlNode {
  const model = node.model;
  // ATOMISED, like every other node, with the SAME declarations the C# arm gives it (the web
  // realizer's LowerCodeSurface), so the two sides write one shape. The server builds this surface
  // on widths it cannot measure, so its component is marked and drawn again here at hydration, but
  // a client string beside a server class would still be the mismatch the atomizer exists to
  // prevent. `user-select: none` because a drag here extends the MODEL's selection, and the
  // browser's own text sweep would paint over the band the component draws.
  const surface = element(
    'div',
    {
      'pointer-events': 'auto',
      position: 'relative',
      outline: 'none',
      // pre: token runs carry REAL spaces between words — HTML would collapse them.
      'white-space': 'pre',
      'user-select': 'none',
      '-webkit-user-select': 'none',
      // The beam, as over any field: the browser shows one over text it can select, and this text
      // is no longer the browser's to select, so without it the pointer stayed an arrow.
      cursor: 'text',
    },
    [],
  );
  prependClass(surface, 'eq-code-surface');
  // Code reads left to right in every language, and its carets and its door stand at physical x (C# twin, #1568).
  surface.attributes['dir'] = 'ltr';
  // The surface's identity across rebuilds: its position's id, which it keeps while it lives and no
  // other node is ever given. Anything that has to find it AFTER the render (see revealCaret)
  // resolves by this, never by a reference.
  const position = positionOf(context.frame, node);
  const id = String(position.id);
  const state = nodeStateFor(position, CodeSurfaceState);
  state.id = id;
  surface.attributes['data-eq-code'] = id;

  // Its text is the door's value (#1333, C# twin: LowerCodeSurface), so what it draws is out of the
  // reading order: a reader heard an empty field and then the code as lines of their own.
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) {
    child.attributes['aria-hidden'] = 'true';
    // The child keeps its layers (the mark layer under the lines among them) inside a stacking
    // context of its OWN. A code block that carries a decoration draws it on a Stack whose layers
    // take a z-index, and those climbed over the caret painted after the child: the caret vanished
    // at the end of every line ending in `)`, `{` or `}`, because bracket matching decorates the pair
    // the moment the caret touches one (defect 18, docs/CODE-EDITOR-PLAN.md).
    mergeAtomicDeclaration(child, 'isolation', 'isolate');
    surface.children.push(child);
  }

  // The caret, on top of everything the child drew. Its ink comes from the NODE — an editor on an
  // inverse slab writes with an ink of its own, and the page theme's would vanish into the slab.
  const theme = getPhotonTheme();
  const caretInk = tokenValue(node.caretColor ?? theme.textPrimary);
  for (const caret of model.carets) {
    surface.children.push(
      mark(caret.x, caret.y, caret.width, caret.height, 'eq-code-caret', caretInk, 0),
    );
  }

  // THE INPUT, at the primary caret: an input method opens its candidate window where the text
  // will land, and a phone raises its keyboard for it.
  const primary = model.carets[0];
  const input: HtmlNode = {
    tag: 'textarea',
    attributes: {
      class: 'eq-code-input',
      style: primary
        ? `left:${px(primary.x)};top:${px(primary.y)};height:${px(primary.height)};`
        : 'left:0;top:0;',
      autocomplete: 'off',
      autocorrect: 'off',
      autocapitalize: 'off',
      spellcheck: 'false',
      'aria-multiline': 'true',
    },
    events: {},
    children: [],
  };
  if (node.label) input.attributes['aria-label'] = node.label;
  if (node.autofocus) {
    input.attributes['autofocus'] = '';
    // A textarea mounted after the page loaded never gets the browser's parse-time autofocus.
    input.events[MOUNTED_HOOK] = ((element: HTMLElement) =>
      element.focus({ preventScroll: true })) as unknown as EventHandler;
  }
  // Keyed, so it is always the same element whatever stands around it: matched by place among the
  // carets before it and the notes after, a press that added carets while a note appeared matched it
  // with a new caret's mark, and the input made anew in its place left the keyboard on the page (#1012).
  input.key = `${id}/input`;
  // The door holds what a reader hears the surface hold (#1333): the field and its text are one thing.
  // Written as the textarea's content, as the server writes it; the live value and the selection are
  // kept in step with the model after each render (readAfterRender).
  const reading = model.reading;
  if (reading.text.length > 0) input.children = [textLeaf(reading.text)];
  // Invalid, and why (#1078, C# twin: LowerCodeSurface): a state, and the description a text entry's twin
  // gives, hidden, named by the door's aria-describedby and present from the first paint, so a description
  // that appears changes attributes rather than the surface's shape. The component that shows the words
  // announces them itself. Keyed beside the door, as the door is.
  if (node.invalid === true) input.attributes['aria-invalid'] = 'true';
  const description = element('span', {});
  prependClass(description, 'eq-desc');
  description.attributes['hidden'] = '';
  description.key = `${id}/description`;
  if (node.description) {
    const descriptionId = `eq-desc-${hashDeclaration(node.description)}`;
    description.attributes['id'] = descriptionId;
    description.children.push(textLeaf(node.description));
    input.attributes['aria-describedby'] = descriptionId;
  }
  surface.children.push(input, description);

  // What the surface EXPLAINS (C# twin: LowerCodeSurface): each note over the code and the caret, at
  // its start and top in the surface's coordinates. A note takes the pointer: a press on it is its own,
  // never the code's under it and never the keyboard's leaving the input, and a pointer moving over it
  // reaches no model, so the card being read stays open. Its prose wraps: the surface's `pre` keeps the
  // spaces of the code's token runs, and a card's message is not one (the list's documentation below
  // neither), so a text of many lines inherited a line it could not leave.
  (node.notes ?? []).forEach((note, at) => {
    const positioned = note as PositionedNode;
    const explained = lowerNode(positioned.child, context, null, `${path}/note/${at}`);
    if (!explained) return;
    const wrapper = element(
      'div',
      {
        position: 'absolute',
        left: px(positioned.start ?? 0),
        top: px(positioned.top ?? 0),
        'white-space': 'normal',
      },
      [explained],
    );
    prependClass(wrapper, 'eq-code-note');
    const own = ((event: Event) => {
      event.stopPropagation();
      if (event.type === 'mousedown') event.preventDefault();
    }) as unknown as EventHandler;
    wrapper.events['pointerdown'] = own;
    wrapper.events['mousedown'] = own;
    wrapper.events['pointermove'] = own;
    wrapper.events['pointerup'] = own;
    surface.children.push(wrapper);
  });

  // What the surface OFFERS at its caret (C# twin: LowerCodeSurface): over the code and the caret, at
  // its origin in the surface's coordinates, as the input's listbox. The rows are options, numbered
  // as an Anchored listbox numbers its rows, and the input names the list and points at the one the
  // keyboard is on. A press on the list is the list's: it never reaches the code under it, which
  // would move the caret, and never takes the keyboard from the input.
  if (node.options) {
    const offered = lowerNode(node.options, context, null, path + '/1');
    if (offered) {
      const listId = `eq-options-${id}`;
      const origin = node.optionsOrigin ?? { x: 0, y: 0 };
      const list = element(
        'div',
        { position: 'absolute', left: px(origin.x), top: px(origin.y), 'white-space': 'normal' },
        [offered],
      );
      list.attributes['role'] = 'listbox';
      list.attributes['id'] = listId;
      numberItemRows(list, listId, { next: 0 });
      const keep = ((event: Event) => {
        event.stopPropagation();
        if (event.type === 'mousedown') event.preventDefault();
      }) as unknown as EventHandler;
      list.events['pointerdown'] = keep;
      list.events['mousedown'] = keep;
      // …and a pointer moving over the list is over the list, not over the code it hides.
      list.events['pointermove'] = keep;
      list.events['pointerup'] = keep;
      // No aria-expanded: ARIA allows it on a combobox and not on the textbox a textarea is, and
      // the list it controls and the option it points at already say that one is showing.
      input.attributes['aria-autocomplete'] = 'list';
      input.attributes['aria-controls'] = listId;
      const highlighted = node.highlightedOption ?? -1;
      if (highlighted >= 0) input.attributes['aria-activedescendant'] = `${listId}-${highlighted}`;
      surface.children.push(list);
    }
  }

  if (typeof document === 'undefined') return surface; // SSR: the marks are enough

  // A caret the model MOVED since the last render is brought into view — by a key, a command, a
  // find stepping to a match. The first render of a surface moves nothing: it is where it opened. A
  // surface that takes another's place is a first render too: what was revealed is its position's.
  const revealed = state.revealed;
  state.revealed = model.revealVersion;
  if (revealed !== undefined && revealed !== model.revealVersion) revealCaret(id);

  // The model ASKED for the keyboard (C# twin: PhotonHost.AdoptFocusRequests): an IDE after a file
  // opens, the editor's own find bar as it closes. Remembered per model and counted from 0, so a
  // request made before the surface was first drawn is honoured when it is, and one already honoured
  // is not honoured again when the surface is drawn once more.
  if ((focusedVersions.get(model) ?? 0) !== model.focusVersion) {
    focusedVersions.set(model, model.focusVersion);
    focusSurface(id);
  }

  readAfterRender('data-eq-code', id, model, reading);

  const changed = () => node.onChanged?.();
  // Copy and Cut run through the browser's copy event on whatever key the editor binds them to.
  openTextDoor(input, model, changed, surfaceClipboardOf(model), () => false);

  // THE POINTER AT REST, and what it holds (C# twin: PhotonHost's hover of a code surface, #1084). The pointer
  // reads its modifiers as the keys do, ⌘ and ⌃ apart on a Mac, and a modifier key pressed or released with
  // the pointer at rest, wherever the keyboard is, is a hover again at the same place on the page (see
  // watchCodeModifiers): the model hears no key released, and the link ⌘ shows over a name goes with the key.
  // The pointer looks as the model answers, after every render too, so a link that arrives with the pointer
  // still shows the hand.
  const convention = keyboardConvention();
  watchCodeModifiers(convention);
  if (resting?.model === model) showCursorAfterRender(resting);

  // The pointer's whole life goes to the model: the press, every move while it is held — which is
  // what draws a selection — and the release. CAPTURED on the press, so a drag that leaves the
  // surface keeps reporting until the button comes up, the way a selection drag does everywhere.
  const local = (event: MouseEvent) => {
    const box = (event.currentTarget as HTMLElement).getBoundingClientRect();
    return { x: event.clientX - box.left, y: event.clientY - box.top };
  };
  // The keyboard goes to the surface's input, WITHOUT the scroll `focus()` does by default: the
  // surface is taller than its viewport, so the browser scrolled the page to bring its top into
  // view on every press — measured: 78px on the first click of a double click, which put the second
  // click on another line and selected the wrong word.
  const focusInput = (event: MouseEvent) =>
    ((event.currentTarget as HTMLElement).querySelector('.eq-code-input') as HTMLElement | null)?.focus(
      { preventScroll: true },
    );
  // THE PRESS. A mouse's press is read from `mousedown`, because that is the only event that
  // carries the platform's click count: Chrome reports `detail: 0` on every `pointerdown`, measured,
  // so a surface that counted clicks there never saw a double click — the word and the line were
  // never selectable here. A finger or a pen has no click count to lose, and its compatibility
  // `mousedown` arrives only AFTER the touch ended, so for those the press is the `pointerdown`.
  // The capture is taken on the `pointerdown` either way, since it names the pointer to capture.
  // Who pressed is kept on the surface's position, not in this render's closure (#2217): a finger's press
  // renders again, and the compatibility `mousedown` that follows its release reaches the NEW render's
  // handler. Every `pointerdown` writes it, so a mouse's press, which always has one first, is read as a
  // mouse's again whatever a finger left; nothing else has to clear it.
  // A PRESSABLE drawn inside the surface takes its own press, as it does on Photon, where a press goes
  // to what is drawn on top: a diff's folded run opens on a press on its row. The surface captured
  // the pointer on every press, so the release went to the surface and the row's click never came.
  const onPressable = (event: Event) => {
    const surfaceElement = event.currentTarget as HTMLElement | null;
    const pressed = (event.target as Element | null)?.closest?.('button, [role="button"]');
    return pressed != null && pressed !== surfaceElement && surfaceElement?.contains?.(pressed) === true;
  };
  const press = (event: MouseEvent, clicks: number) => {
    // A press is no pointer at rest: ⌘ pressed during the drag it starts follows no link.
    if (resting?.model === model) resting = null;
    model.handlePointer('down', local(event), doorModifiers(event, convention), clicks);
    changed();
  };
  surface.events['pointerdown'] = ((event: PointerEvent) => {
    if (onPressable(event)) return;
    state.pressedBy = event.pointerType || 'mouse';
    (event.currentTarget as HTMLElement).setPointerCapture?.(event.pointerId);
    if (state.pressedBy !== 'mouse') {
      focusInput(event);
      press(event, 1);
    }
  }) as unknown as EventHandler;
  surface.events['mousedown'] = ((event: MouseEvent) => {
    if (onPressable(event)) return;
    // Cancelled, whoever pressed: the browser's own reaction to a press is to move the focus to what
    // was pressed — the code's text, which cannot hold it — and that took it from the input the
    // keyboard types into, the moment it had been given.
    event.preventDefault();
    if (state.pressedBy !== 'mouse') return;
    focusInput(event);
    // The platform counts the clicks — its double-click interval is a system setting, never ours.
    press(event, event.detail > 0 ? event.detail : 1);
  }) as unknown as EventHandler;
  surface.events['pointermove'] = ((event: PointerEvent) => {
    // Only the primary button HELD moves the selection, and only a pointer with NO button held passing
    // over the code is a hover, which the model waits on to explain what it rests on (C# twin:
    // PhotonHost.PointerMove): one dragged with another button rests on nothing. A finger has no hover:
    // it moves only while it presses.
    if (event.buttons === 0) {
      if (event.pointerType === 'touch') return;
      // Over a pressable drawn inside the surface, the pointer is the pressable's, as a press there is:
      // the code under it hears that the pointer left it (C# twin: PhotonHost.HoverCode).
      const phase = onPressable(event) ? 'exit' : 'hover';
      const at = local(event);
      const held = doorModifiers(event, convention);
      const element = event.currentTarget as HTMLElement;
      if (phase === 'hover') {
        resting = { model, element, id, clientX: event.clientX, clientY: event.clientY, modifiers: held, changed };
      } else if (resting?.model === model) resting = null;
      if (model.handlePointer(phase, at, held, 0)) changed();
      element.style.cursor = cssCursor(model.cursorAt(at));
      return;
    }
    if ((event.buttons & 1) === 0) return;
    if (model.handlePointer('move', local(event), doorModifiers(event, convention), 1)) changed();
  }) as unknown as EventHandler;
  surface.events['pointerleave'] = ((event: PointerEvent) => {
    if (resting?.model === model) resting = null;
    if (model.handlePointer('exit', local(event), doorModifiers(event, convention), 0)) changed();
  }) as unknown as EventHandler;
  surface.events['pointerup'] = ((event: PointerEvent) => {
    const element = event.currentTarget as HTMLElement;
    element.releasePointerCapture?.(event.pointerId);
    // A release on a pressable drawn inside the surface is the pressable's, as its press was: it is no
    // release of the code under it (#2217). A drag that began on the code reaches here with the surface
    // for its target whatever it ends over, since the capture retargets it, so it still ends.
    if (onPressable(event)) return;
    const at = local(event);
    const held = doorModifiers(event, convention);
    if (model.handlePointer('up', at, held, 1)) changed();
    // A mouse released over the code rests where it was released (C# twin: PhotonHost.PressUp): a modifier
    // changed next, with no move, is heard there, and the pointer looks as the model answers there now.
    if (event.pointerType === 'touch') return;
    const box = element.getBoundingClientRect();
    if (at.x < 0 || at.y < 0 || at.x > box.width || at.y > box.height) return;
    resting = { model, element, id, clientX: event.clientX, clientY: event.clientY, modifiers: held, changed };
    element.style.cursor = cssCursor(model.cursorAt(at));
  }) as unknown as EventHandler;

  return surface;
}

/**
 * What a code surface's position keeps between renders: the reveal version it was last rendered at
 * (see lowerCodeSurface), the pointer that pressed last, and its id, so that leaving lets go of a pointer resting over it.
 */
class CodeSurfaceState implements NodeState {
  /** Disposed when its position leaves the tree (`node-states.ts`). */
  static readonly $interfaces = DISPOSABLE;

  id = '';
  revealed: number | undefined = undefined;
  /** The pointer that made the last press: a finger or a pen presses on its `pointerdown`, a mouse on its
   *  `mousedown` (see lowerCodeSurface), and the two are in different renders (#2217). */
  pressedBy = 'mouse';

  dispose(): void {
    if (resting?.id === this.id) resting = null;
  }
}

/**
 * Where the pointer rests over a code surface (#1084): its model, the element it rests over, the point on the
 * PAGE, and what it held. Kept on the page, not the surface, because the code scrolls under a pointer that
 * does not move: the point is read against the surface's box as it stands when a modifier changes. A press,
 * the pointer leaving or resting on something else takes it away (C# twin: PhotonHost._codeHoverAt).
 */
type CodeRest = {
  model: CodeSurfaceModelLike;
  element: HTMLElement;
  /** The surface's id, which finds it again when the render replaced its element. */
  id: string;
  clientX: number;
  clientY: number;
  modifiers: number;
  changed: () => void;
};

let resting: CodeRest | null = null;

/** Where `rest` falls on its surface now, or null when the surface is gone. */
function restingAt(rest: CodeRest): { x: number; y: number } | null {
  const element = rest.element.isConnected === false
    ? (typeof document === 'undefined' ? null : (document.querySelector(`[data-eq-code="${rest.id}"]`) as HTMLElement | null))
    : rest.element;
  if (!element) return null;
  rest.element = element;
  const box = element.getBoundingClientRect();
  return { x: rest.clientX - box.left, y: rest.clientY - box.top };
}

let watchingModifiers = false;

/**
 * ONE document-level listener for the modifier keys, installed lazily by the lowering and idempotent, as the
 * draggable controller is (C# twin: a shell's flagsChanged, which PhotonHost.ModifiersChanged hears whatever
 * holds the keyboard). A modifier pressed or released with the pointer at rest over a code surface hands its
 * model a hover again where the pointer stands; the window losing the keyboard releases them all, since the
 * key's release goes to another window.
 */
function watchCodeModifiers(convention: KeyboardConventionValue): void {
  if (watchingModifiers || typeof document === 'undefined') return;
  watchingModifiers = true;
  const heard = (held: number) => {
    const rest = resting;
    if (!rest || rest.modifiers === held) return;
    rest.modifiers = held;
    const at = restingAt(rest);
    if (!at) return;
    if (rest.model.handlePointer('hover', at, held, 0)) rest.changed();
  };
  const keyed = (event: KeyboardEvent) => {
    if (modifierKey(event.key)) heard(doorModifiers(event, convention));
  };
  // Captured, so the code's own keydown hears the key after the hover it changed.
  document.addEventListener('keydown', keyed, true);
  document.addEventListener('keyup', keyed, true);
  if (typeof window !== 'undefined') window.addEventListener('blur', () => heard(0));
}

/** Whether a key is a modifier alone, whose press or release changes what the pointer holds. */
function modifierKey(key: string): boolean {
  return key === 'Meta' || key === 'Control' || key === 'Shift' || key === 'Alt';
}

/**
 * Shows the pointer over the surface it rests on as its model answers, after the render that drew it (#1084):
 * a link that arrives with the pointer still is a hand without a move.
 */
function showCursorAfterRender(rest: CodeRest): void {
  const show = () => {
    if (resting !== rest) return;
    const at = restingAt(rest);
    if (at) rest.element.style.cursor = cssCursor(rest.model.cursorAt(at));
  };
  if (typeof requestAnimationFrame === 'function') requestAnimationFrame(show);
  if (typeof setTimeout === 'function') setTimeout(show, 48);
}

/** The clipboard each code surface's model hands its keymap, one per model, which every lowering of
 *  it shares: a write waits for the copy event the newest lowering's handler answers. */
const surfaceClipboards = new WeakMap<object, CodeSurfaceClipboard>();

function surfaceClipboardOf(model: object): CodeSurfaceClipboard {
  let clipboard = surfaceClipboards.get(model);
  if (clipboard === undefined) {
    clipboard = new CodeSurfaceClipboard();
    surfaceClipboards.set(model, clipboard);
  }
  return clipboard;
}

/**
 * Brings the caret back into the viewport after a key moved it.
 *
 * Arrowing off the bottom of a long file, or right along a line wider than the box, used to leave
 * the caret exactly where the arithmetic put it — outside the visible rectangle. You kept typing
 * into a place you could not see, and the only way back was the scrollbar.
 *
 * After the render, not during it: the key mutates the controller, the app re-renders, and only then
 * is there a caret element at the new position to scroll to. `nearest` on both axes scrolls the
 * least that works — an editor already fully in view does not drag the page with it.
 */
function revealCaret(id: string): void {
  // Scrolling is a courtesy; a keystroke is not. An environment that cannot schedule skips it.
  if (typeof document === 'undefined') return;

  const reveal = () => {
    // Checked again, HERE. The whole point of this callback is that it runs later, and later is
    // long enough for the document to be gone — a test environment torn down between files, a
    // frame delivered after teardown. A deferred callback that assumes its world outlived it
    // throws where nothing can catch it: two unhandled ReferenceErrors, in CI only.
    if (typeof document === 'undefined') return;
    // By ID, never by a captured element. The keystroke rebuilds the tree, so the surface the
    // handler ran on is a corpse by the time this runs — and scrollIntoView on a detached caret
    // succeeds silently, which is how this looked implemented and did nothing.
    const caret = document.querySelector(`[data-eq-code="${id}"] .eq-code-caret`);
    caret?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
  };

  // AFTER the render. A keystroke's render runs at the end of its task, but a render it asks for in
  // turn waits for the next animation frame (core/render-scheduler.ts), so a microtask (or this
  // frame's callback) could look for a caret that has not moved yet, find the old one, and
  // correctly decide it is already on screen. The frame after next is the first one where the
  // caret is surely where the keystroke put it.
  //
  // BOTH routes, for the reason the render scheduler keeps both for a render that waits for a
  // frame: a hidden or throttled tab stops delivering frames, and that render still happens on the
  // timeout backstop. Scheduling only
  // on a frame is how this was written first, and in a tab that never painted it simply never ran.
  // Revealing twice is free — the second call finds the caret already on screen.
  if (typeof requestAnimationFrame === 'function') {
    requestAnimationFrame(() => requestAnimationFrame(reveal));
  }
  if (typeof setTimeout === 'function') setTimeout(reveal, 48);
}

/**
 * C# twin: `WebLoweringVisitor.Text.cs`, `LowerCodeSurface`.
 */
const codeSurfaceStrategy: LoweringStrategy<'codeSurface'> = { lower: (node, context, _horizontalAxis, path) => lowerCodeSurface(node, context, path) };

registerLowering('codeSurface', codeSurfaceStrategy);
