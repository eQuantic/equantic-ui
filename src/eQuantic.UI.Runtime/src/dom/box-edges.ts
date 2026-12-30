/** The edges of a box, in the window's coordinates. */
export interface Edges {
  left: number;
  top: number;
  right: number;
  bottom: number;
}

/** The scale the boxes around an element draw it at, which its width says, or its height for one that differs down. */
export function scaleOf(
  element: HTMLElement,
  rect: DOMRect,
  side: 'width' | 'height' = 'width',
): number {
  const size = side === 'width' ? element.offsetWidth : element.offsetHeight;
  return size > 0 && Math.abs(rect[side] - size) >= 1 ? rect[side] / size : 1;
}

/** Where a box cuts what it holds, which is inside its borders. */
export function cutEdgeOf(box: HTMLElement, style: CSSStyleDeclaration): DOMRect {
  const rect = box.getBoundingClientRect();
  const scale = scaleOf(box, rect);
  const [top, right, bottom, left] = [
    style.borderTopWidth,
    style.borderRightWidth,
    style.borderBottomWidth,
    style.borderLeftWidth,
  ].map((width) => (Number.parseFloat(width) || 0) * scale);
  return new DOMRect(
    rect.left + left,
    rect.top + top,
    rect.width - left - right,
    rect.height - top - bottom,
  );
}
