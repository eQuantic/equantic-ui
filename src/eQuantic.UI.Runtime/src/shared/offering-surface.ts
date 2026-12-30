/**
 * What a surface draws and edits, what it offers and explains over it, and the ink of its caret: the members the C# `CodeSurface` and
 * `SheetSurface` give one meaning (#989): the node classes of both extend it, and one lowering draws them (`lowering/offers.ts`).
 */
import type { ColorTokenValue } from './nodes';
import { Point, type SurfaceRoom } from './value-types';
import { type VisualChild, VisualNode } from './vocabulary';

export abstract class OfferingSurface extends VisualNode {
  child: VisualChild;
  model: unknown;
  onChanged: (() => void) | null = null;
  label: string | null = null;
  /** What the surface offers at its caret (C# `Options`), over what it draws, at `optionsOrigin`. */
  options: VisualChild | null = null;
  /** Where the options stand, in the surface's coordinates. */
  optionsOrigin: Point = Point.zero;
  /** The option row the keyboard is on, in tree order over the options' option rows, or -1. */
  highlightedOption = -1;
  /** What the surface explains (C# `Notes`): each at its start and top, in the surface's coordinates, over what it
   * draws and its carets, taking the pointer. */
  notes: VisualChild[] = [];
  /** Told the room the surface has for its list and its notes (C# `OnRoomChanged`). */
  onRoomChanged: ((room: SurfaceRoom) => void) | null = null;
  /** The caret's ink, or null for the theme's text colour (C# `CaretColor`). */
  caretColor: ColorTokenValue | null = null;

  constructor(child: VisualChild, model: unknown) {
    super();
    this.child = child;
    this.model = model;
  }
}
