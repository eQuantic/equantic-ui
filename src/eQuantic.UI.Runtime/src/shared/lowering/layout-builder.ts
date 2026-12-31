/**
 * The lowering of a layout builder (C# twin: `WebLoweringVisitor.cs`, `Visit(LayoutBuilder)`).
 */

import type { HtmlNode } from '../../core/types';
import { declareLayoutBuilder } from '../layout-builders';
import type { LayoutBuilderValue } from '../nodes';
import { positionOf } from '../node-states';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { frameOf, showLayer } from './walk';
import { BUILDER_BOX_STYLE, lowerBox } from './containers';

/**
 * A `LayoutBuilder` (#1555): the box that fills on both axes, holding what the builder answers for the
 * room the browser last measured it at, shown in the position's slot as a layer is. Before the first
 * measurement it holds nothing, which is what the server writes, so hydration adopts it. The box is
 * marked for the pass's commit, which measures it (layout-builders.ts); a box the server wrote carries
 * no mark, and the client's adds it, as a canvas's.
 */
export function lowerLayoutBuilder(node: LayoutBuilderValue, context: LoweringContext, path: string): HtmlNode {
  const { id, state } = declareLayoutBuilder(positionOf(frameOf(context), node));
  const built = state.childFor(node, node.builder);
  const child = built ? showLayer(node, built, context) : null;
  const box = lowerBox({ nodeKind: 'box', style: BUILDER_BOX_STYLE, child }, context, null, path);
  box.attributes['data-eq-layout-builder'] = id;
  return box;
}

/**
 * C# twin (#1555): the builder's box, empty until the browser has measured the room it is given.
 * C# twin: `WebLoweringVisitor.cs`, `Visit(LayoutBuilder)`.
 */
const layoutBuilderStrategy: LoweringStrategy<'layoutBuilder'> = { lower: (node, context, _horizontalAxis, path) => lowerLayoutBuilder(node, context, path) };

registerLowering('layoutBuilder', layoutBuilderStrategy);
