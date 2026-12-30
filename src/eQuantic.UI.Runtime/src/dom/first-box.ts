/**
 * The first box drawn inside `holder`, through what draws none of its own, or null where nothing is drawn: an `InView`'s
 * wrapper and the arm of an adaptive node that is shown are `display: contents`, and so is the pair of pictures that follows
 * the theme's mode, of which one is not displayed.
 */
export function firstBoxIn(holder: Element): HTMLElement | null {
  for (const child of holder.children) {
    const { display } = getComputedStyle(child);
    const found = display === 'contents' ? firstBoxIn(child) : display === 'none' ? null : child;
    if (found) return found as HTMLElement;
  }
  return null;
}
