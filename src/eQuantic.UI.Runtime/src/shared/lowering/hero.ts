/**
 * The lowering of a Hero (C# twin: `WebLoweringVisitor.cs`, `Visit(Hero)`).
 */

import { type LoweringStrategy, registerLowering } from './registry';
import { lowerNode } from './walk';

/** A Hero is its child (#1561): nothing in the document marks it, as the server writes it. */
const heroStrategy: LoweringStrategy<'hero'> = {
  lower: (node, context, horizontalAxis, path) => lowerNode(node.child, context, horizontalAxis, path + '/0'),
};

registerLowering('hero', heroStrategy);
