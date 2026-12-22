/**
 * The node class of codeSurface, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import { type EqConfig, type VisualChild } from './vocabulary';
import { OfferingSurface } from './offering-surface';
import { EdgeInsets } from './value-types';
import './lowering/code-surface';

/**
 * Mirror of the C# `CodeSurface` — an editable code surface: the child draws the lines, this adds the
 * carets, the selection and a keyboard. It carries the MODEL, not a copy of its state, because the
 * model is the one thing that has to outlive the rebuild each keystroke causes.
 */
export class CodeSurface extends OfferingSurface {
  readonly nodeKind = 'codeSurface';
  child: VisualChild;
  model: unknown;
  onChanged: (() => void) | null = null;
  label: string | null = null;
  /** Why the text is invalid, or how to fill it (C# `CodeSurface.Description`). */
  description: string | null = null;
  /** What the surface holds fails validation (C# `CodeSurface.Invalid`). */
  invalid = false;
  autofocus = false;
  /** The room kept around the caret when it is brought into view (C# `CodeSurface.ScrollPadding`). */
  scrollPadding: EdgeInsets = new EdgeInsets();

  constructor(child: VisualChild, model: unknown, config?: EqConfig) {
    super();
    this.child = child;
    this.model = model;
    if (config) Object.assign(this, config);
  }
}
