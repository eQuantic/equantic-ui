/**
 * The node class of measured, and the owner of its lowering: importing this module loads the lowering that registers
 * under the kind, so a page whose code never builds such a node never loads it, and one that does has it registered
 * before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 */
import type { Size } from './value-types';
import { type EqConfig, type VisualChild, VisualNode } from './vocabulary';
import './lowering/measured';

/** Mirror of the C# `Measured`: reports the size its child was laid out at, the first included. */
export class Measured extends VisualNode {
  readonly nodeKind = 'measured';

  constructor(
    public child: VisualChild,
    public onChanged: (size: Size) => void,
    config?: EqConfig,
  ) {
    super();
    if (config) Object.assign(this, config);
  }
}
