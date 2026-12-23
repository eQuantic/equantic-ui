/**
 * What an element inherits from the sections it stands in, for the element that is drawn outside them: the copy of a
 * carried item (`carry.ts`) and a layer that plays its exit (`reconciler.ts`), both laid under the document's body.
 */

import { FONT_FAMILY_VARIABLE, FONT_MONO_VARIABLE } from '../shared/face-stacks';
import { SPACE_STEPS, spaceVariable } from '../shared/space-steps';
import { readsRightToLeft } from './reading-direction';

/** The variables a section declares on an element above and its subtree reads where it uses them: the faces (#2300),
 * which the mono text and the named faces inside read, and the rungs of its spacing (#2448). */
const VARIABLES = [FONT_FAMILY_VARIABLE, FONT_MONO_VARIABLE, ...SPACE_STEPS.map(spaceVariable)];

/**
 * Writes on `moved` what `place` inherits where it stands: the font, the ink and the variables of its sections, and the
 * direction twice. The `dir` attribute is the one the token sheet's `--eq-inline` follows, so a glyph turned by the
 * direction and a shift across stay as they were, and it says what the SDK reads (`readsRightToLeft`). The style is the
 * browser's own answer, which is another one where markup an app wrote by hand says `dir="auto"`. `moved` is `place`
 * itself or a copy of it, and is asked before either leaves.
 */
export function keepSectionValues(place: HTMLElement, moved: HTMLElement): void {
  const inherited = getComputedStyle(place);
  const variables = VARIABLES.map((name) => [name, inherited.getPropertyValue(name).trim()] as const);
  const { font, color, direction } = inherited;
  Object.assign(moved.style, { font, color, direction });
  moved.setAttribute('dir', readsRightToLeft(place) ? 'rtl' : 'ltr');
  for (const [name, value] of variables) if (value) moved.style.setProperty(name, value);
}
