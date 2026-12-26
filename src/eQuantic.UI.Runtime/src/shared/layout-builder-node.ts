/**
 * The node class of layoutBuilder, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import type { BoxConstraints } from './value-types';
import { type EqConfig, VisualNode } from './vocabulary';
import './lowering/layout-builder';
import { throwIfNull } from '../utils/guards';

/**
 * Mirror of the C# `LayoutBuilder` (#1555): a child built for the room its box has. The box fills on
 * both axes; the browser measures the room it is given after the pass and hands it to `builder`.
 */
export class LayoutBuilder extends VisualNode {
  readonly nodeKind = 'layoutBuilder';

  constructor(
    readonly builder: (constraints: BoxConstraints) => VisualNode,
    config?: EqConfig,
  ) {
    super();
    throwIfNull(builder, 'builder');
    if (config) Object.assign(this, config);
  }
}
