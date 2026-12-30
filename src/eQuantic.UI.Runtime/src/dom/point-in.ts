import { Point } from '../shared/value-types';
import { scaleOf } from './box-edges';

/**
 * The window's point (`x`, `y`) in `element`'s own box, as C# holds it: a `Point`, of singles. What the browser measures
 * is a double, and a `{ x, y }` of two doubles handed to C# code is a point .NET could not hold. It is in the size the
 * element is laid out at, whatever scale the boxes around it draw it at (#2924), as Photon takes it back through the
 * transform: a model's rectangles are in that size, and so is the point a panel opens at.
 */
export function pointIn(element: HTMLElement, x: number, y: number): Point {
  const box = element.getBoundingClientRect();
  const scale = scaleOf(element, box);
  return new Point((x - box.left) / scale, (y - box.top) / scale);
}
