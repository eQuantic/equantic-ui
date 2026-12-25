/**
 * Whether a word may be broken to fit the room its container has (#2930), said by the declarations that settle it and
 * written in their own atomic rules. The C# twin, `WordRoom`, says why, and the ownership fixture pins both.
 */
const SHARES_A_LINE = /^(flex-direction:row|grid-template-columns:(auto .*|.* auto( .*)?))$/;
const SETTLES_ITS_WIDTH = /^(min-width:0|position:(absolute|fixed)|width:[0-9.]+px)$/;

/** What the rule of `declaration` says after it, or nothing. */
export function wordRoomAfter(declaration: string): string {
  if (SHARES_A_LINE.test(declaration)) return ';:where(&>:not(:only-child)){--eq-wrap:break-word}';
  if (declaration === 'flex-wrap:wrap') return ';&>:where(*){--eq-wrap:anywhere}';
  return SETTLES_ITS_WIDTH.test(declaration) ? ';--eq-wrap:anywhere' : '';
}
