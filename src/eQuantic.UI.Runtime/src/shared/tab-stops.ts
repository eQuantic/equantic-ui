/**
 * What the keyboard makes of one element, read ONE way (#2124, C# twin: `Focusables.IsTabStop`): the driver of the focus
 * manager and the modal layers read the document by it (`dom/focusables.ts`), and the lowering decides by it whether a
 * `Focus` around a subtree, or a scroll view, needs a stop of its own (`lowering/focusables.ts`). Each of them had a
 * reading of its own, and each differed from the browser and from the others.
 *
 * The cases, with what Chromium and Firefox do with each, are `tab-stops.fixture.json`: this reads it, the C# twin reads
 * it, and `tests/e2e/tests/tab-stops.spec.ts` asks the browser. A LEAF, as `dom/focusables.ts` has to be.
 */

/** `tab`: a stop of Tab. `focus`: a script or a pointer focuses it, and Tab passes over it. `none`: neither. */
export type Reach = 'tab' | 'focus' | 'none';

/** The form controls, which a `disabled` of their own or of a fieldset around them takes out of the keyboard's reach. */
export const CONTROLS: readonly string[] = ['button', 'input', 'select', 'textarea'];

/** The largest and the smallest integer the browsers read: past them an attribute holds no value. */
const LARGEST = 2147483647;
const SMALLEST = -2147483648;

/**
 * The integer an attribute's value holds by the HTML standard's rules for parsing integers: ASCII whitespace skipped, an
 * optional sign, the digits, and whatever follows them ignored (`"-1x"` is -1). Null when no digit begins it, or when it
 * is out of an integer's range, which is not what `parseInt` answers: it skips other whitespace too, and has no range.
 */
function htmlInteger(value: string): number | null {
  const digits = /^[ \t\n\f\r]*([+-]?[0-9]+)/.exec(value)?.[1];
  if (digits === undefined) return null;
  const integer = Number(digits);
  return integer > LARGEST || integer < SMALLEST ? null : integer;
}

/**
 * What the keyboard makes of an element of `tag` whose attributes `read` answers. `disabledAround` says it stands in a
 * disabled fieldset, which disables the controls in it and nothing else.
 */
export function reachOf(
  tag: string,
  read: (name: string) => string | null | undefined,
  disabledAround = false,
): Reach {
  const has = (name: string) => read(name) != null;
  const control = CONTROLS.includes(tag);
  if (control && (disabledAround || has('disabled'))) return 'none';
  if (tag === 'input' && read('type')?.toLowerCase() === 'hidden') return 'none';
  // A tabindex that holds no value is no tabindex: the element is what it is without one.
  const index = htmlInteger(read('tabindex') ?? '');
  if (index !== null) return index < 0 ? 'focus' : 'tab';
  const editable = read('contenteditable')?.toLowerCase();
  if (editable === '' || editable === 'true' || editable === 'plaintext-only') return 'tab';
  switch (tag) {
    case 'a':
    case 'area':
      return has('href') ? 'tab' : 'none';
    case 'audio':
    case 'video':
      return has('controls') ? 'tab' : 'none';
    case 'iframe':
    case 'summary':
      return 'tab';
    default:
      return control ? 'tab' : 'none';
  }
}
