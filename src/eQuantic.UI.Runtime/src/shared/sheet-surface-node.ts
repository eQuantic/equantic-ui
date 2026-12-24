/**
 * The node class of sheetSurface, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import type { ColorTokenValue } from './nodes';
import { type EqConfig, type VisualChild } from './vocabulary';
import { OfferingSurface } from './offering-surface';
import './lowering/sheet-surface';

/**
 * Mirror of the C# `SheetSurface`: the grid its child draws, plus Excel's keyboard, pointer and
 * clipboard, every one of which goes to the model (the C# `ISheetSurfaceModel`), the engine both
 * targets share. The child draws the band, the ring and the draft, so the node adds no pixels.
 */
export class SheetSurface extends OfferingSurface {
  readonly nodeKind = 'sheetSurface';
  child: VisualChild;
  model: unknown;
  onChanged: (() => void) | null = null;
  label: string | null = null;
  /** What the grid says now, published as a polite announcement (C# `SheetSurface.Announcement`). */
  announcement = '';
  /** The caret's ink, or null for the theme's text colour (C# `CaretColor`). */
  caretColor: ColorTokenValue | null = null;

  constructor(child: VisualChild, model: unknown, config?: EqConfig) {
    super();
    this.child = child;
    this.model = model;
    if (config) Object.assign(this, config);
  }
}
