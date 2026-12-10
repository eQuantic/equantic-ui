/**
 * The lowering of every node kind the vocabulary declares, in one module for now: the strategies
 * (`strategies.ts`) call the functions below, and a later change gives each family a module of its own
 * (the C# `WebLoweringVisitor` partial files, one to one).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { CanvasPointer } from '../canvas-pointer';
import { ClipboardRefused, CodeSurfaceClipboard, browserPastesOn } from '../code-surface-clipboard';
import { modifiersOf, num, tokenValue } from '../css-values';
import { DomCanvasPainter } from '../canvas-painter';
import { declareCanvas } from '../canvas-surface';
import { declareLayoutBuilder } from '../layout-builders';
import { declareCustomLayout } from '../custom-layouts';
import type { MultiChildLayoutDelegate } from '../layout-delegates';
import { installSortableController } from '../../dom/sortable';
import { installDropZoneController } from '../../dom/drop-zone';
import { installPointerListener } from '../../dom/pointer-listener';
import { installGestureArena, type GestureRequest } from '../../dom/gesture-arena';
import type { GestureRecognizerFactory } from '../components/GestureRecognizerFactory';
import { MOUNTED_HOOK, clickWithEvent } from '../../dom/reconciler';
import { directionSetBy, getPhotonTheme } from '../photon-context';
import type { PointerEvent as HeardPointer } from '../value-types';
import { hashDeclaration, mergeAtomicDeclaration, replaceAtomicDeclaration } from '../style-atomizer';
import type { BoxStyleValue, CameraPreviewNode, CanvasNodeValue, CodeSurfaceModelLike, CodeSurfaceNode, DragItemNode, DropZoneNode, InheritedNode, LayoutBuilderValue, LayoutIdValue, ListenerNode, PositionedNode, RawGestureDetectorNode, SheetSurfaceNode, SortDropValue, SortableItemNode, SortableNode, TableViewCellNode, TableViewportNode, TextReadingLike, VisualNodeValue, WebFrameNode, ZoneDropValue } from '../nodes';
import type { KeyboardConventionValue } from '../enums.generated';
import { TAKES_KEY_FIRST } from '../../dom/shortcuts';
import { declareFrameChannel, releaseFrameChannel } from '../frame-channels';
import { declareTableViewport, tableCellPlace } from '../table-viewports';
import { DISPOSABLE, nodeStateFor, positionOf, type NodeState } from '../node-states';
import type { LoweringContext } from './registry';
import { atomicAttrs, cssCursor, element, prependClass, px, radiusValue, rigid, sizeValue } from './styles';
import { decorate, frameOf, lowerNode, pathScope, showLayer } from './walk';
import { textLeaf } from './text';
import { FOCUSABLE_TAGS } from './interaction';
import { BUILDER_BOX_STYLE, capsAt, fills, lowerBox, numberItemRows } from './containers';

/** Navigation mirror: a real <a href> (the SPA router intercepts internal clicks) with UA chrome
 * neutralized by the generated .eq-link — the child owns all visuals (the Pressable contract). */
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
  let pressedBy = 'mouse';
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
    pressedBy = event.pointerType || 'mouse';
    (event.currentTarget as HTMLElement).setPointerCapture?.(event.pointerId);
    if (pressedBy !== 'mouse') {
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
    if (pressedBy !== 'mouse') return;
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
 * The model a TEXT DOOR feeds (C# twins: `ICodeSurfaceModel`, `ISheetSurfaceModel`): what a key, some text,
 * a composition, the clipboard's events and focus are told, the same members on both surfaces.
 */
interface TextDoorModel {
  handleKey(key: string, modifiers: number, convention: KeyboardConventionValue, clipboard: unknown): boolean;
  handleText(text: string): boolean;
  setComposition(text: string): boolean;
  copyText(): string;
  cut(): string;
  paste(text: string): boolean;
  focusChanged(focused: boolean): void;
  claimsEscape(convention: KeyboardConventionValue): boolean;
}

/**
 * THE TEXT DOOR, one for every surface that keeps its text to itself: the code surface and the sheet
 * (D5 of docs/SPREADSHEET-PLAN.md). TEXT comes through the textarea, never from `keydown`: a dead key, an
 * input method's candidates, AltGr on a European layout, a phone's soft keyboard, dictation and the emoji
 * picker each deliver their text as INPUT, and a surface that read characters off `keydown` lost every one
 * of them. So `keydown` carries only what the model claims as a command, and everything else is left to
 * become the `beforeinput`, the composition or the paste it really is. The textarea holds nothing: what
 * reaches it is taken out as an edit of the model's document.
 * <p>
 * `clipboard` is what the model's copy keys write through (a code surface's binds Copy and Cut to keys an
 * app may move), or null to leave those keys to the browser's own copy, cut and paste events, as a sheet
 * does. `leftToBrowser` names keys the model is never handed: the browser's own, which a page must not
 * take (a sheet's F5 and reload chords). `modifiers` reads a key's modifiers, a Mac's Control apart from
 * its Command, as its shell does.
 * </p>
 */
function openTextDoor(
  input: HtmlNode,
  model: TextDoorModel,
  changed: () => void,
  clipboard: CodeSurfaceClipboard | null,
  leftToBrowser: (event: KeyboardEvent) => boolean,
  modifiers: (event: KeyboardEvent, convention: KeyboardConventionValue) => number = doorModifiers,
): void {
  const convention = keyboardConvention();
  const ime = compositionOf(model);

  input.events['keydown'] = ((event: KeyboardEvent) => {
    // An input method owns the keyboard while it composes: its keys build the composition, and
    // Enter, Escape and the arrows belong to its candidate window, not to the document.
    if (event.isComposing || event.keyCode === 229) return;
    if (leftToBrowser(event)) return;
    // Copy and Cut write through the browser's own copy event, on whatever key they are bound to; a
    // write it refused leaves the key to the browser. A paste on a key the browser pastes on waits for its
    // paste event, and on any other key reads through the Clipboard API (`CodeSurfaceClipboard`, #1028).
    // With no clipboard the copy keys are not the model's at all, and the browser's events carry them.
    if (clipboard) {
      clipboard.pasteAsked = false;
      clipboard.browserPastes = browserPastesOn(event, convention);
    }
    let claimed: boolean;
    try {
      claimed = model.handleKey(event.key, modifiers(event, convention), convention, clipboard);
    } catch (error) {
      if (!(error instanceof ClipboardRefused)) throw error;
      claimed = false;
    } finally {
      if (clipboard) clipboard.browserPastes = false;
    }
    if (claimed && clipboard?.pasteAsked) return;
    if (claimed) {
      event.preventDefault();
      changed();
    }
  }) as unknown as EventHandler;

  // What a binding of Escape around the surface asks before it fires (#1181; C# twin: PhotonHost.KeyDown,
  // which asks its code and sheet targets): the door keeps the key while its model would claim it, so a
  // dialog stays open over an open completion list or a cell being edited, and the keydown above takes it.
  // Asked of Escape alone: an app's own chord, ⌘K, answers before the door as it always has.
  input.events[TAKES_KEY_FIRST] = ((asked: CustomEvent<KeyboardEvent>) => {
    const key = asked.detail;
    if (key.key !== 'Escape' || key.shiftKey || key.altKey || key.ctrlKey || key.metaKey) return;
    if (model.claimsEscape(convention)) asked.preventDefault();
  }) as unknown as EventHandler;

  input.events['beforeinput'] = ((event: InputEvent) => {
    switch (event.inputType) {
      case 'insertText':
      case 'insertReplacementText':
        if (event.data && event.data === ime.committed) {
          // The commit, sent again as input: it is in the document already.
          ime.committed = null;
          event.preventDefault();
          return;
        }
        if (event.data) {
          model.handleText(event.data);
          // Text over an open composition REPLACES it, the platform's own rule, so this was its
          // commit, and compositionend has nothing left to do when it comes.
          if (ime.open) {
            ime.open = false;
            remember(ime, event.data);
          }
        }
        break;
      // A soft keyboard's Enter and Backspace arrive as INPUT, not as keys with names: Android
      // reports every key as "Unidentified" and says what it did here instead.
      case 'insertLineBreak':
      case 'insertParagraph':
        model.handleKey('Enter', 0, convention, null);
        break;
      case 'deleteContentBackward':
        model.handleKey('Backspace', 0, convention, null);
        break;
      case 'deleteContentForward':
        model.handleKey('Delete', 0, convention, null);
        break;
      case 'deleteWordBackward':
        model.handleKey('Backspace', wordModifier(convention), convention, null);
        break;
      case 'deleteWordForward':
        model.handleKey('Delete', wordModifier(convention), convention, null);
        break;
      // A composition's own steps cannot be cancelled and are not edits yet: the composition
      // events below turn them into the model's.
      case 'insertCompositionText':
        return;
      default:
        // Anything else — a paste the paste event already took, a drop, a format — would edit the
        // textarea into a state the document knows nothing about.
        break;
    }
    event.preventDefault();
    changed();
  }) as unknown as EventHandler;

  input.events['compositionupdate'] = ((event: CompositionEvent) => {
    ime.open = true;
    model.setComposition(event.data ?? '');
    changed();
  }) as unknown as EventHandler;
  input.events['compositionend'] = ((event: CompositionEvent) => {
    // Committed ONCE: an insertText may have committed it already (see beforeinput).
    if (ime.open) {
      ime.open = false;
      // The commit REPLACES the composition — or, with nothing to commit, it is cancelled.
      if (event.data) {
        model.handleText(event.data);
        remember(ime, event.data);
      } else model.setComposition('');
    }
    // What the input method left in the door is no part of the document: the render this asks for puts
    // the door's reading back (readAfterRender), rather than emptying it for a frame a reader would hear.
    changed();
  }) as unknown as EventHandler;

  input.events['paste'] = ((event: ClipboardEvent) => {
    event.preventDefault();
    const text = event.clipboardData?.getData('text/plain');
    // A Paste the key's command asked for waits for this event: it pastes what arrives, and tells the views.
    if (clipboard?.answer(text || null)) return;
    if (text && model.paste(text)) changed();
  }) as unknown as EventHandler;
  input.events['copy'] = ((event: ClipboardEvent) => {
    event.preventDefault();
    if (!event.clipboardData) return;
    // What a command's write was given, while one waits for this event; the selection otherwise. An
    // entry with nothing selected copies nothing, and the clipboard keeps what it held.
    const text = clipboard?.pending ?? model.copyText();
    if (!text) return;
    event.clipboardData.setData('text/plain', text);
    if (clipboard) clipboard.written = true;
  }) as unknown as EventHandler;
  input.events['cut'] = ((event: ClipboardEvent) => {
    event.preventDefault();
    // The copy reaches the clipboard before anything is deleted, the keymap's order: a write
    // that fails leaves the text where it was.
    if (!event.clipboardData) return;
    const text = model.copyText();
    if (!text) return;
    event.clipboardData.setData('text/plain', text);
    model.cut();
    changed();
  }) as unknown as EventHandler;

  input.events['focus'] = (() => {
    model.focusChanged(true);
    changed();
  }) as unknown as EventHandler;
  input.events['blur'] = (() => {
    // Leaving cancels a composition in the model, and closes it here with it.
    ime.open = false;
    model.focusChanged(false);
    changed();
  }) as unknown as EventHandler;
}

/**
 * What a code surface's position keeps between renders: the reveal version it was last rendered at
 * (see lowerCodeSurface), and its id, so that leaving lets go of a pointer resting over it.
 */
class CodeSurfaceState implements NodeState {
  /** Disposed when its position leaves the tree (`node-states.ts`). */
  static readonly $interfaces = DISPOSABLE;

  id = '';
  revealed: number | undefined = undefined;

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

/**
 * Keeps a text door holding what a reader hears its surface hold, and its selection where the surface's
 * caret is (#1333, C# twins: the door's content in LowerCodeSurface and LowerSheetSurface). A textarea's content is only
 * its value until something edits it, and an input method does, so the value is written here as well;
 * the selection exists only on the live element. Moving it is what makes a reader say the line the caret
 * moved to, the way a native field's caret does.
 * <p>
 * After the render, as revealCaret runs, and by the surface's id, never by a captured element. Never while an input
 * method composes: moving the selection under it would cancel the composition.
 * </p>
 * <p>
 * Not under a finger: a phone's keyboard reads the text around its caret and composes, corrects and
 * replaces words in it, and the door hands the model what is typed, never which range a correction meant
 * to replace, so a door holding the text would have the keyboard rewrite words it had already written
 * (#1333). There the door holds nothing, as it always did.
 * </p>
 */
function readAfterRender(attribute: string, id: string, model: object, reading: TextReadingLike): void {
  if (typeof document === 'undefined') return;
  const read = () => {
    if (typeof document === 'undefined') return;
    const door = document.querySelector<HTMLTextAreaElement>(`[${attribute}="${id}"] textarea.eq-code-input`);
    if (!door || compositionOf(model).open) return;
    if (underAFinger()) {
      if (door.value !== '') door.value = '';
      return;
    }
    if (door.value !== reading.text) door.value = reading.text;
    const start = Math.min(reading.anchor, reading.focus);
    const end = Math.max(reading.anchor, reading.focus);
    const direction = reading.focus < reading.anchor ? 'backward' : 'forward';
    if (door.selectionStart !== start || door.selectionEnd !== end || door.selectionDirection !== direction) {
      door.setSelectionRange(start, end, direction);
    }
  };
  if (typeof requestAnimationFrame === 'function') requestAnimationFrame(() => requestAnimationFrame(read));
  if (typeof setTimeout === 'function') setTimeout(read, 48);
}

/** Whether the page's primary pointer is a finger, whose keyboard composes in the text around its caret. */
function underAFinger(): boolean {
  return typeof window !== 'undefined' && typeof window.matchMedia === 'function'
    && window.matchMedia('(pointer: coarse)').matches;
}

/** The focus request each code surface's MODEL was last given the keyboard for (see lowerCodeSurface). */
const focusedVersions = new WeakMap<object, number>();

/**
 * Where a text door's input method stands: whether a composition is open, and the text it
 * committed in this task. Kept by MODEL, because the model outlives every render and a closure
 * does not.
 * <p>
 * A composition is committed ONCE, by whichever of two signals comes first: compositionend, or an
 * insertText while it is open (text over marked text replaces it, the platform's own rule). The
 * spec sends only compositionend, and a browser that also sent the committed text as input, before
 * compositionend or right after it, had it put in twice. The commit is remembered until the next
 * task, as long as an echo of it can come: a person cannot type inside the task that committed.
 * </p>
 */
interface CompositionState {
  open: boolean;
  committed: string | null;
}

const compositions = new WeakMap<object, CompositionState>();

function compositionOf(model: object): CompositionState {
  let state = compositions.get(model);
  if (!state) compositions.set(model, (state = { open: false, committed: null }));
  return state;
}

function remember(state: CompositionState, text: string): void {
  state.committed = text;
  setTimeout(() => {
    if (state.committed === text) state.committed = null;
  }, 0);
}

/**
 * Which keyboard tradition this browser's user lives in (the C# `KeyboardConvention`): Apple's on a
 * Mac, an iPad or an iPhone, the standard one everywhere else. Asked of the platform the browser
 * reports — the one fact only the host has, and the one thing a model must never guess.
 */
function keyboardConvention(): 'apple' | 'standard' {
  if (typeof navigator === 'undefined') return 'standard';
  const platform =
    (navigator as Navigator & { userAgentData?: { platform?: string } }).userAgentData?.platform ??
    navigator.platform ??
    '';
  return /mac|iphone|ipad|ipod/i.test(platform) ? 'apple' : 'standard';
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

/** The modifier that makes a deletion take a word: ⌥ on Apple, Ctrl (Command there) elsewhere. */
function wordModifier(convention: 'apple' | 'standard'): number {
  return convention === 'apple' ? 2 : 4;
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

  // AFTER the render, and the render is scheduled on an animation frame — so a microtask (or this
  // frame's) would look for a caret that has not moved yet, find the old one, and correctly decide
  // it is already on screen. The frame after the flush is the first one where the caret is where
  // the keystroke put it.
  //
  // BOTH routes, for the reason the render scheduler itself keeps both: a hidden or throttled tab
  // stops delivering frames, and the render still happens on the timeout backstop. Scheduling only
  // on a frame is how this was written first, and in a tab that never painted it simply never ran.
  // Revealing twice is free — the second call finds the caret already on screen.
  if (typeof requestAnimationFrame === 'function') {
    requestAnimationFrame(() => requestAnimationFrame(reveal));
  }
  if (typeof setTimeout === 'function') setTimeout(reveal, 48);
}

/**
 * Gives the surface with `id` the keyboard, after the render that draws it: the same timing and the
 * same two routes as {@link revealCaret}, and found by its id for the same reason (the element the
 * request arrived with is replaced by the render).
 *
 * Unlike a reveal, a focus given twice is not harmless. Where frames arrive, the timeout ran 16 ms
 * after the frame had honoured the request and honoured it again, so a control the user or the page
 * focused in between lost the keyboard to the code. The second route acts only when the first found
 * nothing to focus, or when nothing has the keyboard any more, which is the render taking the
 * focused element away.
 */
function focusSurface(id: string, attribute = 'data-eq-code'): void {
  if (typeof document === 'undefined') return;
  let given = false;
  const focus = () => {
    if (typeof document === 'undefined') return;
    const input = document.querySelector<HTMLElement>(`[${attribute}="${id}"] textarea.eq-code-input`);
    if (!input) return;
    if (given && document.activeElement !== null && document.activeElement !== document.body) return;
    given = true;
    input.focus({ preventScroll: true });
  };
  if (typeof requestAnimationFrame === 'function') {
    requestAnimationFrame(() => requestAnimationFrame(focus));
  }
  if (typeof setTimeout === 'function') setTimeout(focus, 48);
}

/**
 * One absolutely-positioned rectangle: a caret, or one line's band.
 *
 * The ink is painted HERE, from the node's own colours. It used to be left to a stylesheet class
 * that nobody ever wrote, so both marks were rendered — correct geometry, correct size — and filled
 * with nothing: the caret existed at the right place in the DOM and was invisible, which is the
 * worst of both worlds, because you cannot see where you are typing and nothing looks broken.
 */
function mark(
  left: number,
  top: number,
  width: number,
  height: number,
  className: string,
  ink: string,
  radius: number,
): HtmlNode {
  return {
    tag: 'div',
    attributes: {
      class: className,
      // px(), the spelling of every other length here (the C# TokenCss.Px twin), not a bare
      // `${n}px`: the server writes this mark with that formatter, so the two sides spell it alike.
      style:
        `position:absolute;left:${px(left)};top:${px(top)};width:${px(width)};height:${px(height)};` +
        `background-color:${ink};` +
        (radius > 0 ? `border-radius:${radius}px;` : '') +
        'pointer-events:none;',
    },
    events: {},
    children: [],
  };
}

/**
 * The spreadsheet's web half: a region that hands the platform's events to the sheet's MODEL (the C#
 * `ISheetSurfaceModel`; PhotonHost hands the same model the same events, so the two cannot drift). What a
 * key or a press means, and which cell a point lands on, are the model's answers: this half only says
 * where on the surface a point is, and paints the entry's carets, which blink.
 * <p>
 * Its keyboard is the code surface's TEXT DOOR (`openTextDoor`): a textarea at the model's input bounds,
 * the active cell's at rest and the caret's while a cell is edited, that holds the focus for the sheet's
 * whole life. The first character typed into a cell at rest may be a dead key or begin a composition, and
 * moving the focus to another element in the middle of one cancels it, so the door never moves (D5). Its
 * clipboard is the browser's own copy, cut and paste events (no permissions dance, the user's ⌘C is the
 * grant), and the browser's reload keys are never the sheet's.
 * </p>
 */
export function lowerSheetSurface(
  node: SheetSurfaceNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  // user-select off: a drag on the grid EXTENDS the sheet selection — the browser's native text
  // sweep would paint blue over the cells and fight the band.
  const view = element(
    'div',
    {
      // FIT-CONTENT, not nothing (C# twin: LowerSheetSurface): the box the door and the carets are placed
      // in is the sheet's own, as Photon's wrapper takes exactly its child's bounds.
      width: fill.width ? '100%' : 'fit-content',
      'max-width': sizeValue(cap),
      height: fill.height ? '100%' : undefined,
      // A sheet surface takes the pointer for its own cell hit-testing, so it declares itself a
      // target — `none` inherits from any transparent row above it.
      'pointer-events': 'auto',
      // The door and the carets stand at the model's rectangles, in the surface's own coordinates.
      position: 'relative',
      outline: 'none',
      'user-select': 'none',
      '-webkit-user-select': 'none',
    },
    child ? [child] : [],
  );
  prependClass(view, 'eq-sheet-surface');
  // The door and the carets stand at the model's physical x: left to right in every language (C# twin, #1568).
  view.attributes['dir'] = 'ltr';
  // No role of its own (#1081): the table it holds is the grid a reader walks, and the door is the field
  // that takes the sheet's keys, named as the sheet is.
  // The surface's identity across rebuilds, which a focus request finds it by after the render: its
  // position's id, kept while it lives.
  const id = String(positionOf(context.frame, node).id);
  view.attributes['data-eq-sheet'] = id;

  const model = node.model;

  // The entry's carets, over everything the child drew, in the cell text's ink.
  const caretInk = tokenValue(node.caretColor ?? getPhotonTheme().textPrimary);
  for (const caret of model.carets) {
    view.children.push(mark(caret.x, caret.y, caret.width, caret.height, 'eq-code-caret', caretInk, 0));
  }

  // THE DOOR, at the input bounds: an input method opens its window where the text will land.
  const at = model.inputBounds;
  const input: HtmlNode = {
    tag: 'textarea',
    attributes: {
      class: 'eq-code-input',
      style: `left:${px(at.x)};top:${px(at.y)};height:${px(at.height)};`,
      tabindex: '0',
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
  // The door's value is what the grid says now (#1333, C# twin: LowerSheetSurface), as Photon gives the
  // field it: a reader arriving on the sheet hears where it is from the field itself.
  const said = node.announcement ?? '';
  if (said.length > 0) input.children = [textLeaf(said)];
  view.children.push(input);
  readAfterRender('data-eq-sheet', id, model, { text: said, anchor: said.length, focus: said.length });

  // What the grid says now (C# twin: LowerSheetSurface, #1081): a visually hidden polite status, which a
  // reader speaks each time its words change, wherever its focus is.
  const announcement = element('div', {}, node.announcement ? [textLeaf(node.announcement)] : []);
  prependClass(announcement, 'eq-announcement');
  announcement.attributes['role'] = 'status';
  announcement.attributes['aria-live'] = 'polite';
  announcement.attributes['aria-atomic'] = 'true';
  view.children.push(announcement);

  const changed = () => node.onChanged?.();
  openTextDoor(input, model, changed, null, browserReloads);

  // The model ASKED for the keyboard back (C# twin: PhotonHost.AdoptFocusRequests): the formula bar or
  // the name box is done with it. Remembered per model and counted from 0, as a code surface's.
  if (typeof document !== 'undefined' && (focusedVersions.get(model) ?? 0) !== model.focusVersion) {
    focusedVersions.set(model, model.focusVersion);
    focusSurface(id, 'data-eq-sheet');
  }

  const local = (target: HTMLElement, clientX: number, clientY: number) => {
    const box = target.getBoundingClientRect();
    return { x: clientX - box.left, y: clientY - box.top };
  };

  // A press is the sheet's unless something drawn inside the surface takes it, as on Photon, where a
  // press goes to what is drawn on top: a header's pressable, a resize grip (`[data-eq-drag]`), or the
  // table's scrollbar, which cancels the pointerdown it takes.
  const notTheSheets = (event: Event) => {
    if (event.defaultPrevented) return true;
    const surfaceElement = event.currentTarget as HTMLElement | null;
    const owner = (event.target as Element | null)?.closest?.('button, [role="button"], [data-eq-drag]');
    return owner != null && owner !== surfaceElement && surfaceElement?.contains?.(owner) === true;
  };
  // A press on a resize grip drawn inside the sheet is the grip's drag, and the keyboard stays the sheet's, as on
  // Photon, where a press inside a sheet makes it the editing surface before anything drawn there takes the press
  // (BeginSheetEditing): a resize is one undo step, which ⌘Z takes back only from a sheet that still holds the
  // keyboard (#1092). The browser would move the focus on the press's `mousedown` to the grip's nearest focusable
  // ancestor, the page's body.
  const onAGrip = (event: Event) => (event.target as Element | null)?.closest?.('[data-eq-drag]') != null;
  const kindOf = (event: PointerEvent) =>
    event.pointerType === 'touch' ? 'touch' : event.pointerType === 'pen' ? 'stylus' : 'mouse';

  // The press in flight is kept by MODEL (sheetPresses): a sheet that follows a held drag renders on
  // every frame of it, and a press kept in this render's closure was gone by the time it lifted.
  const settle = () => {
    const press = sheetPresses.get(model);
    if (!press) return undefined;
    sheetPresses.delete(model);
    window.removeEventListener('blur', press.blur);
    try {
      press.target.releasePointerCapture?.(press.id);
    } catch {
      // The pointer is gone, and its capture with it.
    }
    return press;
  };
  const cancel = () => {
    const ended = settle();
    if (ended && model.handlePointer('cancel', { x: 0, y: 0 }, 0, 1, ended.kind)) changed();
  };
  // Where the press landed is read BEFORE the keyboard moves. The keyboard follows the press, focused
  // explicitly (relying on the browser's focus-on-click left the keydown handler deaf on some engines),
  // and without the scroll `focus()` does by default: a surface taller than its viewport had the
  // browser scroll the scroller around it, measured at 127px on the first press of the dashboard's
  // sheet, and a point read after it landed five rows below the one pressed.
  const begin = (event: MouseEvent, kind: string, clicks: number) => {
    const target = event.currentTarget as HTMLElement;
    const at = local(target, event.clientX, event.clientY);
    target.querySelector<HTMLElement>('textarea.eq-code-input')?.focus({ preventScroll: true });
    model.handlePointer('down', at, modifiersOf(event), clicks, kind);
    changed();
  };

  view.events['pointerdown'] = ((event: PointerEvent) => {
    sheetClicksAnswered.delete(model);
    if (sheetPresses.has(model)) cancel();
    if (notTheSheets(event)) {
      if (onAGrip(event))
        (event.currentTarget as HTMLElement).querySelector<HTMLElement>('textarea.eq-code-input')?.focus({ preventScroll: true });
      return;
    }
    const target = event.currentTarget as HTMLElement;
    const press = { id: event.pointerId, kind: kindOf(event), target, blur: cancel };
    sheetPresses.set(model, press);
    window.addEventListener('blur', press.blur);
    if (press.kind !== 'touch') {
      try {
        target.setPointerCapture?.(event.pointerId);
      } catch {
        // A script's event names no pointer to capture.
      }
    }
    // A mouse's press waits for its `mousedown`, the one event that carries the platform's click count
    // (Chrome reports `detail: 0` on every `pointerdown`, measured: lowerCodeSurface), whose double-click
    // interval is a system setting, never ours. A finger's and a pen's compatibility `mousedown` arrives
    // only after they lifted, so for those the press is the `pointerdown`.
    if (press.kind !== 'mouse') begin(event, press.kind, 1);
  }) as unknown as EventHandler;

  view.events['mousedown'] = ((event: MouseEvent) => {
    if (sheetPresses.get(model)?.kind !== 'mouse') {
      if (notTheSheets(event) && onAGrip(event)) event.preventDefault();
      return;
    }
    // The browser's own reaction to a press (a text sweep, a drag of what is under it, the focus moved
    // to whatever was pressed) would fight the band, the fill and the keyboard the sheet keeps.
    event.preventDefault();
    begin(event, 'mouse', event.detail > 0 ? event.detail : 1);
  }) as unknown as EventHandler;

  view.events['pointermove'] = ((event: PointerEvent) => {
    const target = event.currentTarget as HTMLElement;
    const press = sheetPresses.get(model);
    if (!press || press.id !== event.pointerId) {
      // A pointer resting on the sheet, no button held, looks as the engine answers: a crosshair where a
      // press would grab the fill handle. A finger has no hover.
      if (event.buttons === 0 && event.pointerType !== 'touch') {
        const cursor = notTheSheets(event) ? 'default' : model.cursorAt(local(target, event.clientX, event.clientY));
        target.style.cursor = cursor === 'default' ? '' : cssCursor(cursor);
      }
      return;
    }
    // A finger never drags a selection: the table around the cells may be panning it.
    if (press.kind === 'touch') return;
    if (event.buttons === 0) {
      cancel();
      return;
    }
    if (model.handlePointer('move', local(target, event.clientX, event.clientY), modifiersOf(event), 1, press.kind)) {
      changed();
    }
  }) as unknown as EventHandler;

  view.events['pointerup'] = ((event: PointerEvent) => {
    if (sheetPresses.get(model)?.id !== event.pointerId) return;
    const ended = settle()!;
    // The release of a finger's pan, which the table marked handled, is no tap.
    const phase = ended.kind === 'touch' && event.defaultPrevented ? 'cancel' : 'up';
    // A release the browser follows with a click, which is this press's; a pan's is followed by none, and
    // a mark left for it would swallow the next reader's activation.
    if (phase === 'up') sheetClicksAnswered.add(model);
    const at = local(ended.target, event.clientX, event.clientY);
    if (model.handlePointer(phase, at, modifiersOf(event), 1, ended.kind)) changed();
  }) as unknown as EventHandler;

  view.events['pointercancel'] = ((event: PointerEvent) => {
    if (sheetPresses.get(model)?.id === event.pointerId) cancel();
  }) as unknown as EventHandler;

  // A READER'S ACTIVATION (C# twin: PhotonHost.Activate, #1081): VoiceOver's press and a browser's
  // accessibility action arrive as a click that no press of the sheet's came before, on the cell or the
  // header activated. The sheet answers it as a press and a release at that cell's centre, the path a tap
  // takes, so the cell becomes active and a header selects its column or its row. The click that follows
  // a press the sheet already answered is that press's, and nothing more.
  // Handed the event, which a click is not by default (`clickWithEvent`): the cell is read from it.
  view.events['click'] = clickWithEvent((event: MouseEvent) => {
    if (sheetClicksAnswered.delete(model) || notTheSheets(event)) return;
    const cell = (event.target as Element | null)?.closest?.('[data-eq-cell]') as HTMLElement | null;
    if (!cell) return;
    const box = cell.getBoundingClientRect();
    const at = local(event.currentTarget as HTMLElement, box.left + box.width / 2, box.top + box.height / 2);
    model.handlePointer('down', at, 0, 1, 'mouse');
    model.handlePointer('up', at, 0, 1, 'mouse');
    changed();
  }) as unknown as EventHandler;

  return view;
}

/**
 * A key's modifiers as a text door reads them: ⌘ is Command and ⌃ is Control on a Mac, as the macOS shell
 * reports them, because a Mac gives the two different chords (Excel for Mac's ⌃; types the date and ⌘; the
 * time, ⌃G goes to a cell, the code editor's ⌃J joins lines); everywhere else Ctrl is Command, the
 * browser's idiom. The formula bar and the name box are code surfaces, so the sheet's chords read alike
 * in the grid and in them.
 */
function doorModifiers(
  event: { shiftKey: boolean; altKey: boolean; metaKey: boolean; ctrlKey: boolean },
  convention: KeyboardConventionValue,
): number {
  if (convention !== 'apple') return modifiersOf(event);
  return (event.shiftKey ? 1 : 0) | (event.altKey ? 2 : 0) | (event.metaKey ? 4 : 0) | (event.ctrlKey ? 8 : 0);
}

/** The browser's own reload keys, which a page never takes from it: F5, and R with ⌘ or Ctrl. */
function browserReloads(event: KeyboardEvent): boolean {
  if (event.key === 'F5') return true;
  return (event.metaKey || event.ctrlKey) && !event.altKey && (event.key === 'r' || event.key === 'R');
}

/** The press in flight on each sheet surface, by MODEL — see lowerSheetSurface. */
const sheetPresses = new WeakMap<object, { id: number; kind: string; target: HTMLElement; blur: () => void }>();

/** The sheets whose last press was released and whose click, which a browser sends after the release, is
 * still to come: kept by MODEL, as the press is, since the release can build the sheet again before it. */
const sheetClicksAnswered = new WeakSet<object>();

/**
 * The table viewport on the web, at the offset its model holds as the pass runs (C# twin:
 * `WebLoweringVisitor.LowerTableViewport`, which writes the same boxes at offset zero). A box that
 * clips, holding four bands of cells (the ones that scroll on both axes, the pinned columns, the pinned
 * rows, the corner), each with a layer the after-pass half moves by transform; the same four bands for
 * the marks, which take no pointer; a scrollbar on each axis, hidden until the window is measured. The
 * browser scrolls nothing here: the model owns the offset (see table-viewports.ts).
 */
export function lowerTableViewport(node: TableViewportNode, context: LoweringContext, path: string): HtmlNode {
  const pinnedRows = Math.min(Math.max(node.pinnedRows ?? 0, 0), node.rows.count);
  const pinnedColumns = Math.min(Math.max(node.pinnedColumns ?? 0, 0), node.columns.count);
  // The C# twin casts these to float before it spells them, so the spelling rounds the same here.
  const pinnedAcross = Math.fround(node.columns.offsetOf(pinnedColumns));
  const pinnedDown = Math.fround(node.rows.offsetOf(pinnedRows));
  const offset = node.scroll.offset;
  const role = node.role ?? 'group';
  // A table or a grid reads as rows of cells (C# twin: LowerTableViewport, #1081). A group has no rows,
  // and is still read row by row, as Photon reads it, whichever band draws a cell (#1331).
  const semantics: TableSemantics = {
    grid: role === 'grid',
    rows: role !== 'group',
    scope: pathScope(path),
  };
  const children: HtmlNode[] = [];
  for (let marks = 0; marks < 2; marks++) {
    for (let band = 0; band < 4; band++) {
      children.push(
        lowerTableBand(node, context, path, band, marks === 1, pinnedRows, pinnedColumns, pinnedAcross, pinnedDown, semantics),
      );
    }
  }
  children.push(lowerTableScrollbar(semantics.rows), lowerTableScrollbar(semantics.rows));
  children.push(semantics.rows ? lowerTableRows(node, semantics) : lowerGroupOrder(node, semantics));
  const view = element(
    'div',
    {
      position: 'relative',
      overflow: 'hidden',
      width: sizeValue(node.width) ?? '100%',
      height: sizeValue(node.height, true) ?? '100%',
      'min-width': '0',
      'min-height': '0',
      'max-width': '100%',
      // It takes the wheel, a press and a finger itself, so it declares itself a target, and the
      // browser pans and zooms nothing under it.
      'pointer-events': 'auto',
      'touch-action': 'none',
    },
    children,
  );
  view.attributes['role'] = role;
  // Its cells and bands stand at physical x and it scrolls by scrollLeft, whose origin moves under rtl:
  // it lays out left to right in every language until a table mirrors (C# twin, #1568).
  view.attributes['dir'] = 'ltr';
  if (semantics.rows) {
    // The whole grid's count, not the cells built: a reader is told where it is in a million rows.
    view.attributes['aria-rowcount'] = String(node.rows.count);
    view.attributes['aria-colcount'] = String(node.columns.count);
    if (semantics.grid) view.attributes['aria-multiselectable'] = 'true';
  }
  // A stop of the Tab order itself, before its cells': the keys it takes scroll it (table-viewports.ts),
  // and a scroller a keyboard cannot reach scrolls for nobody who only has a keyboard. Unless it
  // declines, for a component that composes it and keeps the keyboard.
  if (node.canRequestFocus !== false) view.attributes['tabindex'] = '0';
  if (node.label) view.attributes['aria-label'] = node.label;
  view.attributes['data-eq-table'] = declareTableViewport(positionOf(context.frame, node), {
    node,
    base: { across: offset.across, down: offset.down },
    pinnedAcross,
    pinnedDown,
  });
  return view;
}

/** One band: a clipping box at its edges, and the layer its cells sit on. */
function lowerTableBand(
  node: TableViewportNode,
  context: LoweringContext,
  path: string,
  band: number,
  marks: boolean,
  pinnedRows: number,
  pinnedColumns: number,
  pinnedAcross: number,
  pinnedDown: number,
  semantics: TableSemantics | null,
): HtmlNode {
  const holdsAcross = band === 1 || band === 3;
  const holdsDown = band === 2 || band === 3;
  const offset = node.scroll.offset;
  const cells: HtmlNode[] = [];
  const all = node.cells ?? [];
  for (let i = 0; i < all.length; i++) {
    const cell = all[i];
    if (Boolean(cell.mark) !== marks) continue;
    const inPinnedRow = cell.row < pinnedRows;
    const inPinnedColumn = cell.column < pinnedColumns;
    if ((inPinnedColumn ? 1 : 0) + (inPinnedRow ? 2 : 0) !== band) continue;
    // A cell's path segment is its key, its position, rather than its index: the window moves and
    // the index with it, and what is kept by path (a component's instance) must stay with the cell.
    const segment = (cell as { key?: string | null }).key ?? 'm' + i;
    const placed = lowerTableCell(node, cell, context, path + '/' + segment, inPinnedRow, inPinnedColumn, pinnedAcross, pinnedDown, offset, marks ? null : semantics);
    if (placed) cells.push(placed);
  }
  const layer = element('div', { position: 'absolute', left: '0', top: '0' }, cells);
  const box = element(
    'div',
    {
      position: 'absolute',
      overflow: 'hidden',
      left: holdsAcross ? '0' : px(pinnedAcross),
      top: holdsDown ? '0' : px(pinnedDown),
      width: holdsAcross ? px(pinnedAcross) : undefined,
      height: holdsDown ? px(pinnedDown) : undefined,
      right: holdsAcross ? undefined : '0',
      bottom: holdsDown ? undefined : '0',
      'pointer-events': marks ? 'none' : undefined,
    },
    [layer],
  );
  // A mark is drawn over the cells and is nothing to reach: no press, no Tab stop, nothing a reader
  // lands on, whatever it holds.
  if (marks) box.attributes['inert'] = '';
  // In a table or a grid the bands are boxes and nothing else: the rows own the cells they hold.
  if (semantics?.rows) {
    box.attributes['role'] = 'none';
    layer.attributes['role'] = 'none';
  }
  return box;
}

/** What a table view adds for a reader (#1081): whether it is a grid, whether it reads as rows (a table
 * and a grid do, a group reads as its cells in the same order), and the scope its cells' ids are unique
 * in, its place in the tree (`pathScope`), as a `Navigable` grid's are. */
interface TableSemantics {
  readonly grid: boolean;
  readonly rows: boolean;
  readonly scope: string;
}

/** The id a table's cell answers to, which its row's `aria-owns` names (C# twin: TableCellId). */
function tableCellId(scope: string, row: number, column: number): string {
  return `eq-tcell-${scope}-${row}-${column}`;
}

/** A cell of a table or a grid as a reader meets it (C# twin: DescribeTableCell): its id, its role, its
 * column and what it spans, and in a grid whether it is selected and whether it is current. */
function describeTableCell(wrapper: HtmlNode, cell: TableViewCellNode, semantics: TableSemantics): void {
  const role = cell.role ?? 'cell';
  wrapper.attributes['id'] = tableCellId(semantics.scope, cell.row, cell.column);
  // A group's cell is only owned, in reading order (lowerGroupOrder): it has no row to stand in.
  if (!semantics.rows) return;
  wrapper.attributes['role'] =
    role === 'columnHeader' ? 'columnheader' : role === 'rowHeader' ? 'rowheader' : semantics.grid ? 'gridcell' : 'cell';
  wrapper.attributes['aria-colindex'] = String(cell.column + 1);
  if (cell.rows > 1) wrapper.attributes['aria-rowspan'] = String(cell.rows);
  if (cell.columns > 1) wrapper.attributes['aria-colspan'] = String(cell.columns);
  if (!semantics.grid) return;
  // A cell says whether it is selected, and a header only when it is, as Photon's does.
  if (role === 'cell') wrapper.attributes['aria-selected'] = cell.selected ? 'true' : 'false';
  else if (cell.selected) wrapper.attributes['aria-selected'] = 'true';
  if (cell.current) wrapper.attributes['aria-current'] = 'true';
}

/** The reading order of a group (C# twin: LowerGroupOrder, #1331): one box of no size that owns every built
 * cell row by row, then column by column, whichever band draws it, which is the order Photon reads a group's
 * cells in. Last among the viewport's children, where the after-pass never looks. */
function lowerGroupOrder(node: TableViewportNode, semantics: TableSemantics): HtmlNode {
  const cells = (node.cells ?? [])
    .filter((cell) => !cell.mark)
    .slice()
    .sort((a, b) => a.row - b.row || a.column - b.column);
  const owner = element('div', { position: 'absolute', width: '0', height: '0', overflow: 'hidden' }, []);
  if (cells.length > 0) {
    owner.attributes['aria-owns'] = cells.map((cell) => tableCellId(semantics.scope, cell.row, cell.column)).join(' ');
  }
  return owner;
}

/** The rows of a table or a grid (C# twin: LowerTableRows): one per row that holds built cells, owning
 * them in column order whichever band draws them, since a row's cells live in the pinned column's band
 * and the body's. A browser places a cell by its order among the cells its row owns, not by its
 * `aria-colindex`, so a header stands over its column only while every row owns the same columns
 * (TableCellRole says what Safari read when the corner was left out). A box of no size, last among the viewport's children, where the after-pass, which
 * finds the bands and the scrollbars by their place, never looks. */
function lowerTableRows(node: TableViewportNode, semantics: TableSemantics): HtmlNode {
  const owned = new Map<number, TableViewCellNode[]>();
  for (const cell of node.cells ?? []) {
    if (cell.mark) continue;
    const row = owned.get(cell.row);
    if (row) row.push(cell);
    else owned.set(cell.row, [cell]);
  }
  const rows = [...owned.keys()]
    .sort((a, b) => a - b)
    .map((index) => {
      const cells = owned.get(index)!.slice().sort((a, b) => a.column - b.column);
      const row = element('div', {}, []);
      row.attributes['role'] = 'row';
      row.attributes['aria-rowindex'] = String(index + 1);
      row.attributes['aria-owns'] = cells.map((cell) => tableCellId(semantics.scope, cell.row, cell.column)).join(' ');
      return row;
    });
  const group = element('div', { position: 'absolute', width: '0', height: '0', overflow: 'hidden' }, rows);
  group.attributes['role'] = 'rowgroup';
  return group;
}

/** A cell, or a mark, placed in its band's layer over the rows and columns it covers, from the band's
 * corner less the scroll on each axis the band moves along, in double until it is written: the grid's far
 * rows are past what a float holds, their distance from the window's corner never is, so a mark and its
 * cell round alike. */
function lowerTableCell(
  node: TableViewportNode,
  cell: TableViewCellNode,
  context: LoweringContext,
  path: string,
  inPinnedRow: boolean,
  inPinnedColumn: boolean,
  pinnedAcross: number,
  pinnedDown: number,
  offset: { across: number; down: number },
  semantics: TableSemantics | null,
): HtmlNode | null {
  const place = tableCellPlace(node, cell);
  const x = inPinnedColumn ? place.x : place.x - pinnedAcross - offset.across;
  const y = inPinnedRow ? place.y : place.y - pinnedDown - offset.down;
  const child = lowerNode(cell.child, context, null, path + '/0');
  const wrapper = element('div', {
    display: 'grid',
    position: 'absolute',
    left: px(Math.fround(x)),
    top: px(Math.fround(y)),
    width: px(Math.fround(place.width)),
    height: px(Math.fround(place.height)),
  }, child ? [child] : []);
  // Where the cell is, for the after-pass that walks the Tab order row by row across the bands it is
  // painted in. Client-only, as the table's own key is.
  wrapper.attributes['data-eq-cell'] = `${cell.row}:${cell.column}`;
  // A keyed mark that glides names its key for the after-pass, which glides it in the grid
  // (table-viewports.ts): a transition on its left and top would glide it each time a scroll rebuilt
  // the cells. Client-only too: the server's first pass has nothing to glide from.
  const key = (cell as { key?: string | null }).key;
  if (cell.mark && cell.glide && key) wrapper.attributes['data-eq-glide'] = key;
  if (semantics) describeTableCell(wrapper, cell, semantics);
  return decorate(cell as unknown as VisualNodeValue, wrapper);
}

/** A scrollbar's track and thumb, hidden until the window is measured (C# twin). */
function lowerTableScrollbar(inTable: boolean): HtmlNode {
  const thumb = element('div', {
    position: 'absolute',
    background: 'var(--eq-color-scrollbar-thumb)',
    'border-radius': '999px',
  });
  const track = element(
    'div',
    { display: 'none', position: 'absolute', background: 'var(--eq-color-scrollbar-track)' },
    [thumb],
  );
  // A table's or a grid's children are its rows: a scrollbar is a box among them, and nothing else.
  if (inTable) track.attributes['role'] = 'none';
  return track;
}

/** Spec A11 mirror: explicitly sized <img> with object-fit and the rrect clip. */
/**
 * The live surface (C# twin: EmitVisitor.EmitCameraPreview). Without a session it is the SAME
 * SurfaceSubtle placeholder Image degrades to — both realizers must agree, or hydration does not.
 * With one, a muted autoplaying video the after-pass sweep wires to its MediaStream by id.
 */
export function lowerCameraPreview(node: CameraPreviewNode): HtmlNode {
  const radius = node.cornerRadius;
  const hasRadius =
    !!radius &&
    (radius.topLeft > 0 || radius.topRight > 0 || radius.bottomRight > 0 || radius.bottomLeft > 0);
  const sizing = atomicAttrs({
    width: px(node.width),
    height: px(node.height),
    'border-radius': hasRadius && radius ? radiusValue(radius) : undefined,
    'object-fit': 'cover',
    background: 'var(--eq-color-surface-subtle)',
  });

  if (!node.session) {
    return { tag: 'div', attributes: { ...sizing }, events: {}, children: [] };
  }
  return {
    tag: 'video',
    attributes: {
      ...sizing,
      'data-eq-camera': node.session.id,
      autoplay: '',
      muted: '',
      playsinline: '',
      'aria-label': node.label ?? '',
    },
    events: {},
    children: [],
  };
}

/** What a WebSandbox flag loosens of the frame's isolation: its `sandbox` token, in declaration order. */
/** WebSandbox.SameOrigin: the flag a frame that talks needs, so its document keeps its origin. */
const SAME_ORIGIN = 2;

const SANDBOX_TOKENS: ReadonlyArray<readonly [number, string]> = [
  [1, 'allow-scripts'],
  [SAME_ORIGIN, 'allow-same-origin'],
  [4, 'allow-forms'],
  [8, 'allow-popups'],
];

/**
 * What a WebSandbox flag hands the document of its page's: the features `allow` delegates to it
 * (Permissions Policy), in declaration order. A passkey is two features, signing in and creating one.
 */
const DELEGATED_FEATURES: ReadonlyArray<readonly [number, string]> = [
  [16, 'payment'],
  [32, 'camera'],
  [64, 'microphone'],
  [128, 'geolocation'],
  [256, 'fullscreen'],
  [512, 'clipboard-write'],
  [1024, 'publickey-credentials-get'],
  [1024, 'publickey-credentials-create'],
];

/**
 * A sandboxed iframe (C# twin: WebRealizer.LowerWebFrame). `sandbox` is ALWAYS emitted — empty
 * means fully locked — with one `allow-` token per flag that loosens the isolation, and a flag that
 * hands the document something of the page's writes its feature into `allow`, which is absent when
 * there is none (#1228). Both halves are pinned against web-frame-attributes.fixture.json, which the
 * C# realizer writes. The border is the frame's own 1990s default, so it goes.
 *
 * The content is ONE attribute and no precedence: WebContent is an address or a document and never
 * both. This doc used to say "inline document wins over source", which is what the node's two
 * nullable strings needed and what the type now makes unrepresentable.
 */
export function lowerWebFrame(node: WebFrameNode, context: LoweringContext): HtmlNode {
  // A frame that talks to a document without an origin of its own is refused, naming the fix, in the
  // words the server's half uses (C# twin, pinned by web-frame-channel.fixture.json, #2078): no
  // message could be traced to it or addressed to it, and the channel would be silent.
  if (node.onMessage || node.post) {
    if (node.content?.isInline) {
      throw new Error(
        `The WebFrame "${node.title ?? ''}" talks (OnMessage or Post) to a document handed over whole, which has no ` +
          'origin of its own a message could be traced to or addressed to, so the channel would hear and send ' +
          'nothing. Load the document by address, with WebContent.Url, or drop OnMessage and Post (#2078).',
      );
    }
    if (!(node.sandbox & SAME_ORIGIN)) {
      throw new Error(
        `The WebFrame "${node.title ?? ''}" talks (OnMessage or Post), and its Sandbox lacks WebSandbox.SameOrigin: ` +
          'the browser gives its document an opaque origin, so no message could be traced to it or addressed to ' +
          'it, and the channel would hear and send nothing. Add WebSandbox.SameOrigin to its Sandbox, or drop ' +
          'OnMessage and Post (#2078).',
      );
    }
  }
  const tokens = SANDBOX_TOKENS.filter(([flag]) => node.sandbox & flag).map(([, token]) => token);
  const features = DELEGATED_FEATURES.filter(([flag]) => node.sandbox & flag).map(([, feature]) => feature);

  const radius = node.cornerRadius;
  const hasRadius =
    !!radius &&
    (radius.topLeft > 0 || radius.topRight > 0 || radius.bottomRight > 0 || radius.bottomLeft > 0);

  const attributes: Record<string, string> = {
    ...atomicAttrs({
      // A document takes the pointer, as a scroller does (C# twin): `none` inherits from any
      // transparent row or column above, and a frame that is not a target passed every press to the
      // page behind it (#2078).
      'pointer-events': 'auto',
      width: sizeValue(node.width),
      height: sizeValue(node.height, true),
      'flex-shrink': rigid(node.width, node.height),
      border: '0',
      display: 'block',
      'border-radius': hasRadius && radius ? radiusValue(radius) : undefined,
    }),
    sandbox: tokens.join(' '),
    title: node.title ?? '',
  };
  if (features.length > 0) attributes['allow'] = features.join('; ');
  // ONE attribute, no precedence: WebContent is an address or a document and never both.
  if (node.content?.value) attributes[node.content.isInline ? 'srcdoc' : 'src'] = node.content.value;

  // The channel to the document (#2078): declared on the position's state and stamped on the iframe,
  // which the after-pass commit finds once the pass is written. A frame that talks to a document
  // without its own origin was refused above, so what is left without an address here is a frame
  // given none yet. A frame that stops asking lets go of what its position kept, so a dropped
  // callback is never called.
  const address = node.content && !node.content.isInline ? node.content.value : '';
  if (address && (node.onMessage || node.post)) {
    attributes['data-eq-frame'] = declareFrameChannel(positionOf(context.frame, node), {
      address,
      onMessage: node.onMessage ?? undefined,
      post: node.post ?? undefined,
    });
  } else {
    const position = context.frame?.elementAt(node);
    if (position) releaseFrameChannel(position);
  }

  return { tag: 'iframe', attributes, events: {}, children: [] };
}

/** W3: the app's own drawing as one inline `<svg>`, with its pointer handlers attached. */
export function lowerCanvas(node: CanvasNodeValue, context: LoweringContext): HtmlNode {
  // Its position's id keys its element, as its path did, so a canvas that takes another's place is
  // given an element of its own; and, when it fills, the drawing the after-pass makes once it is
  // measured.
  const position = positionOf(context.frame, node);
  const id = String(position.id);
  const width = node.width?.kind === 'fixed' ? node.width.value : 0;
  const height = node.height?.kind === 'fixed' ? node.height.value : 0;
  const measured = width > 0 && height > 0;

  // A FIXED canvas knows its box here, so it draws once and SSR carries the final picture. A
  // FILLING one does not — CSS decides its box after this markup exists — so it is DECLARED and
  // drawn again the moment the element has been measured (see canvas-surface). Drawing it now at
  // zero would put every `p.size.width / 2` in the top-left corner and leave it there.
  const painter = new DomCanvasPainter(width, height);
  if (measured) node.draw(painter);
  else declareCanvas(position, { draw: node.draw });

  // Whether anything listens decides the pointer declaration below, so it is settled BEFORE the
  // style is built rather than appended to a finished string.
  const listens = Boolean(
    node.onPointerDown || node.onPointerMove || node.onPointerUp || node.onPointerLeave,
  );
  // Handlers that follow a drag, a press and a move, claim the finger (C# twin, #1786).
  const drags = Boolean(node.onPointerDown && node.onPointerMove);

  const attributes: Record<string, string | undefined> = {
    // DECLARATIONS, not a hand-built string: `atomicAttrs` hashes each (property, value) into the
    // same atomic class the C# atomizer produces for the same pair, so one canvas is one set of
    // shared classes whichever side rendered it. Written as a string, the client emitted an inline
    // style where SSR had emitted classes — the same element styled two ways depending on who drew
    // it, which is exactly what the atomizer exists to prevent.
    ...atomicAttrs({
      display: 'block',
      width: width > 0 ? px(width) : '100%',
      height: height > 0 ? px(height) : '100%',
      // A canvas that listens TAKES the pointer, and one that does not stays out of the way.
      // `pointer-events` inherits, and a layout node that paints nothing disclaims it (see
      // LowerFlex), so an interactive canvas inside almost any layout inherited the disclaimer and
      // went mute: the handlers were never called and the arithmetic behind them stayed right,
      // which is how a green suite kept saying nothing was wrong. Photon needs neither line — it
      // registers a region per canvas and skips one with no handlers — so this is the same rule
      // said in the DOM's language. The C# realizer writes the identical pair.
      'pointer-events': listens ? 'auto' : 'none',
      // A finger's drag is the canvas's, not the page's, when its handlers follow one (#1786): with
      // the default `touch-action` a phone scrolled the sheet and cancelled the pointer stream they
      // were following. A canvas that only hovers or only takes a press leaves the finger to the
      // page. The C# realizer writes the same declaration.
      'touch-action': drags ? 'none' : undefined,
    }),
  };
  // A viewBox only when the box is known: a filling canvas draws in the same coordinates the
  // browser lays out, so nothing should scale.
  if (measured) attributes['viewBox'] = `0 0 ${num(width)} ${num(height)}`;
  // The marker the surface controller finds after the DOM is written.
  if (!measured) attributes['data-eq-canvas-fill'] = id;
  if (node.label) {
    attributes['role'] = 'img';
    attributes['aria-label'] = node.label;
  } else {
    attributes['aria-hidden'] = 'true';
  }
  if (listens) attributes['data-eq-canvas'] = '1';

  // The pointer, in the CANVAS's coordinates. `getBoundingClientRect` is what turns the page's
  // point into the canvas's — the browser's equivalent of the host subtracting the box's origin.
  const local = (event: PointerEvent, pressed: boolean): CanvasPointer => {
    const target = event.currentTarget as SVGElement | null;
    const box = target?.getBoundingClientRect();
    // The same expression the key path uses — an app that gestures differently under ⌘ must read
    // the same number wherever it asks, and this reported a constant 0 before.
    const modifiers = modifiersOf(event);
    return new CanvasPointer(
      event.clientX - (box?.left ?? 0),
      event.clientY - (box?.top ?? 0),
      pressed,
      modifiers,
    );
  };

  const events: HtmlNode['events'] = {};
  if (listens) {
    // The press is captured whenever the canvas listens for ANYTHING, not only when it listens for
    // the press itself: on Photon `PressDown` sets the pressed canvas unconditionally, so a canvas
    // with only OnPointerMove/OnPointerUp still owns the drag that leaves its box. Installing this
    // handler only for onPointerDown made the web disagree with a case the native tests pin.
    events['pointerdown'] = (event) => {
      const pointer = event as PointerEvent;
      (pointer.currentTarget as Element | null)?.setPointerCapture?.(pointer.pointerId);
      node.onPointerDown?.(local(pointer, true));
    };
  }
  if (node.onPointerMove) {
    events['pointermove'] = (event) => {
      const pointer = event as PointerEvent;
      node.onPointerMove?.(local(pointer, pointer.buttons !== 0));
    };
  }
  if (node.onPointerUp) {
    events['pointerup'] = (event) => node.onPointerUp?.(local(event as PointerEvent, false));
  }
  if (node.onPointerLeave) {
    events['pointerleave'] = () => node.onPointerLeave?.();
  }
  return { tag: 'svg', attributes, events, children: painter.shapes, key: id };
}

/**
 * A `LayoutBuilder` (#1555): the box that fills on both axes, holding what the builder answers for the
 * room the browser last measured it at, shown in the position's slot as a layer is. Before the first
 * measurement it holds nothing, which is what the server writes, so hydration adopts it. The box is
 * marked for the pass's commit, which measures it (layout-builders.ts); a box the server wrote carries
 * no mark, and the client's adds it, as a canvas's.
 */
export function lowerLayoutBuilder(node: LayoutBuilderValue, context: LoweringContext, path: string): HtmlNode {
  const { id, state } = declareLayoutBuilder(positionOf(frameOf(context), node));
  const built = state.childFor(node, node.builder);
  const child = built ? showLayer(node, built, context) : null;
  const box = lowerBox({ nodeKind: 'box', style: BUILDER_BOX_STYLE, child }, context, path);
  box.attributes['data-eq-layout-builder'] = id;
  return box;
}

/**
 * A custom layout (#1556; C# twin `LowerCustomLayout`): the box that fills on both axes, positioned and hidden until
 * the pass's commit places its children, each in a wrapper at the origin that passes the pointer through, with the
 * box its bounds are set on inside it. The box is marked for the commit (custom-layouts.ts); the server writes no
 * mark, and the client's adds it, as a builder's.
 */
export function lowerCustomLayout(
  node: object,
  delegate: MultiChildLayoutDelegate,
  children: LayoutIdValue[],
  context: LoweringContext,
  path: string,
): HtmlNode {
  const { id } = declareCustomLayout(
    positionOf(frameOf(context), node),
    delegate,
    children.map((child) => child.id),
  );
  const box = lowerBox({ nodeKind: 'box', style: BUILDER_BOX_STYLE, child: null }, context, path, {
    position: 'relative',
    visibility: 'hidden',
  });
  children.forEach((child, i) => {
    const at = `${path}/${i}`;
    const content = lowerBox({ nodeKind: 'box', style: {} as BoxStyleValue, child: child.child }, context, at, {
      'pointer-events': 'auto',
    });
    box.children.push(
      element(
        'div',
        {
          position: 'absolute',
          top: '0',
          left: '0',
          display: 'flex',
          'flex-direction': 'column',
          'align-items': 'flex-start',
          'pointer-events': 'none',
        },
        [content],
      ),
    );
  });
  box.attributes['data-eq-custom-layout'] = id;
  return box;
}

/**
 * A value for a subtree, lowered as its child one step down (C# `Visit(InheritedComponent)`). A
 * `Directionality` is the one the page itself hears (#1568): it writes `dir` on its child's own element,
 * so every start and end the subtree writes as logical CSS mirrors under it, and a direction that changes
 * rewrites one attribute. It adds no element, which would take what a parent writes on its child; an
 * element that already says its direction keeps it, so the nearest `Directionality` wins.
 */
export function lowerInherited(
  node: InheritedNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  const direction = directionSetBy(node);
  if (direction !== null && child && child.tag !== '#text' && child.attributes['dir'] === undefined) {
    child.attributes['dir'] = direction === 'rightToLeft' ? 'rtl' : 'ltr';
  }
  return child;
}

/**
 * What hears the raw pointer over a subtree (#1562, the C# LowerListener twin): the same layout-transparent div as a
 * context target, marked `data-eq-listener` with its behaviour, which the pointer controller (dom/pointer-listener.ts)
 * hit-tests and tells as `eq-pointer`, turned here into the C# callback of the event's phase.
 */
export function lowerListener(node: ListenerNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    'pointer-events': 'auto',
    height: fill.height ? '100%' : undefined,
  });
  host.attributes['data-eq-listener'] =
    node.behavior === 'opaque' ? 'opaque' : node.behavior === 'translucent' ? 'translucent' : 'defer';
  const callbacks: Partial<Record<string, ((event: HeardPointer) => void) | null | undefined>> = {
    down: node.onPointerDown,
    move: node.onPointerMove,
    up: node.onPointerUp,
    cancel: node.onPointerCancel,
    hover: node.onPointerHover,
    scroll: node.onPointerScroll,
  };
  host.events['eq-pointer'] = ((ev: Event) => {
    const heard = (ev as CustomEvent<HeardPointer>).detail;
    callbacks[heard.phase]?.(heard);
  }) as unknown as EventHandler;
  installPointerListener();
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * Gestures of the app's own over a subtree (#1563, the C# LowerRawGestureDetector twin): the same layout-transparent
 * div as a listener, marked with its behaviour as a listener is, so the browser's hit test reads it by the same
 * rule, and marked `data-eq-gestures` for the arena's controller (dom/gesture-arena.ts). The controller asks it for
 * its factories with `eq-gestures` before its recognizers hear anything, and this handler, which every build
 * replaces, answers with the ones the latest build wrote.
 */
export function lowerRawGestureDetector(node: RawGestureDetectorNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    'pointer-events': 'auto',
    height: fill.height ? '100%' : undefined,
  });
  host.attributes['data-eq-listener'] =
    node.behavior === 'opaque' ? 'opaque' : node.behavior === 'translucent' ? 'translucent' : 'defer';
  host.attributes['data-eq-gestures'] = '';
  const gestures = node.gestures ?? [];
  host.events['eq-gestures'] = ((ev: Event) => {
    (ev as CustomEvent<GestureRequest>).detail.gestures = gestures as readonly GestureRecognizerFactory[];
  }) as unknown as EventHandler;
  installGestureArena();
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * A list a pointer sorts (#1535, C# twin: LowerSortable): no element of its own, its CHILD marked as the
 * list the sortable controller finds, and the controller's custom events turned into the C# callbacks.
 */
export function lowerSortable(
  node: SortableNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  child.attributes['data-eq-sort'] = node.group ?? '';
  child.attributes['data-eq-sort-id'] = node.id;
  child.attributes['data-eq-sort-axis'] = node.axis === 'horizontal' ? 'x' : 'y';
  if (node.label) {
    child.attributes['data-eq-sort-label'] = node.label;
    // A named list is a labelled group to a reader, unless what it marks already says what it is (a
    // tree's host). C# twin: LowerSortable.
    if (child.attributes['role'] === undefined) {
      child.attributes['role'] = 'group';
      if (child.attributes['aria-label'] === undefined) child.attributes['aria-label'] = node.label;
    }
  }
  if (node.nests) child.attributes['data-eq-sort-nests'] = '1';
  // A list whose items have depths (#1594): how far across the axis one depth is indented. C# twin: LowerSortable.
  // A finite indent above 0, the rule SortPlacement.HasDepths states (the lowering cannot import the twin).
  if (node.indent !== undefined && Number.isFinite(node.indent) && node.indent > 0)
    child.attributes['data-eq-sort-indent'] = num(node.indent);
  if (node.enabled === false) child.attributes['data-eq-sort-off'] = '1';
  // The words a reader hears while the keyboard sorts (#1564), which the controller reads from the list the item
  // was picked up from. A list with none says nothing. C# twin: LowerSortable.
  const words = node.announcements;
  if (words) {
    child.attributes['data-eq-sort-say-instructions'] = words.instructions;
    child.attributes['data-eq-sort-say-picked-up'] = words.pickedUp;
    child.attributes['data-eq-sort-say-moved'] = words.moved;
    child.attributes['data-eq-sort-say-moved-into'] = words.movedInto;
    child.attributes['data-eq-sort-say-refused'] = words.refused;
    child.attributes['data-eq-sort-say-dropped'] = words.dropped;
    child.attributes['data-eq-sort-say-dropped-into'] = words.droppedInto;
    child.attributes['data-eq-sort-say-put-back'] = words.putBack;
  }
  // The list's own look of a carried item (#1602), each member it sets, which the controller lays over the browser's
  // theme when it lifts an item from this list. A list with no style of its own writes none. C# twin: LowerSortable.
  const own = node.style;
  if (own) {
    if (own.liftedOpacity != null) child.attributes['data-eq-sort-look-lifted'] = num(own.liftedOpacity);
    if (own.copyOpacity != null) child.attributes['data-eq-sort-look-copy-opacity'] = num(own.copyOpacity);
    if (own.copyElevation != null) child.attributes['data-eq-sort-look-copy-elevation'] = String(own.copyElevation);
    if (own.maxLean != null) child.attributes['data-eq-sort-look-lean'] = num(own.maxLean);
  }
  const dropped = node.onDropped;
  child.events['eq-sort-dropped'] = ((ev: Event) =>
    dropped((ev as CustomEvent<SortDropValue>).detail)) as unknown as EventHandler;
  if (node.onHovered) {
    const hovered = node.onHovered;
    child.events['eq-sort-hovered'] = ((ev: Event) =>
      hovered((ev as CustomEvent<SortDropValue | null>).detail ?? null)) as unknown as EventHandler;
  }
  if (node.accepts) {
    const accepts = node.accepts;
    child.events['eq-sort-accepts'] = ((ev: Event) => {
      const question = (ev as CustomEvent<{ drop: SortDropValue; accepted: boolean }>).detail;
      question.accepted = accepts(question.drop);
    }) as unknown as EventHandler;
  }
  installSortableController();
  return child;
}

/**
 * An area items are carried over (#2117, C# twin: LowerDropZone): no element of its own, its CHILD marked as the zone
 * the zone controller finds, and the controller's custom events turned into the C# callbacks.
 */
export function lowerDropZone(
  node: DropZoneNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  child.attributes['data-eq-zone'] = node.group ?? '';
  child.attributes['data-eq-zone-id'] = node.id;
  // The app's steps, which the controller snaps a place to and the keyboard moves by. An axis without one writes
  // nothing. C# twin: LowerDropZone.
  const across = node.step?.width ?? 0;
  const down = node.step?.height ?? 0;
  if (across > 0) child.attributes['data-eq-zone-step-x'] = num(across);
  if (down > 0) child.attributes['data-eq-zone-step-y'] = num(down);
  if (node.label) {
    child.attributes['data-eq-zone-label'] = node.label;
    // A named zone is a labelled group to a reader, unless what it marks already says what it is. C# twin:
    // LowerDropZone.
    if (child.attributes['role'] === undefined) {
      child.attributes['role'] = 'group';
      if (child.attributes['aria-label'] === undefined) child.attributes['aria-label'] = node.label;
    }
  }
  if (node.enabled === false) child.attributes['data-eq-zone-off'] = '1';
  // The words a reader hears while the keyboard carries an item, which the controller reads from the zone the item was
  // picked up from. A zone with none says nothing. C# twin: LowerDropZone.
  const words = node.announcements;
  if (words) {
    child.attributes['data-eq-zone-say-instructions'] = words.instructions;
    child.attributes['data-eq-zone-say-picked-up'] = words.pickedUp;
    child.attributes['data-eq-zone-say-moved'] = words.moved;
    child.attributes['data-eq-zone-say-refused'] = words.refused;
    child.attributes['data-eq-zone-say-dropped'] = words.dropped;
    child.attributes['data-eq-zone-say-put-back'] = words.putBack;
  }
  const dropped = node.onDropped;
  child.events['eq-zone-dropped'] = ((ev: Event) =>
    dropped((ev as CustomEvent<ZoneDropValue>).detail)) as unknown as EventHandler;
  if (node.onHovered) {
    const hovered = node.onHovered;
    child.events['eq-zone-hovered'] = ((ev: Event) =>
      hovered((ev as CustomEvent<ZoneDropValue | null>).detail ?? null)) as unknown as EventHandler;
  }
  if (node.accepts) {
    const accepts = node.accepts;
    child.events['eq-zone-accepts'] = ((ev: Event) => {
      const question = (ev as CustomEvent<{ drop: ZoneDropValue; accepted: boolean }>).detail;
      question.accepted = accepts(question.drop);
    }) as unknown as EventHandler;
  }
  if (node.describes) {
    const describes = node.describes;
    child.events['eq-zone-describes'] = ((ev: Event) => {
      const question = (ev as CustomEvent<{ drop: ZoneDropValue; said: string }>).detail;
      question.said = describes(question.drop);
    }) as unknown as EventHandler;
  }
  installDropZoneController();
  return child;
}

/**
 * One item carried over a zone (#2117, C# twin: LowerDragItem): its child marked with the item's id, and a target for
 * the pointer, which `none` from a transparent layer above would otherwise take away.
 */
export function lowerDragItem(
  node: DragItemNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  replaceAtomicDeclaration(child, 'pointer-events', 'auto');
  child.attributes['data-eq-zone-item'] = node.id;
  if (node.name) child.attributes['data-eq-zone-name'] = node.name;
  if (node.enabled === false) child.attributes['data-eq-zone-item-off'] = '1';
  // The keyboard carries an item from its focus: one that takes none of its own becomes a Tab stop (the C# twin decides
  // by the same tags).
  else if (child.attributes['tabindex'] === undefined && !FOCUSABLE_TAGS.has(child.tag))
    child.attributes['tabindex'] = '0';
  installDropZoneController();
  return child;
}

/**
 * One item a pointer picks up (#1535, C# twin: LowerSortableItem): its child marked with the item's id,
 * and a target for the pointer, which `none` from a transparent row above would otherwise take away.
 */
export function lowerSortableItem(
  node: SortableItemNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  replaceAtomicDeclaration(child, 'pointer-events', 'auto');
  child.attributes['data-eq-sort-item'] = node.id;
  // The name the keyboard's steps say, when the item has one of its own (#1538; C# twin: LowerSortableItem).
  if (node.name) child.attributes['data-eq-sort-name'] = node.name;
  // The item's depth in a list whose items have depths (#1594); 0, the top, is written as nothing.
  if (node.depth !== undefined && node.depth > 0) child.attributes['data-eq-sort-depth'] = String(node.depth);
  if (node.enabled === false) child.attributes['data-eq-sort-off'] = '1';
  // The keyboard sorts an item from its focus (#1536): one that takes none of its own becomes a Tab stop
  // (the C# twin decides by the same tags).
  else if (child.attributes['tabindex'] === undefined && !FOCUSABLE_TAGS.has(child.tag))
    child.attributes['tabindex'] = '0';
  installSortableController();
  return child;
}
