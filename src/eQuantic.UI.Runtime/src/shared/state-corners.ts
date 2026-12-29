/**
 * The radii a box writes when a state of it changes its corners (C# `StateCorners`, #2569): each look's held to half the
 * shorter side the box can have while that look is in force, so the browser interpolates the corners as they are drawn.
 * CSS has no unit for half this box's side that interpolates against a length, so a corner written 999 gliding to 8 is
 * still drawn full half way. A box that states neither side, or whose states name no corner, writes its radii as they are.
 * Photon holds each look to the rectangle it draws. A module under the lowering, as the collapsed look is: the families
 * and it import this one.
 */

import type { BoxStyleValue, CornerRadiiValue, StyleDiffValue } from './nodes';
import { CornerRadii } from './value-types';

export class StateCorners {
  private readonly holds: boolean;

  constructor(private readonly style: BoxStyleValue) {
    const fixed = style.width?.kind === 'fixed' || style.height?.kind === 'fixed';
    this.holds =
      fixed &&
      [style.scrolled, style.populated, style.hover, style.focus, style.pressed, style.collapsed].some((diff) => diff?.cornerRadius != null);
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
    for (const under of [this.style.scrolled, this.style.populated, this.style.hover, this.style.focus, this.style.pressed]) {
      if (under === diff) return false;
      if (under?.cornerRadius != null) return true;
    }
    return false;
  }

  /**
   * `corners` held to half the shorter side of the longest the box can be while the look of `diff` is in force, the
   * resting one's for null: CSS draws a radius no larger than half the side it has at that moment, so a radius held too
   * long is still drawn right, and one held too short, to the resting side while another state sizes the box, is not.
   */
  private held(corners: CornerRadiiValue, diff: StyleDiffValue | null): CornerRadiiValue {
    const { width, height } = this.style;
    const across = this.longest(diff, width?.kind === 'fixed' ? width.value : Infinity, (state) => state.width);
    const down = this.longest(diff, height?.kind === 'fixed' ? height.value : Infinity, (state) => state.height);
    const half = Math.min(across, down) / 2;
    return new CornerRadii(
      Math.min(corners.topLeft, half),
      Math.min(corners.topRight, half),
      Math.min(corners.bottomRight, half),
      Math.min(corners.bottomLeft, half),
    );
  }

  /**
   * The longest the box can be on one axis while `look` is in force: its own side there, or the resting one and what a
   * state under it in the cascade lays, and what a state over it lays, which wins where the two are in force together.
   * A collapsed look is under every state.
   */
  private longest(look: StyleDiffValue | null, rest: number, side: (state: StyleDiffValue) => number | null | undefined): number {
    if (look === null) return rest;
    const own = side(look);
    let longest = own ?? rest;
    let over = false;
    for (const state of [this.style.scrolled, this.style.populated, this.style.hover, this.style.focus, this.style.pressed]) {
      if (state === look) over = true;
      else if (state && (over || own == null)) longest = Math.max(longest, side(state) ?? 0);
    }
    return longest;
  }
}

const sameCorners = (a: CornerRadiiValue, b: CornerRadiiValue): boolean =>
  a.topLeft === b.topLeft && a.topRight === b.topRight && a.bottomRight === b.bottomRight && a.bottomLeft === b.bottomLeft;
