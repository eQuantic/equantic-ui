/**
 * The lowering of a measured node (C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerMeasured`).
 */

import type { HtmlNode } from '../../core/types';
import { declareMeasured } from '../measured';
import type { MeasuredNode } from '../nodes';
import { positionOf } from '../node-states';
import { capsAt, fills } from './containers';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { STAND_IN, element, sizeValue } from './styles';
import { lowerNode } from './walk';

/**
 * The C# `LowerMeasured` twin: a div that passes its child's fill and cap through, as a Hoverable's does, and is no
 * target of the pointer. The marker is the client's alone: the server has no layout to report, so hydration is an
 * attribute diff.
 */
export function lowerMeasured(node: MeasuredNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    height: fill.height ? '100%' : undefined,
  }, [], STAND_IN);
  host.attributes['data-eq-measured'] = declareMeasured(positionOf(context.frame, node), node.onChanged ?? null);
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerMeasured`.
 */
const measuredStrategy: LoweringStrategy<'measured'> = { lower: (node, context, _horizontalAxis, path) => lowerMeasured(node, context, path) };

registerLowering('measured', measuredStrategy);
