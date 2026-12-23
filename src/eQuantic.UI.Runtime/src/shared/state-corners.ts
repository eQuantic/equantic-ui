/**
 * The radii a box writes when a state of it changes its corners (C# `StateCorners`, #2569): each look's held to half the
 * shorter side that look states, so the browser interpolates the corners as they are drawn. CSS has no unit for half this
 * box's side that interpolates against a length, so a corner written 999 gliding to 8 is still drawn full half way. A box
 * that states neither side, or whose states name no corner, writes its radii as they are. Photon holds each look the same
 * way. A module under the lowering, as the collapsed look is: the families and it import this one.
 */

import type { BoxStyleValue, CornerRadiiValue, StyleDiffValue } from './nodes';
import { CornerRadii } from './value-types';

export class StateCorners {
  private readonly holds: boolean;

  constructor(private readonly style: BoxStyleValue) {
    const fixed = style.width?.kind === 'fixed' || style.height?.kind === 'fixed';
    this.holds =
      fixed &&
      [style.scrolled, style.hover, style.focus, style.pressed, style.collapsed].some((diff) => diff?.cornerRadius != null);
  }

  /** The radii the box writes at rest, or undefined where it states none. */
  get resting(): CornerRadiiValue | undefined {
    const corners = this.style.cornerRadius;
    return corners && this.holds ? this.held(corners, null) : corners;
  }

  /** The radii `diff` writes, or null where it writes none. */
  of(diff: StyleDiffValue): CornerRadiiValue | null {
    if (diff.cornerRadius != null) return this.holds ? this.held(diff.cornerRadius, diff) : diff.cornerRadius;
    // A state that changes only the size draws the box's own corners at that size, unless a state under it states
    // corners, which then stand.
    if (!this.holds || (diff.width == null && diff.height == null) || this.cornersStatedUnder(diff)) return null;
    const own = this.style.cornerRadius ?? new CornerRadii();
    const corners = this.held(own, diff);
    return sameCorners(corners, this.resting ?? new CornerRadii()) ? null : corners;
  }

  /** Whether a state under `diff` in the cascade names corners: the header's scroll, the hover, the focus and the press. */
  private cornersStatedUnder(diff: StyleDiffValue): boolean {
    for (const under of [this.style.scrolled, this.style.hover, this.style.focus, this.style.pressed]) {
      if (under === diff) return false;
      if (under?.cornerRadius != null) return true;
    }
    return false;
  }

  /** `corners` held to half the shorter side of the look `diff` makes of the box, the resting one for null. */
  private held(corners: CornerRadiiValue, diff: StyleDiffValue | null): CornerRadiiValue {
    const { width, height } = this.style;
    const across = diff?.width ?? (width?.kind === 'fixed' ? width.value : Infinity);
    const down = diff?.height ?? (height?.kind === 'fixed' ? height.value : Infinity);
    const half = Math.min(across, down) / 2;
    return new CornerRadii(
      Math.min(corners.topLeft, half),
      Math.min(corners.topRight, half),
      Math.min(corners.bottomRight, half),
      Math.min(corners.bottomLeft, half),
    );
  }
}

const sameCorners = (a: CornerRadiiValue, b: CornerRadiiValue): boolean =>
  a.topLeft === b.topLeft && a.topRight === b.topRight && a.bottomRight === b.bottomRight && a.bottomLeft === b.bottomLeft;
