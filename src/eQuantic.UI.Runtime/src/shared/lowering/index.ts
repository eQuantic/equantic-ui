/**
 * Client-side lowering of the shared abstract vocabulary to `HtmlNode` — the EXACT mirror of the C#
 * `WebRealizer` (SSR path). Hydration correctness depends on the two producing identical DOM, so
 * every rule here is normative and cross-pinned by tests on both sides:
 * - colors lower as `light-dark(#light, #dark)` straight from tokens (mode-free DOM);
 * - Box → div with `box-sizing: border-box` (Photon's inside border = the CSS parity contract);
 * - Row/Column → flex with the spec alignment defaults; Flexible → `flex: n s basis` + `min-size: 0`;
 * - Text → role-classed span with single-line ellipsis; Pressable → neutralized <button>;
 * - styles lower to ATOMIC CLASSES (style-atomizer.ts twin of the C# StyleAtomizer): identical
 *   declarations hash to identical class names on both sides, so hydration compares one sorted
 *   class string per element; only custom-property tails stay inline.
 *
 * The folder: `walk.ts` is the walk, `registry.ts` what a node kind's lowering is and where the walk finds it,
 * `strategies.ts` the table with an entry for every kind, `styles.ts` the style assembly the families share, and the
 * families themselves hold the lowering of each kind. Every `./lowering` import of the runtime names this module.
 */

// Leaf helpers — see css-values for why they are not defined here.
export { num, tokenValue } from '../css-values';
export { gradientId, gradientText } from '../tile-artwork';
export { px } from './styles';
export type { LoweringContext } from './registry';
export { lowerVisualNode, relowerBuilt, renderContainedFailure } from './walk';

// The table that holds every kind's strategy: importing it fills the registry the walk reads.
import './strategies';
