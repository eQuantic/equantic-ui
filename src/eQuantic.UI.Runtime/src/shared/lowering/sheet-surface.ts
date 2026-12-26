/**
 * The lowering of a sheet surface (C# twin: `WebLoweringVisitor.Text.cs`, `LowerSheetSurface`).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { modifiersOf, tokenValue } from '../css-values';
import { clickWithEvent } from '../../dom/reconciler';
import { speak } from '../../dom/spoken';
import { afterWrite } from '../after-write';
import { getPhotonTheme } from '../photon-context';
import type { SheetSurfaceNode } from '../nodes';
import { positionOf } from '../node-states';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { cssCursor, element, prependClass, px, sizeValue } from './styles';
import { lowerNode } from './walk';
import { textLeaf } from './text';
import { capsAt, fills } from './containers';
import { lowerOffers } from './offers';
import { focusSurface, focusedVersions, mark, openTextDoor, readAfterRender } from './text-door';

/** What the sheet at each position last said. */
const lastSaid = new WeakMap<object, string>();

/**
 * Says `words` in the sheet's status once the pass is written, when they are not what the sheet at `position` said last.
 * A sheet that has just appeared says nothing: nothing moved, and its field says where it is to a reader who reaches it.
 */
function sayAfterWrite(position: object, id: string, words: string): void {
  const before = lastSaid.get(position);
  lastSaid.set(position, words);
  if (before === undefined || before === words) return;
  afterWrite(() => {
    const region = document.querySelector<HTMLElement>(`[data-eq-sheet="${id}"] > .eq-announcement`);
    if (region) speak(region, words);
  });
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
    [],
  );
  prependClass(view, 'eq-sheet-surface');
  // The door and the carets stand at the model's physical x: left to right in every language (C# twin, #1568).
  view.attributes['dir'] = 'ltr';
  // No role of its own (#1081): the table it holds is the grid a reader walks, and the door is the field
  // that takes the sheet's keys, named as the sheet is.
  // The surface's identity across rebuilds, which a focus request finds it by after the render: its
  // position's id, kept while it lives.
  const position = positionOf(context.frame, node);
  const id = String(position.id);
  view.attributes['data-eq-sheet'] = id;

  const model = node.model;

  // THE DOOR, at the input bounds: an input method opens its window where the text will land. It comes before the grid,
  // as Photon announces the two (C# twin: LowerSheetSurface): a reader meets the field that says where the sheet is, and
  // takes its keys, before thousands of cells.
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
  if (child) view.children.push(child);
  readAfterRender('data-eq-sheet', id, model, { text: said, anchor: said.length, focus: said.length });

  // What the grid says each time it changes (C# twin: LowerSheetSurface, #1081): a visually hidden polite status, which
  // a reader speaks wherever its focus is. It is drawn empty and holds the words only while they are said (`speak`), so a
  // reader who walks the page never finds it (#1444). It stands before the carets, which come and go with an entry:
  // children are matched by position, and after them its element was the caret's for the length of an entry, so what
  // the sheet said as the entry closed went to a region only just made live.
  const announcement = element('div', {}, []);
  prependClass(announcement, 'eq-announcement');
  announcement.attributes['role'] = 'status';
  announcement.attributes['aria-live'] = 'polite';
  announcement.attributes['aria-atomic'] = 'true';
  view.children.push(announcement);
  sayAfterWrite(position, id, said);

  // The entry's carets, over everything the child drew, in the cell text's ink.
  const caretInk = tokenValue(node.caretColor ?? getPhotonTheme().textPrimary);
  for (const caret of model.carets) {
    view.children.push(mark(caret.x, caret.y, caret.width, caret.height, 'eq-code-caret', caretInk, 0));
  }

  // What the surface OFFERS and EXPLAINS while a formula is typed (C# twin: LowerSheetSurface, #989): the completion
  // list as the door's listbox and the hint of the call, over the grid, lowered as the code surface lowers its own.
  // A press on either stops there, so it never reaches the grid, whose press would commit the entry.
  lowerOffers(node, view, input, context, path, id);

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
    // The model hears that a press takes the keyboard BEFORE it moves: the field that held it blurs (the formula bar's).
    model.pressBegins();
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
 * C# twin: `WebLoweringVisitor.Text.cs`, `LowerSheetSurface`.
 */
const sheetSurfaceStrategy: LoweringStrategy<'sheetSurface'> = { lower: (node, context, horizontalAxis, path) => lowerSheetSurface(node, context, horizontalAxis, path) };

registerLowering('sheetSurface', sheetSurfaceStrategy);
