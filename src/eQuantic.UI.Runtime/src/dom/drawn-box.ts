/**
 * A box between the space it was laid out in and the window's. A box around an element can draw it at another scale, turned or
 * mirrored, and `getBoundingClientRect` answers the upright box around what that leaves on screen. Its middle is still the
 * element's own, whatever draws it, so a box is held here by its middle, the size it was laid out at and the shape it is drawn
 * in (`laid-out.ts`), and goes from one space to another exactly.
 */

import type { Edges } from './box-edges';
import { shapeAround, shapeOnScreen, sizeOf } from './laid-out';

export interface DrawnBox {
  /** Its middle, in the window. */
  x: number;
  y: number;
  /** Its size as it was laid out. */
  width: number;
  height: number;
  /** What draws it, or null where nothing scales or turns it. */
  shape: DOMMatrixReadOnly | null;
}

/** The window's own space. */
export const WINDOW: DrawnBox = { x: 0, y: 0, width: 0, height: 0, shape: null };

/** The box `element` is drawn in, its content's where it makes none of its own, or null where nothing is drawn. */
export function drawnBox(element: Element): DrawnBox | null {
  if (getComputedStyle(element).display !== 'contents') {
    if (element.getClientRects().length === 0) return null;
    const rect = element.getBoundingClientRect();
    const shape = shapeOnScreen(element);
    const { width, height } = shape ? sizeOf(element) : rect;
    return { x: rect.left + rect.width / 2, y: rect.top + rect.height / 2, width, height, shape };
  }
  const space = { ...WINDOW, shape: shapeAround(element) };
  let around: Edges | null = null;
  for (const child of element.children) {
    const box = drawnBox(child);
    if (box === null) continue;
    const { left, top, right, bottom } = edgesIn(space, box);
    around =
      around === null
        ? { left, top, right, bottom }
        : {
            left: Math.min(around.left, left),
            top: Math.min(around.top, top),
            right: Math.max(around.right, right),
            bottom: Math.max(around.bottom, bottom),
          };
  }
  return around && outOf(space, around);
}

/** Whether `box` is drawn at no size at all, as one that grows from nothing is at first: nothing says what is where in it. */
export function isFlat({ shape }: DrawnBox): boolean {
  return shape !== null && shape.a * shape.d === shape.b * shape.c;
}

/** What takes the window's space into `space`'s, or null for nothing. */
function into(space: DrawnBox): DOMMatrixReadOnly | null {
  return space.shape === null || isFlat(space) ? null : space.shape.inverse();
}

/** The point (`x`, `y`) of the window in the space of `space`, from its middle. */
export function pointIn(space: DrawnBox, x: number, y: number): { x: number; y: number } {
  const [across, down] = [x - space.x, y - space.y];
  const back = into(space);
  if (back === null) return { x: across, y: down };
  return { x: back.a * across + back.c * down, y: back.b * across + back.d * down };
}

/** The edges of `box` in the space of `space`, from its middle. */
export function edgesIn(space: DrawnBox, box: DrawnBox): Edges {
  const { x, y } = pointIn(space, box.x, box.y);
  const back = into(space);
  const by = back && box.shape ? back.multiply(box.shape) : (back ?? box.shape);
  const across = by ? Math.abs(by.a) * box.width + Math.abs(by.c) * box.height : box.width;
  const down = by ? Math.abs(by.b) * box.width + Math.abs(by.d) * box.height : box.height;
  return { left: x - across / 2, top: y - down / 2, right: x + across / 2, bottom: y + down / 2 };
}

/** What is at `edges` in the space of `space`, as a box drawn in the window. */
export function outOf(space: DrawnBox, { left, top, right, bottom }: Edges): DrawnBox {
  const { shape } = space;
  const [x, y] = [(left + right) / 2, (top + bottom) / 2];
  return {
    x: space.x + (shape ? shape.a * x + shape.c * y : x),
    y: space.y + (shape ? shape.b * x + shape.d * y : y),
    width: right - left,
    height: bottom - top,
    shape,
  };
}
