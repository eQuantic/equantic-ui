/** What an element inherits of where it stands: whether a line asks it, whether it hugs, and whether a width in pixels holds it.
 * Each is there and empty, or not there. */
export const STANDING = ['--eq-line', '--eq-hugs', '--eq-px'] as const;

/** The class of an element out of the flow that has the whole width of what it stands in. */
export const ROOM = 'eq-room';
/** The class of one that has it to grow into, and is as wide as what it holds. */
export const CORNER = 'eq-corner';

const A_COLUMN_AS_WIDE_AS_WHAT_IT_HOLDS = /^grid-template-columns:(.* )?auto( .*)?$/;
const A_PART_OF_THE_WINDOW = /^width:([0-9.]+vw|calc\([^%]+\))$/;
const A_WIDTH_IN_PIXELS = /^width:[0-9.]+px$/;

/**
 * What the atomic rule of `declaration` says after it of whether a word in the element may be broken to fit its room (#2930),
 * or nothing. The C# twin, `WordRoom`, says why, and writes what the declarations of one text say in the file every page
 * shares. The ownership fixture pins both.
 */
export function wordRoomAfter(declaration: string): string {
  if (A_COLUMN_AS_WIDE_AS_WHAT_IT_HOLDS.test(declaration)) return ';:where(&>*):not(x y z w){--eq-hugs: ;--eq-line: }';
  if (A_PART_OF_THE_WINDOW.test(declaration)) return ';--eq-hugs:var(--eq-line)';
  return A_WIDTH_IN_PIXELS.test(declaration) ? ';&&&{--eq-hugs:initial;--eq-line:initial;--eq-px: }' : '';
}
