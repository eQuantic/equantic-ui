/**
 * C# `StyleDiff.RequireStatedSize` (#2569), in a module of its own so the lowering asks it without reaching into the
 * vocabulary, which imports the lowering.
 */

import { exception } from '../utils/exceptions';
import type { BoxStyleValue, StyleDiffValue } from './nodes';

/**
 * Refuses a box whose state sets a size while the box does not state both of its own sides as numbers, and answers whether
 * a state of the box states one.
 */
export function requireStatedSize(style: BoxStyleValue): boolean {
  const member = sizeMember(style.hover) ?? sizeMember(style.focus) ?? sizeMember(style.pressed) ?? sizeMember(style.scrolled)
    ?? sizeMember(style.populated);
  if (member === null) return false;
  if (style.width?.kind === 'fixed' && style.height?.kind === 'fixed') return true;
  throw exception(
    'System.InvalidOperationException',
    `A state sets ${member} on a box that does not state both its Width and its Height as numbers: state both, ` +
      "since a state's size replaces the box's own and nothing around the box may move.",
  );
}

/** C# `StyleDiff.SizeMember`: the member a diff's size is named by in the refusal. */
function sizeMember(diff: StyleDiffValue | null | undefined): 'Width' | 'Height' | null {
  if (diff?.width != null) return 'Width';
  return diff?.height != null ? 'Height' : null;
}
