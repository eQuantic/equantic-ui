/** The scale the boxes around an element draw it at. */
export function scaleOf(element: HTMLElement, rect: DOMRect): number {
  const width = element.offsetWidth;
  return width > 0 && Math.abs(rect.width - width) >= 1 ? rect.width / width : 1;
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
