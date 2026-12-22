import type { Element as Position } from './components/Element';
import { elementEngine } from './element-engine';

/**
 * Marks the nearest component above `position` to build: the one whose build holds the builder. A
 * builder no component holds stands in the page's own tree, whose page renders it again.
 */
export function buildAbove(position: Position | null, renderPage: (() => void) | null): void {
  const { ComponentElement } = elementEngine();
  for (let at = position?.parent ?? null; at; at = at.parent) {
    if (at instanceof ComponentElement) {
      at.markNeedsBuild();
      return;
    }
  }
  renderPage?.();
}
