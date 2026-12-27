/**
 * The node class of rawGestureDetector, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import type { HitTestBehaviorValue } from './enums.generated';
import type { GestureRecognizerFactory } from './components/GestureRecognizerFactory';
import { type SingleChildNodeConfig, type VisualChild, VisualNode } from './vocabulary';
import './lowering/raw-gesture-detector';

/**
 * Mirror of the C# `RawGestureDetector` (#1563): gestures of the app's own over any subtree, each factory making a
 * recognizer the detector keeps across rebuilds; `behavior` says where it is hit, as a listener's does.
 */
export class RawGestureDetector extends VisualNode {
  readonly nodeKind = 'rawGestureDetector';
  child: VisualChild;
  gestures: readonly GestureRecognizerFactory[];
  behavior: HitTestBehaviorValue;

  constructor(
    child: VisualChild,
    gestures: readonly GestureRecognizerFactory[],
    behavior: HitTestBehaviorValue = 'deferToChild',
    config?: SingleChildNodeConfig,
  ) {
    super();
    this.child = child;
    this.gestures = gestures;
    this.behavior = behavior;
    if (config) Object.assign(this, config);
  }
}
