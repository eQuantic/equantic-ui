/**
 * A pointer event in a canvas's own coordinates — the C# `CanvasPointer` twin.
 *
 * Its own module, and that is the point: `vocabulary` imports `lowering`, so `lowering` must never
 * import `vocabulary` (a cycle that has bitten this runtime twice). The class both of them need
 * therefore lives in a LEAF neither of them owns.
 */
import { valueTwins } from './value-twins';

export class CanvasPointer {
  readonly x: number;
  readonly y: number;
  readonly pressed: boolean;
  readonly modifiers: number;

  // The trailing config is eqc's object-initializer protocol, and every vocabulary twin accepts it
  // (a guard spec says so): the C# record struct has only positional members today, but a twin that
  // silently dropped a config would fail the day one is added, in the browser rather than the build.
  // X and Y are floats in C#, and the runtime builds this from `clientX - left`, a double: they
  // are stored as singles, so what C# code reads is what .NET would hold.
  constructor(x: number, y: number, pressed: boolean, modifiers = 0) {
    this.x = Math.fround(x);
    this.y = Math.fround(y);
    this.pressed = pressed;
    this.modifiers = modifiers;
  }

  /** Radians clockwise from three o'clock — the convention `fillAnnularSector` uses, so a
   * sunburst's hit test is a comparison rather than a conversion. */
  angleFrom(centerX: number, centerY: number): number {
    // `MathF.Atan2(Y - centerY, X - centerX)`: each difference is a float, and so is the answer.
    return Math.fround(Math.atan2(Math.fround(this.y - centerY), Math.fround(this.x - centerX)));
  }

  /** The other half of a polar hit test. */
  distanceFrom(centerX: number, centerY: number): number {
    // `MathF.Sqrt((dx * dx) + (dy * dy))` on floats: every step is a single.
    const dx = Math.fround(this.x - centerX);
    const dy = Math.fround(this.y - centerY);
    return Math.fround(Math.sqrt(Math.fround(Math.fround(dx * dx) + Math.fround(dy * dy))));
  }

  /** C# `default(CanvasPointer)`. */
  static $zero(): CanvasPointer {
    return new CanvasPointer(0, 0, false);
  }
}

/** The twins of the vocabulary's records and structs: each hashes by its members, as `equals`
 * compares it (`ValueTwinHashTests` holds this list to the C#). */
valueTwins({ CanvasPointer });
