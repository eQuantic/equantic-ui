/**
 * What a code surface and a sheet surface share: the text door a reader hears the surface through, its input method, its
 * caret and its marks (C# twin: `WebLoweringVisitor.Text.cs`).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { ClipboardRefused, CodeSurfaceClipboard, browserPastesOn } from '../code-surface-clipboard';
import { modifiersOf } from '../css-values';
import type { TextReadingLike } from '../nodes';
import type { KeyboardConventionValue } from '../enums.generated';
import { TAKES_KEY_FIRST } from '../../dom/shortcuts';
import { px } from './styles';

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
export function openTextDoor(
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
 * Only the latest render's reading reaches the door: a render within the 48 ms of the one before it (the
 * next keystroke, a held arrow) makes the earlier render's frames and timeout skip themselves, by a count
 * kept per model and door.
 * </p>
 * <p>
 * Not under a finger: a phone's keyboard reads the text around its caret and composes, corrects and
 * replaces words in it, and the door hands the model what is typed, never which range a correction meant
 * to replace, so a door holding the text would have the keyboard rewrite words it had already written
 * (#1333). There the door holds nothing, as it always did.
 * </p>
 */
export function readAfterRender(attribute: string, id: string, model: object, reading: TextReadingLike): void {
  if (typeof document === 'undefined') return;
  // Counted by the door as well as the model: an adaptive layout mounts every arm, and two doors of one model
  // each hold the latest render's reading of their own.
  const door = `${attribute}=${id}`;
  const generations = readings.get(model) ?? readings.set(model, new Map()).get(model)!;
  const generation = (generations.get(door) ?? 0) + 1;
  generations.set(door, generation);
  const read = () => {
    // A later render of this model has its own reading on the way: this one is stale, and writing it
    // would put the text and the caret back for a reader to hear (#2216).
    if (generations.get(door) !== generation) return;
    if (typeof document === 'undefined') return;
    const textarea = document.querySelector<HTMLTextAreaElement>(`[${attribute}="${id}"] textarea.eq-code-input`);
    if (!textarea || compositionOf(model).open) return;
    if (underAFinger()) {
      if (textarea.value !== '') textarea.value = '';
      return;
    }
    if (textarea.value !== reading.text) textarea.value = reading.text;
    const start = Math.min(reading.anchor, reading.focus);
    const end = Math.max(reading.anchor, reading.focus);
    const direction = reading.focus < reading.anchor ? 'backward' : 'forward';
    if (textarea.selectionStart !== start || textarea.selectionEnd !== end || textarea.selectionDirection !== direction) {
      textarea.setSelectionRange(start, end, direction);
    }
  };
  if (typeof requestAnimationFrame === 'function') requestAnimationFrame(() => requestAnimationFrame(read));
  if (typeof setTimeout === 'function') setTimeout(read, 48);
}

/** The latest render's number of each text door of a MODEL, which only that render's reading may write (see readAfterRender). */
const readings = new WeakMap<object, Map<string, number>>();

/** Whether the page's primary pointer is a finger, whose keyboard composes in the text around its caret. */
function underAFinger(): boolean {
  return typeof window !== 'undefined' && typeof window.matchMedia === 'function'
    && window.matchMedia('(pointer: coarse)').matches;
}

/** The focus request each code surface's MODEL was last given the keyboard for (see lowerCodeSurface). */
export const focusedVersions = new WeakMap<object, number>();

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
export function keyboardConvention(): 'apple' | 'standard' {
  if (typeof navigator === 'undefined') return 'standard';
  const platform =
    (navigator as Navigator & { userAgentData?: { platform?: string } }).userAgentData?.platform ??
    navigator.platform ??
    '';
  return /mac|iphone|ipad|ipod/i.test(platform) ? 'apple' : 'standard';
}

/** The modifier that makes a deletion take a word: ⌥ on Apple, Ctrl (Command there) elsewhere. */
function wordModifier(convention: 'apple' | 'standard'): number {
  return convention === 'apple' ? 2 : 4;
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
export function focusSurface(id: string, attribute = 'data-eq-code'): void {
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
export function mark(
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
 * A key's modifiers as a text door reads them: ⌘ is Command and ⌃ is Control on a Mac, as the macOS shell
 * reports them, because a Mac gives the two different chords (Excel for Mac's ⌃; types the date and ⌘; the
 * time, ⌃G goes to a cell, the code editor's ⌃J joins lines); everywhere else Ctrl is Command, the
 * browser's idiom. The formula bar and the name box are code surfaces, so the sheet's chords read alike
 * in the grid and in them.
 */
export function doorModifiers(
  event: { shiftKey: boolean; altKey: boolean; metaKey: boolean; ctrlKey: boolean },
  convention: KeyboardConventionValue,
): number {
  if (convention !== 'apple') return modifiersOf(event);
  return (event.shiftKey ? 1 : 0) | (event.altKey ? 2 : 0) | (event.metaKey ? 4 : 0) | (event.ctrlKey ? 8 : 0);
}
