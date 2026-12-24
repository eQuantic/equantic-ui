/**
 * What a surface offers and explains over what it draws, the members the C# `CodeSurface` and `SheetSurface`
 * give one meaning (#989): the node classes of both extend it, and one lowering draws them (`lowering/offers.ts`).
 */
import { Point, type SurfaceRoom } from './value-types';
import { type EqConfig, type VisualChild, VisualNode } from './vocabulary';

/** What such a surface is given at construction, the one callback that takes an argument typed. */
export type SurfaceConfig = EqConfig & { onRoomChanged?: ((room: SurfaceRoom) => void) | null };

export abstract class OfferingSurface extends VisualNode {
  /** What the surface offers at its caret (C# `Options`), over what it draws, at `optionsOrigin`. */
  options: VisualChild | null = null;
  /** Where the options stand, in the surface's coordinates. */
  optionsOrigin: Point = Point.zero;
  /** The option row the keyboard is on, in tree order over the options' option rows, or -1. */
  highlightedOption = -1;
  /** What the surface explains (C# `Notes`): each at its start and top, in the surface's coordinates, over what it
   * draws and its carets, taking the pointer. */
  notes: VisualChild[] = [];
  /** Told the room the surface has for the two above (C# `OnRoomChanged`). */
  onRoomChanged: ((room: SurfaceRoom) => void) | null = null;
}
