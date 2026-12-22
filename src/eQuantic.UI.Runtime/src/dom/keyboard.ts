/**
 * What the browser says of the keyboard: which tradition its user lives in, and the key a press stands on when a
 * modifier changed the character it types.
 */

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

/** The punctuation keys `keyCode` numbers, which no arithmetic reaches. */
const PUNCTUATION: Record<number, string> = {
  186: ';',
  187: '=',
  188: ',',
  189: '-',
  190: '.',
  191: '/',
  192: '`',
  219: '[',
  220: '\\',
  221: ']',
  222: "'",
};

/** Whether what a press types goes into the text of the element it is for. */
function typesInto(target: EventTarget | null): boolean {
  if (typeof HTMLElement === 'undefined' || !(target instanceof HTMLElement)) return false;
  return target.isContentEditable || target.tagName === 'INPUT' || target.tagName === 'TEXTAREA';
}

/**
 * The key a press stands on with no modifier held, where Option changed the character it types: ⌥⌘C types `ç` on a US
 * keyboard, and it is C. Null for every other press, whose `key` already names it. A chord answers to the character
 * typed first and to this one after it, since Option is also how a layout reaches a key: `[` is ⌥5 on a German Mac.
 *
 * It is read from `keyCode`, which the three engines take from the layout for a letter, as CodeMirror and Flutter's web
 * engine read it. `code` names the place on a US keyboard, so it calls the A of an AZERTY keyboard Q. A punctuation key
 * is numbered by its place, as `code` is.
 *
 * On an Apple keyboard alone: Windows reports AltGr as Ctrl and Alt, and AltGr+C types `ć` in Polish. And never for
 * Option alone while a field takes the text, where the press IS the character it types.
 */
export function unmodifiedKey(event: KeyboardEvent): string | null {
  if (!event.altKey || keyboardConvention() !== 'apple') return null;
  if (!event.metaKey && !event.ctrlKey && typesInto(event.target)) return null;
  const code = event.keyCode;
  const key =
    (code >= 65 && code <= 90) || (code >= 48 && code <= 57)
      ? String.fromCharCode(code).toLowerCase()
      : PUNCTUATION[code];
  return key === undefined || key === event.key?.toLowerCase() ? null : key;
}
