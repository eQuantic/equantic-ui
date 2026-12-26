/**
 * The node class of measured, and the owner of its lowering: importing this module loads the lowering that registers
 * under the kind, so a page whose code never builds such a node never loads it, and one that does has it registered
 * before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 */
import type { Size } from './value-types';
import { ReportingNode } from './vocabulary';
import './lowering/measured';

/** Mirror of the C# `Measured`: reports the size its child was laid out at, the first included. */
export class Measured extends ReportingNode<Size> {
  readonly nodeKind = 'measured';
}
