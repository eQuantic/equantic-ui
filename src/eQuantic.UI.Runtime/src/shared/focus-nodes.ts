/**
 * The node classes of focus and focusScope, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 */
import type { TraversalEdgeBehaviorValue } from './enums.generated';
import type { FocusNode } from './components/FocusNode';
import type { FocusScopeNode } from './components/FocusScopeNode';
import { type EqConfig, type VisualChild, VisualNode } from './vocabulary';
import './lowering/focus';

/**
 * Mirror of the C# `Focus` (#1897): the focus of any subtree, held by a `FocusNode` the app keeps; the realizer keeps
 * one at the position for a `Focus` given none. `canRequestFocus` and `skipTraversal` are written onto the node at every
 * build when given.
 */
export class Focus extends VisualNode {
  readonly nodeKind = 'focus';
  child: VisualChild;
  focusNode: FocusNode | null;
  autofocus: boolean;
  onFocusChange: ((hasFocus: boolean) => void) | null;
  canRequestFocus: boolean | null;
  skipTraversal: boolean | null;

  constructor(
    child: VisualChild,
    focusNode: FocusNode | null = null,
    autofocus = false,
    onFocusChange: ((hasFocus: boolean) => void) | null = null,
    canRequestFocus: boolean | null = null,
    skipTraversal: boolean | null = null,
    config?: EqConfig,
  ) {
    super();
    this.child = child;
    this.focusNode = focusNode;
    this.autofocus = autofocus;
    this.onFocusChange = onFocusChange;
    this.canRequestFocus = canRequestFocus;
    this.skipTraversal = skipTraversal;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `FocusScope` (#1897): a group of stops the focus walks inside, held by a `FocusScopeNode`;
 * `traversalEdgeBehavior` and `directionalTraversalEdgeBehavior` (#1898) are written onto the scope at every build when
 * given.
 */
export class FocusScope extends VisualNode {
  readonly nodeKind = 'focusScope';
  child: VisualChild;
  node: FocusScopeNode | null;
  autofocus: boolean;
  onFocusChange: ((hasFocus: boolean) => void) | null;
  traversalEdgeBehavior: TraversalEdgeBehaviorValue | null;
  directionalTraversalEdgeBehavior: TraversalEdgeBehaviorValue | null;

  constructor(
    child: VisualChild,
    node: FocusScopeNode | null = null,
    autofocus = false,
    onFocusChange: ((hasFocus: boolean) => void) | null = null,
    traversalEdgeBehavior: TraversalEdgeBehaviorValue | null = null,
    directionalTraversalEdgeBehavior: TraversalEdgeBehaviorValue | null = null,
    config?: EqConfig,
  ) {
    super();
    this.child = child;
    this.node = node;
    this.autofocus = autofocus;
    this.onFocusChange = onFocusChange;
    this.traversalEdgeBehavior = traversalEdgeBehavior;
    this.directionalTraversalEdgeBehavior = directionalTraversalEdgeBehavior;
    if (config) Object.assign(this, config);
  }
}
