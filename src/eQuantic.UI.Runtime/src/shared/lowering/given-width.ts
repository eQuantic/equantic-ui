/**
 * Whether what holds a node gives it a width, and how that reaches it through what wraps it (#3252): the C# twin is
 * `WebLoweringVisitor.GivenWidth.cs`, which says why a link has to know.
 */

import type { VisualNodeValue } from '../nodes';
import { Scoped } from '../scoped';
import { isLayoutTransparent } from './slot';

const given = new Scoped(false);

/** Whether what holds the node being lowered gives it a width: one of the walk's ambients, so a component lowered alone is
 * told what it was told. */
export function isGivenItsWidth(): boolean {
  return given.value;
}

/** Lowers what a container holds, saying whether it `gives` it a width. */
export function givenItsWidth<T>(lower: () => T, gives = true): T {
  return given.during(gives, lower);
}

/** Lowers `node`, an item of a line when `horizontalAxis` says which one, with the width it is given handed on to what it
 * holds, or ended there. */
export function handingItsWidth<T>(node: VisualNodeValue, horizontalAxis: boolean | null, lower: () => T): T {
  const hands = (given.value || horizontalAxis !== null) && handsItsWidthOn(node);
  return hands === given.value ? lower() : given.during(hands, lower);
}

function handsItsWidthOn(node: VisualNodeValue): boolean {
  switch (node.nodeKind) {
    case 'component':
    case 'animatedBuilder':
    case 'adaptive':
    case 'inherited':
    case 'anchored':
    case 'navigable':
      return true;
    default:
      return isLayoutTransparent(node);
  }
}
