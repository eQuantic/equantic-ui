/**
 * The node class of codeSurface, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import { Point } from './value-types';
import { type EqConfig, type VisualChild, VisualNode } from './vocabulary';
import './lowering/code-surface';

/**
 * Mirror of the C# `CodeSurface` — an editable code surface: the child draws the lines, this adds the
 * carets, the selection and a keyboard. It carries the MODEL, not a copy of its state, because the
 * model is the one thing that has to outlive the rebuild each keystroke causes.
 */
export class CodeSurface extends VisualNode {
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
  /** What the surface offers at its caret (C# `CodeSurface.Options`), over the code, at `optionsOrigin`. */
  options: VisualChild | null = null;
  /** Where the options stand, in the surface's coordinates. */
  optionsOrigin: Point = Point.zero;
  /** The option row the keyboard is on, in tree order over the options' option rows, or -1. */
  highlightedOption = -1;
  /** What the surface explains over its code (C# `CodeSurface.Notes`): each at its start and top, in
   * the surface's coordinates, over the code and its carets, taking the pointer. */
  notes: readonly VisualChild[] = [];

  constructor(child: VisualChild, model: unknown, config?: EqConfig) {
    super();
    this.child = child;
    this.model = model;
    if (config) Object.assign(this, config);
  }
}
