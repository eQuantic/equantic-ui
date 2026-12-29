/**
 * The four sides of a border (#712), written once for the two C# records that hold them: `Border`, whose sides are drawn,
 * and `ThemeBorder`, whose sides a theme states. Each says what a side of its own is.
 */

import { invalidArgument } from '../utils/guards';
import type { Settled } from '../utils/initializer';
import type { BorderAlignValue, BorderLineValue } from './enums.generated';

/** What a side of either answers. */
export interface Side {
  readonly width: number;
  readonly color: { equals(other: unknown): boolean };
  readonly line: BorderLineValue;
  readonly isNone: boolean;
  equals(other: unknown): boolean;
}

/** C#'s record equality of a side: a side of the same kind, with the same width, line and colour. */
export function sameSide(side: Side, other: unknown): boolean {
  if (other === null || typeof other !== 'object' || Object.getPrototypeOf(other) !== Object.getPrototypeOf(side)) return false;
  const that = other as Side;
  return that.width === side.width && that.line === side.line && that.color.equals(side.color);
}

/** What a border names as its side, built as C#'s: a width, a colour and a line, or nothing for none. */
export type SideType<S extends Side, C> = new (width?: number, color?: C, line?: BorderLineValue) => S;

/** Four sides, start, top, end and bottom, where they sit against the box's edge and whether they are drawn over it. */
export abstract class FourSides<S extends Side, C> implements Settled {
  readonly start: S;
  readonly top: S;
  readonly end: S;
  readonly bottom: S;
  /** C# `Align`, set by an initializer or a `with`: anything but `inside` asks for four sides alike. */
  readonly align: BorderAlignValue = 'inside';
  /** C# `Overlay`, set by an initializer or a `with`: asks for four sides alike. */
  readonly overlay: boolean = false;

  /** C#'s constructors: `(width, color, line?)` for four sides alike, `(start, top, end, bottom)` for four of their own,
   * and none for C#'s `default`, which draws nothing. The class built says what its side is, in `$side`. */
  constructor(first?: number | S, second?: C | S, third?: BorderLineValue | S, fourth?: S) {
    const side = (new.target as unknown as { readonly $side: SideType<S, C> }).$side;
    if (typeof first === 'number') {
      this.start = this.top = this.end = this.bottom = new side(first, second as C, third as BorderLineValue | undefined);
    } else {
      this.start = first ?? new side();
      this.top = (second as S | undefined) ?? new side();
      this.end = (third as S | undefined) ?? new side();
      this.bottom = fourth ?? new side();
    }
  }

  /** What the `Align` and `Overlay` init accessors refuse. */
  $settle(): void {
    if (this.align !== 'inside' && !this.isUniform) {
      throw invalidArgument(
        "A border centred on its box's edge or outside it has four sides alike: state one width, colour and line.",
        'Align',
      );
    }
    if (this.overlay && !this.isUniform) {
      throw invalidArgument('A border drawn over its box has four sides alike: state one width, colour and line.', 'Overlay');
    }
  }

  /** Whether the four sides are alike. */
  get isUniform(): boolean {
    return this.top.equals(this.start) && this.end.equals(this.start) && this.bottom.equals(this.start);
  }

  /** Whether no side has a width. */
  get isNone(): boolean {
    return this.start.isNone && this.top.isNone && this.end.isNone && this.bottom.isNone;
  }

  /** `build`'s border of each side as `map` answers it, where it sits and whether it is over the box unchanged. */
  protected mapped<T, B extends object>(build: new (start: T, top: T, end: T, bottom: T) => B, map: (side: S) => T): B {
    return Object.assign(new build(map(this.start), map(this.top), map(this.end), map(this.bottom)), {
      align: this.align,
      overlay: this.overlay,
    });
  }

  /** C#'s record equality. */
  equals(other: unknown): boolean {
    if (other === null || typeof other !== 'object' || Object.getPrototypeOf(other) !== Object.getPrototypeOf(this)) return false;
    const that = other as FourSides<S, C>;
    return (
      that.align === this.align &&
      that.overlay === this.overlay &&
      that.start.equals(this.start) &&
      that.top.equals(this.top) &&
      that.end.equals(this.end) &&
      that.bottom.equals(this.bottom)
    );
  }
}
