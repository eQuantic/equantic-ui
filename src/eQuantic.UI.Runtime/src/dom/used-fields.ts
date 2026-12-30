/**
 * What a person did with a field of the served page before the page was live (#2874). The browser draws a field as soon as its
 * markup arrives, and the page's module comes when the network brings it, so what is typed, ticked or picked in between is said to
 * nobody. Hydration leaves it in the field, or hands it to the one it draws there, and once the page is mounted each such field
 * says so itself, with the events the browser sent when nothing listened.
 */

import { keepTheCaret } from './caret';
import type { HydrationResult } from './reconciler';

/**
 * The attributes of `field` a person changed, which are theirs: its live state stands apart from what its markup alone shows,
 * which is not always what it says, since a range with no value stands at its middle and a list with none picked shows its first.
 * Empty for a field nobody used, and for what is no field.
 */
export function usedByThePerson(field: Element): string[] {
  // A browser answers the lines of a textarea with one character between them, whatever its text has there.
  if (field instanceof HTMLTextAreaElement)
    return field.value === field.defaultValue.replace(/\r\n?/g, '\n') ? [] : ['value'];
  if (field instanceof HTMLSelectElement) {
    const { options } = asServed(field);
    return [...field.options].some((option, at) => option.selected !== options[at].selected)
      ? ['value']
      : [];
  }
  if (!(field instanceof HTMLInputElement)) return [];
  const used: string[] = [];
  if (field.value !== field.defaultValue && field.value !== asServed(field).value)
    used.push('value');
  if (field.checked !== field.defaultChecked) used.push('checked');
  return used;
}

/** `field` as its markup alone makes it, whatever a person did with it since. */
function asServed<T extends Element>(field: T): T {
  const markup = document.createElement('template');
  markup.innerHTML = field.outerHTML;
  return markup.content.firstElementChild as T;
}

/**
 * Draws the client's part where the server's `served` stands, with `draw`, and hands each field of it what the person did with
 * the one it replaces: the value, the ticks, the picks, and the focus with its caret, so who is typing goes on. Answers the
 * fields that took something, in the order of the document. The two parts may differ, so a field is known by what names it, and
 * one that is not told apart from the others takes nothing: words in a field they were not written in are worse than words
 * written again.
 */
export function drawOver(served: Element, draw: () => Element): Element[] {
  const { activeElement } = document;
  const before = fieldsByName(served);
  const after = fieldsByName(draw());
  const used: Element[] = [];
  for (const [name, fields] of before) {
    const drawn = after.get(name);
    if (drawn?.length !== fields.length) continue;
    fields.forEach((from, at) => {
      const to = drawn[at];
      if (usedByThePerson(from).length > 0 && handOver(from, to)) used.push(to);
      if (from !== activeElement) return;
      to.focus({ preventScroll: true });
      keepTheCaret(from, to);
    });
  }
  return used.sort((one, other) =>
    one.compareDocumentPosition(other) & Node.DOCUMENT_POSITION_FOLLOWING ? -1 : 1,
  );
}

type Field = HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement;

const FIELD = 'input, textarea, select';
const BOX = /^(checkbox|radio)$/;
/** The types a browser says `change` of only as the focus leaves: the others said it at each step of a range or a date. */
const TYPED_IN = /^(text|textarea|search|tel|url|email|password|number)$/;
const NAMES = ['id', 'name', 'type', 'aria-label', 'aria-labelledby', 'placeholder'];

function fieldsByName(part: Element): Map<string, Field[]> {
  const fields = new Map<string, Field[]>();
  const found = part.matches(FIELD) ? [part as Field] : part.querySelectorAll<Field>(FIELD);
  for (const field of found) {
    // The boxes and the radios of a group share a name, and each is the one of its value.
    const own = BOX.test(field.type) ? field.getAttribute('value') : null;
    const name = [field.tagName, ...NAMES.map((said) => field.getAttribute(said)), own].join('\n');
    fields.set(name, [...(fields.get(name) ?? []), field]);
  }
  return fields;
}

/** Gives `to` what a person did with `from`, and answers whether it took it: a list without an option that was picked does not. */
function handOver(from: Field, to: Field): boolean {
  if (from instanceof HTMLSelectElement) {
    const options = [...(to as HTMLSelectElement).options];
    // Two options of one value are told apart by where they stand.
    const picked = [...from.selectedOptions].map(({ index, value }) =>
      options[index]?.value === value
        ? options[index]
        : options.find((option) => option.value === value),
    );
    if (picked.includes(undefined)) return false;
    for (const option of options) option.selected = picked.includes(option);
  } else if (from instanceof HTMLInputElement && from.type === 'file') {
    (to as HTMLInputElement).files = from.files;
  } else if (from instanceof HTMLInputElement && BOX.test(from.type)) {
    (to as HTMLInputElement).checked = from.checked;
  } else {
    to.value = from.value;
  }
  return true;
}

/**
 * Says to the page what was done with the fields `hydration` found used, in the order of the document, as the browser would
 * have: `input`, and `change` for one the person is done with, which a text field that still has the focus is not. The page
 * calls it once it is mounted, and answers what it answers.
 */
export function sayWhatWasUsed(hydration: HydrationResult): HydrationResult {
  for (const field of hydration.used as Field[]) {
    // Of a group, the browser tells the one that is picked, and not the one that no longer is.
    if (field instanceof HTMLInputElement && field.type === 'radio' && !field.checked) continue;
    field.dispatchEvent(new Event('input', { bubbles: true }));
    if (field !== document.activeElement || !TYPED_IN.test(field.type))
      field.dispatchEvent(new Event('change', { bubbles: true }));
  }
  return hydration;
}
