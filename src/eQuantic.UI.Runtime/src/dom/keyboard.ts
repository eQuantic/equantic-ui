/**
 * What the browser says of the keyboard: which tradition its user lives in, and the key a press stands on when a
 * modifier changed the character it types.
 */

import type { KeyboardConventionValue } from '../shared/enums.generated';

/**
 * Which keyboard tradition this browser's user lives in (the C# `KeyboardConvention`): Apple's on a
 * Mac, an iPad or an iPhone, the standard one everywhere else. Asked of the platform the browser
 * reports — the one fact only the host has, and the one thing a model must never guess.
 */
export function keyboardConvention(): KeyboardConventionValue {
  if (typeof navigator === 'undefined') return 'standard';
  // A browser whose user agent was overridden may name its platform as an empty text, which names none.
  const platform =
    (navigator as Navigator & { userAgentData?: { platform?: string } }).userAgentData?.platform ||
    navigator.platform ||
    '';
  return /mac|iphone|ipad|ipod/i.test(platform) ? 'apple' : 'standard';
}

/**
 * The punctuation keys of a US keyboard by `code`: the key, then what Option makes it type there, alone and with Shift.
 * The backquote is a dead key with Option.
 */
const US_PUNCTUATION: Record<string, string> = {
  Minus: '-–—',
  Equal: '=≠±',
  BracketLeft: '[“”',
  BracketRight: ']‘’',
  Backslash: '\\«»',
  Semicolon: ';…Ú',
  Quote: "'æÆ",
  Comma: ',≤¯',
  Period: '.≥˘',
  Slash: '/÷¿',
};

/** The punctuation key a press stands on, where it typed what Option types on that key of a US keyboard. */
function punctuationOf(event: KeyboardEvent): string | null {
  if (event.code === 'Backquote' && event.key === 'Dead') return '`';
  const place = US_PUNCTUATION[event.code];
  return place !== undefined && place.indexOf(event.key) > 0 ? place.charAt(0) : null;
}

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
 * A letter and a digit are read from `keyCode`, which the three engines take from the layout for a letter, and from the
 * place for a digit, so an AZERTY keyboard's A is A and its first digit is 1. `code` names the place alone, and calls that
 * A a Q.
 *
 * A punctuation key is not: the engines number it by a character two keys can share (`<` is the comma's number) or by its
 * place, so a German Ü would be the bracket. It is named where the press typed what Option types on that key of a US
 * keyboard, and nowhere else, since a chord that never answers there is better than one that answers to another key.
 *
 * On an Apple keyboard alone: Windows reports AltGr as Ctrl and Alt, and AltGr+C types `ć` in Polish. And never for
 * Option alone while a field takes the text, where the press IS the character it types.
 */
export function unmodifiedKey(event: KeyboardEvent): string | null {
  if (!event.altKey || keyboardConvention() !== 'apple') return null;
  if (!event.metaKey && !event.ctrlKey && typesInto(event.target)) return null;
  const code = event.keyCode;
  const key =
    code === 32 || (code >= 65 && code <= 90) || (code >= 48 && code <= 57)
      ? String.fromCharCode(code).toLowerCase()
      : punctuationOf(event);
  return key === event.key?.toLowerCase() ? null : key;
}
