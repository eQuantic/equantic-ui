/**
 * The lowering of a Hero (C# twin: `WebLoweringVisitor.cs`, `Visit(Hero)`).
 */

import type { HtmlNode } from '../../core/types';
import { HERO_MARK, HeroState } from '../heroes';
import { nodeStateFor, positionOf } from '../node-states';
import type { HeroNode } from '../nodes';
import { getPhotonTheme } from '../photon-context';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { frameOf, lowerNode } from './walk';

/**
 * A Hero is its child (#1561): the server writes nothing for it. The runtime marks the child's element, here only, as it
 * marks every element it goes back to, and a Hero whose child is another shares the element with it.
 */
export function lowerHero(
  node: HeroNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const position = positionOf(frameOf(context), node);
  const mark = nodeStateFor(position, HeroState).take(
    node,
    position,
    context.faces ?? getPhotonTheme(),
  );
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (child) {
    const inner = child.attributes[HERO_MARK];
    child.attributes[HERO_MARK] = inner === undefined ? mark : `${mark} ${inner}`;
  }
  return child;
}

const heroStrategy: LoweringStrategy<'hero'> = {
  lower: (node, context, horizontalAxis, path) => lowerHero(node, context, horizontalAxis, path),
};

registerLowering('hero', heroStrategy);
