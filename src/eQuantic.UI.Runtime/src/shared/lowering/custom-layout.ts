/**
 * The lowering of the custom single- and multi-child layouts (C# twin: `WebLoweringVisitor.Containers.cs`, `LowerCustomLayout`).
 */

import type { HtmlNode } from '../../core/types';
import { declareCustomLayout } from '../custom-layouts';
import type { MultiChildLayoutDelegate } from '../layout-delegates';
import type { BoxStyleValue, LayoutIdValue, VisualNodeValue } from '../nodes';
import { positionOf } from '../node-states';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { element } from './styles';
import { decorate, frameOf } from './walk';
import { BUILDER_BOX_STYLE, lowerBox } from './containers';

/**
 * A custom layout (#1556; C# twin `LowerCustomLayout`): the box that fills on both axes, positioned and hidden until
 * the pass's commit places its children, each in a wrapper at the origin that passes the pointer through, with the
 * box its bounds are set on inside it. The box is marked for the commit (custom-layouts.ts); the server writes no
 * mark, and the client's adds it, as a builder's.
 */
export function lowerCustomLayout(
  node: object,
  delegate: MultiChildLayoutDelegate,
  children: LayoutIdValue[],
  context: LoweringContext,
  path: string,
): HtmlNode {
  const { id } = declareCustomLayout(
    positionOf(frameOf(context), node),
    delegate,
    children.map((child) => child.id),
  );
  const box = lowerBox({ nodeKind: 'box', style: BUILDER_BOX_STYLE, child: null }, context, null, path, {
    position: 'relative',
    visibility: 'hidden',
  });
  children.forEach((child, i) => {
    const at = `${path}/${i}`;
    const content = lowerBox({ nodeKind: 'box', style: {} as BoxStyleValue, child: child.child }, context, null, at, {
      'pointer-events': 'auto',
    });
    const wrapper = element(
      'div',
      {
        position: 'absolute',
        top: '0',
        left: '0',
        display: 'flex',
        'flex-direction': 'column',
        'align-items': 'flex-start',
        'pointer-events': 'none',
      },
      [content],
    );
    // The wrapper is the LayoutId's element, which nothing dispatches, so it carries what every node's element does:
    // its key, which a reorder of the children matches, its bookmark and its origin (C# twin, #2566).
    box.children.push(decorate(child as unknown as VisualNodeValue, wrapper)!);
  });
  box.attributes['data-eq-custom-layout'] = id;
  return box;
}

/**
 * C# twin (#1556): the children in wrappers at the box's origin, placed after the pass by the app's delegate.
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerCustomLayout`.
 */
const customMultiChildLayoutStrategy: LoweringStrategy<'customMultiChildLayout'> = {
  lower: (node, context, _horizontalAxis, path) =>
    lowerCustomLayout(node, node.delegate, node.children ?? [], context, path),
};

/**
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerCustomLayout`.
 */
const customSingleChildLayoutStrategy: LoweringStrategy<'customSingleChildLayout'> = {
  lower: (node, context, _horizontalAxis, path) =>
    lowerCustomLayout(node, node.multiChildDelegate, [node.laidOutChild], context, path),
};

registerLowering('customMultiChildLayout', customMultiChildLayoutStrategy);
registerLowering('customSingleChildLayout', customSingleChildLayoutStrategy);
