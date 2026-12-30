/**
 * The lowering of an animated builder (C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerAnimated`).
 */

import type { HtmlNode } from '../../core/types';
import { ANIMATED_BUILDER_MARK, AnimatedBuilderState } from '../animated-builders';
import type { AnimatedBuilderValue } from '../nodes';
import { openRecord } from '../lowered-records';
import { nodeStateFor, positionOf } from '../node-states';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { drawnInSlot } from './slot';
import { element } from './styles';
import { frameOf, lowerAgain, lowerNode, showLayer, standAt } from './walk';

/**
 * A value that moves (#1559): the child its builder answers for the value the node has now, in a wrapper that
 * draws no box and is always written, so a child that comes and goes has an element to come and go in. The
 * server writes the same wrapper with the child built for the value the node appears at, and hydration adopts
 * it; the marker the runtime finds the wrapper by is stamped here only, as the in-view observer's is.
 *
 * The position keeps the node's run (`AnimatedBuilderState`). A frame lowers the child again through the stand
 * this lowering leaves it, in the record the walk keeps for the position, and reconciles it under the wrapper, so no
 * component above is built for it.
 */
export function lowerAnimatedBuilder(
  node: AnimatedBuilderValue,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode {
  const position = positionOf(frameOf(context), node);
  const state = nodeStateFor(position, AnimatedBuilderState);
  const value = state.take(node, position);
  const shown = showLayer(node, state.builtFor(node, value), context);
  const child = lowerNode(shown, context, horizontalAxis, path + '/0');
  const wrapper = element('div', { display: 'contents' }, child ? [child] : []);
  wrapper.attributes[ANIMATED_BUILDER_MARK] = String(position.id);
  const stand = standAt(context, horizontalAxis, path);
  const record = openRecord()!;
  const drawn = drawnInSlot();
  state.drew(wrapper, value, {
    record,
    apart: context.apart === true,
    lower: (built, frame) => lowerAgain(stand, record, drawn, frame, built, path + '/0'),
    fromAbove: () => stand.roots?.lowerFromAbove(position) ?? false,
    awaitsPage: () => stand.roots?.awaitsRender(position) ?? false,
  });
  return wrapper;
}

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerAnimated`.
 */
const animatedBuilderStrategy: LoweringStrategy<'animatedBuilder'> = {
  lower: (node, context, horizontalAxis, path) =>
    lowerAnimatedBuilder(node, context, horizontalAxis, path),
};

registerLowering('animatedBuilder', animatedBuilderStrategy);
