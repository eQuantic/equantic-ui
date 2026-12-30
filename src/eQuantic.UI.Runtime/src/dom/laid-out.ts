/**
 * How an element was LAID OUT, apart from where it is drawn. `getBoundingClientRect` answers the box on the screen, with the
 * element's own `transform` and that of every box around it already in it, so a copy sized by it is scaled a second time by
 * the transform it carries, and one put under the same boxes by theirs. `translate`, `rotate` and `scale` move an element
 * as its `transform` does, and before it, so they are read as one with it: a dragged surface moves by the first.
 */

import { Size } from '../shared/value-types';
import { isInTopLayer } from './top-layer';

/** The style of an element drawn where it was laid out, with nothing that `transformOf` reads. */
export const UNMOVED = { transform: 'none', translate: 'none', rotate: 'none', scale: 'none' };

/** The transform `element` itself is drawn with now, or null for none. */
export function transformOf(element: Element): DOMMatrixReadOnly | null {
  const { transform, translate, rotate, scale } = getComputedStyle(element);
  const steps: string[] = [];
  if (isSet(translate)) steps.push(`translate(${distance(element, translate)})`);
  // One about another axis than the page's own turns nothing in its plane.
  if (isSet(rotate) && !rotate.includes(' ')) steps.push(`rotate(${rotate})`);
  if (isSet(scale)) steps.push(`scale(${scale.split(' ').slice(0, 2).join(', ')})`);
  if (isSet(transform)) steps.push(transform);
  if (steps.length === 0 || typeof DOMMatrixReadOnly !== 'function') return null;
  return new DOMMatrixReadOnly(steps.join(' '));
}

function isSet(value: string | undefined): value is string {
  return !!value && value !== 'none';
}

/** How far `translate` moves `element` on each axis, in pixels: a percentage is of the element's own box. */
function distance(element: Element, translate: string): string {
  const { width, height } = sizeOf(element);
  const [x, y = '0'] = translate.split(' ');
  const along = (value: string, extent: number) =>
    (Number.parseFloat(value) || 0) * (value.endsWith('%') ? extent / 100 : 1);
  return `${along(x, width)}px, ${along(y, height)}px`;
}

/** What `matrix` scales and turns by, without where it moves to, or null when it only moves. */
function shapeOf(matrix: DOMMatrixReadOnly | null): DOMMatrixReadOnly | null {
  if (!matrix || (matrix.a === 1 && matrix.b === 0 && matrix.c === 0 && matrix.d === 1))
    return null;
  return new DOMMatrixReadOnly([matrix.a, matrix.b, matrix.c, matrix.d, 0, 0]);
}

/** What the boxes around `element` scale and turn it by, or null when none does. A panel in the top layer stays inside them
 * in the document and is drawn by none (`top-layer.ts`). */
export function shapeAround(element: Element): DOMMatrixReadOnly | null {
  let around: DOMMatrixReadOnly | null = null;
  for (let at = element; !isInTopLayer(at) && at.parentElement; ) {
    at = at.parentElement;
    const shape = shapeOf(transformOf(at));
    if (shape) around = around ? shape.multiply(around) : shape;
  }
  return around;
}

/**
 * The box that cuts `element` and would not cut one placed beside it (`position: absolute`), or null for none: a box is
 * cut by those around the one it is placed against, and by none between the two.
 */
export function cutsOnlyInFlow(element: Element): HTMLElement | null {
  for (let at = element.parentElement; at && at !== document.body; at = at.parentElement) {
    const { position, overflow } = getComputedStyle(at);
    if (PLACED.includes(position)) return null;
    if (CUTS.test(overflow)) return at;
  }
  return null;
}

const PLACED: readonly string[] = ['relative', 'absolute', 'fixed', 'sticky'];
const CUTS = /hidden|auto|scroll|clip/;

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
