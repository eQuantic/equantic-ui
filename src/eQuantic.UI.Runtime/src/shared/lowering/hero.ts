/**
 * The lowering of a Hero (C# twin: `WebLoweringVisitor.cs`, `Visit(Hero)`).
 */

import type { HtmlNode } from '../../core/types';
import { PICTURE_MARK, type Picture } from '../hero-drawing';
import { HERO_MARK, HeroState } from '../heroes';
import { reachedInto } from '../lowered-records';
import { nodeStateFor, positionOf } from '../node-states';
import type { HeroNode, HeroPictureNode } from '../nodes';
import { type LoweringContext, type LoweringStrategy, registerLowering } from './registry';
import { element } from './styles';
import { frameOf, lowerNode } from './walk';

/**
 * A Hero is its child (#1561): the server writes nothing for it. The runtime marks the child's element, here only, as it
 * marks every element it goes back to, and a Hero whose child is another shares the element with it. One a builder of
 * another answers is its child and no more: it stands on no screen.
 */
export function lowerHero(
  node: HeroNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  if (context.apart) return lowerNode(node.child, context, horizontalAxis, path + '/0');
  const position = positionOf(frameOf(context), node);
  const mark = nodeStateFor(position, HeroState).take(node, position, context);
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (child) {
    // The mark joins the one a Hero inside wrote: the child is not lowered alone.
    reachedInto(child);
    const inner = child.attributes[HERO_MARK];
    child.attributes[HERO_MARK] = inner === undefined ? mark : `${mark} ${inner}`;
  }
  return child;
}

const heroStrategy: LoweringStrategy<'hero'> = {
  lower: (node, context, horizontalAxis, path) => lowerHero(node, context, horizontalAxis, path),
};

/**
 * A Hero's picture (#1561, C# twin: `WebLoweringVisitor.cs`, `Visit(HeroPicture)`): the room it is drawn in, which fills on
 * both axes and which the flight puts the picture in. An element no other node lowers to, so the writer that draws the
 * next frame's answer never makes a node's element of a room that holds a picture.
 */
export function lowerHeroPicture(node: HeroPictureNode): HtmlNode {
  const room = element('picture', { display: 'block', width: '100%', height: '100%' }, []);
  room.attributes[PICTURE_MARK] = (node.drawing as Picture).id;
  return room;
}

const heroPictureStrategy: LoweringStrategy<'heroPicture'> = {
  lower: (node) => lowerHeroPicture(node),
};

registerLowering('hero', heroStrategy);
registerLowering('heroPicture', heroPictureStrategy);
