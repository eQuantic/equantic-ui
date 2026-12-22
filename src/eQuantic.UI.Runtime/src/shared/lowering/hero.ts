/**
 * The lowering of a Hero (C# twin: `WebLoweringVisitor.cs`, `Visit(Hero)`).
 */

import type { HtmlNode } from '../../core/types';
import type { HeroNode } from '../nodes';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { lowerNode } from './walk';

/** A Hero is its child (#1561): nothing in the document marks it, as the server writes it. */
export function lowerHero(
  node: HeroNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  return lowerNode(node.child, context, horizontalAxis, path + '/0');
}

const heroStrategy: LoweringStrategy<'hero'> = {
  lower: (node, context, horizontalAxis, path) => lowerHero(node, context, horizontalAxis, path),
};

registerLowering('hero', heroStrategy);
