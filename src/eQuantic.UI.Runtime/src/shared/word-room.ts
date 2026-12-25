/**
 * Whether a word may be broken to fit the room its container has (#2930), said by the declarations that settle it and
 * written in their own atomic rules. The C# twin, `WordRoom`, says why, and the ownership fixture pins both.
 */
/** The class of an element that is a room of its own wherever it stands. */
export const ROOM = 'eq-room';

const SAID: Record<string, string> = {
  'flex-direction:row': ';:where(&>:not(:only-child)){--eq-line: ;--eq-cap:initial}',
  'flex-wrap:wrap': ';:where(&)>:not(x){--eq-line:inherit;--eq-cap:inherit}',
  'min-width:0': ';:where(&):not(x y){--eq-line:inherit;--eq-cap:100%}',
  'position:absolute': ';:where(&){--eq-line: ;--eq-cap:initial}',
  'position:fixed': ';:where(&){--eq-line: ;--eq-cap:initial}',
};
const AS_WIDE_AS_WHAT_IT_HOLDS = /^grid-template-columns:(auto .*|.* auto( .*)?)$/;
const A_WIDTH_NO_WORD_TAKES_PART_IN = /^(width:([0-9.]+(px|vw)|calc\([^%]+\))|overflow-x:auto)$/;
const A_CAP_NO_WORD_TAKES_PART_IN = /^max-width:([0-9.]+(px|vw)|calc\([^%]+\))$/;

/** What the rule of `declaration` says after it, or nothing. */
export function wordRoomAfter(declaration: string): string {
  const said = SAID[declaration];
  if (said) return said;
  if (AS_WIDE_AS_WHAT_IT_HOLDS.test(declaration)) return ';:where(&>:not(:only-child)){--eq-line: ;--eq-cap:100%}';
  if (A_WIDTH_NO_WORD_TAKES_PART_IN.test(declaration)) return ';--eq-line:initial';
  return A_CAP_NO_WORD_TAKES_PART_IN.test(declaration) ? ';--eq-cap:100%' : '';
}
