/**
 * The lowering of the component tree: a component lowers to what its position built, an inherited component to its child
 * (C# twin: `WebLoweringVisitor.cs`).
 */

import type { HtmlNode } from '../../core/types';
import { directionSetBy } from '../photon-context';
import type { InheritedNode, VisualNodeValue } from '../nodes';
import type { LoweringContext, LoweringStrategy } from './registry';
import { frameOf, lowerNode } from './walk';

/**
 * A value for a subtree, lowered as its child one step down (C# `Visit(InheritedComponent)`). A
 * `Directionality` is the one the page itself hears (#1568): it writes `dir` on its child's own element,
 * so every start and end the subtree writes as logical CSS mirrors under it, and a direction that changes
 * rewrites one attribute. It adds no element, which would take what a parent writes on its child; an
 * element that already says its direction keeps it, so the nearest `Directionality` wins.
 */
export function lowerInherited(
  node: InheritedNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  const direction = directionSetBy(node);
  if (direction !== null && child && child.tag !== '#text' && child.attributes['dir'] === undefined) {
    child.attributes['dir'] = direction === 'rightToLeft' ? 'rtl' : 'ltr';
  }
  return child;
}

/**
 * C# twin: `WebLoweringVisitor.cs`, `Visit(UiComponent)`.
 */
export const componentStrategy: LoweringStrategy<'component'> = {
  lower: (node, context, horizontalAxis, path) => {
    // A FRAME OF A LIVE TREE built it already, through the owner's boundary and with the server's
    // data in front of it, with the instance its position keeps (C# `Visit(UiComponent)` with a
    // frame). What it built is lowered as it stands, one step down (path/~), a step the scope of a
    // grid's ids reads past (pathScope).
    // Inside its position, so a component found there is the one the engine placed below this
    // one, even when it is this same instance again (C# twin, #1544).
    const frame = frameOf(context);
    const { built, position } = frame.at(node);
    if (!built) return null;
    return frame.within(position, () =>
      lowerNode(built as unknown as VisualNodeValue, context, horizontalAxis, path + '/~'),
    );
  },
};

/**
 * An inherited component holds a value for its subtree and draws nothing of its own: every pass
 * draws its child as if it were not there (the C# `WebLoweringVisitor`). Who depends on its value
 * is the element engine's to track, which drives the browser from E3b.
 * C# twin: `WebLoweringVisitor.cs`, `Visit(InheritedComponent)`.
 */
export const inheritedStrategy: LoweringStrategy<'inherited'> = { lower: (node, context, horizontalAxis, path) => lowerInherited(node, context, horizontalAxis, path) };
