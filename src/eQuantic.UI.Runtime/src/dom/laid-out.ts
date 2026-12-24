/**
 * How an element was LAID OUT, apart from where it is drawn. `getBoundingClientRect` answers the box on the screen, with the
 * element's own `transform` and that of every box around it already in it, so a copy sized by it is scaled a second time by
 * the transform it carries, and one put under the same boxes by theirs.
 */

import { Size } from '../shared/value-types';

/** The transform `element` itself is drawn with now, or null for none. */
export function transformOf(element: Element): DOMMatrixReadOnly | null {
  const { transform } = getComputedStyle(element);
  if (!transform || transform === 'none' || typeof DOMMatrixReadOnly !== 'function') return null;
  return new DOMMatrixReadOnly(transform);
}

/** What `matrix` scales and turns by, without where it moves to, or null when it only moves. */
function shapeOf(matrix: DOMMatrixReadOnly | null): DOMMatrixReadOnly | null {
  if (!matrix || (matrix.a === 1 && matrix.b === 0 && matrix.c === 0 && matrix.d === 1))
    return null;
  return new DOMMatrixReadOnly([matrix.a, matrix.b, matrix.c, matrix.d, 0, 0]);
}

/** What the boxes around `element` scale and turn it by, or null when none does. */
export function shapeAround(element: Element): DOMMatrixReadOnly | null {
  let around: DOMMatrixReadOnly | null = null;
  for (let at = element.parentElement; at; at = at.parentElement) {
    const shape = shapeOf(transformOf(at));
    if (shape) around = around ? shape.multiply(around) : shape;
  }
  return around;
}

/** What `element` is scaled and turned by on the screen: its own transform, inside those of the boxes around it. */
export function shapeOnScreen(element: Element): DOMMatrixReadOnly | null {
  const own = shapeOf(transformOf(element));
  const around = shapeAround(element);
  return own && around ? around.multiply(own) : (own ?? around);
}

/** The size `element` was laid out at, which no transform changes. */
export function sizeOf(element: Element): Size {
  const { width, height } = getComputedStyle(element);
  const { offsetWidth, offsetHeight } = element as HTMLElement;
  return new Size(exact(width, offsetWidth), exact(height, offsetHeight));
}

/** The style's own number where it is the whole box: `offsetWidth` is rounded, and a text laid out in less wraps. */
function exact(styled: string, rounded: number | undefined): number {
  const value = Number.parseFloat(styled);
  return rounded === undefined || Math.abs(value - rounded) < 1 ? value : rounded;
}
