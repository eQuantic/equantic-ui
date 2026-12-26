import { Point } from '../shared/value-types';

/**
 * The window's point (`x`, `y`) in `element`'s own box, as C# holds it: a `Point`, of singles. What the browser measures
 * is a double, and a `{ x, y }` of two doubles handed to C# code is a point .NET could not hold.
 */
export function pointIn(element: Element, x: number, y: number): Point {
  const box = element.getBoundingClientRect();
  return new Point(x - box.left, y - box.top);
}
