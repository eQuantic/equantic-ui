/** The scale the boxes around an element draw it at. */
export function scaleOf(element: HTMLElement, rect: DOMRect): number {
  const width = element.offsetWidth;
  return width > 0 && Math.abs(rect.width - width) >= 1 ? rect.width / width : 1;
}

/** Where the window's point falls in `element`, from its top left and in the size it is laid out at, whatever scale the boxes
 * around it draw it at. */
export function pointIn(
  element: HTMLElement,
  clientX: number,
  clientY: number,
): { x: number; y: number } {
  const box = element.getBoundingClientRect();
  const scale = scaleOf(element, box);
  return { x: (clientX - box.left) / scale, y: (clientY - box.top) / scale };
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
