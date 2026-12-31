/**
 * The node classes of customMultiChildLayout and customSingleChildLayout, and the owner of their lowering: importing this module loads the lowering
 * that registers under the kind, so a page whose code never builds such a node never loads it, and one that
 * does has it registered before the node is built (openspec: the-web-realizer-lowers-each-node-through-its-own-strategy).
 * The classes are moved unchanged from `vocabulary.ts`, which imports none of them.
 */
import { invalidArgument, throwIfNull } from '../utils/guards';
import { equals } from '../utils/equals';
import { SingleChildLayout, type MultiChildLayoutDelegate, type SingleChildLayoutDelegate } from './layout-delegates';
import { type EqConfig, LayoutId, type VisualChild, VisualNode } from './vocabulary';
import { listAdd } from '../utils/list-version';
import './lowering/custom-layout';

// The bases an app's delegate extends (#1556), which a page names only beside the node it lays out.
export { MultiChildLayoutDelegate, SingleChildLayoutDelegate } from './layout-delegates';

/**
 * Mirror of the C# `CustomMultiChildLayout` (#1556): children laid out by a delegate the app writes in C#. The
 * box fills on both axes as a builder's does; the browser runs the delegate after the pass and places each child.
 */
export class CustomMultiChildLayout extends VisualNode {
  readonly nodeKind = 'customMultiChildLayout';
  readonly delegate: MultiChildLayoutDelegate;
  readonly children: LayoutId[] = [];

  constructor(layoutDelegate: MultiChildLayoutDelegate, config?: EqConfig) {
    super();
    throwIfNull(layoutDelegate, 'layoutDelegate');
    this.delegate = layoutDelegate;
    if (config) Object.assign(this, config);
  }

  /** C# `Add`: a child is a `LayoutId`, and no two children carry one id. */
  add(child: VisualChild): void {
    throwIfNull(child, 'child');
    if (!(child instanceof LayoutId))
      throw invalidArgument(
        `A child of a CustomMultiChildLayout is a LayoutId, and this one is a ${(child as VisualNode).nodeKind}: the delegate knows each child by the id it carries.`,
        'child',
      );
    for (const known of this.children)
      if (equals(known.id, child.id))
        throw invalidArgument(
          `Two children of a CustomMultiChildLayout carry the id '${String(child.id)}': a delegate knows each child by one id.`,
          'child',
        );
    listAdd(this.children, child);
  }
}

/**
 * Mirror of the C# `CustomSingleChildLayout` (#1556): one child sized and placed by the app's delegate, laid out
 * as a custom layout of one through `multiChildDelegate`, over `laidOutChild`.
 */
export class CustomSingleChildLayout extends VisualNode {
  readonly nodeKind = 'customSingleChildLayout';
  readonly delegate: SingleChildLayoutDelegate;
  readonly multiChildDelegate: MultiChildLayoutDelegate;
  readonly laidOutChild: LayoutId;

  constructor(
    layoutDelegate: SingleChildLayoutDelegate,
    readonly child: VisualChild,
    config?: EqConfig,
  ) {
    super();
    throwIfNull(layoutDelegate, 'layoutDelegate');
    throwIfNull(child, 'child');
    this.delegate = layoutDelegate;
    this.multiChildDelegate = new SingleChildLayout(layoutDelegate);
    this.laidOutChild = new LayoutId(SingleChildLayout.childId, child);
    if (config) Object.assign(this, config);
  }
}
