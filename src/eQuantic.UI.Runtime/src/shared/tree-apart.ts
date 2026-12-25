/**
 * A tree the browser draws APART from the page's: what a Hero's builder answers (#1561), which stands over the page or over
 * the Hero's own place and is no part of what the page built. It has an owner of its own (`apartLowering`), so a component
 * in it keeps its state from one drawing to the next and leaves with the tree, and an element of its own, which it alone
 * writes, so the page's virtual tree and its DOM stay the same shape.
 */

import type { HtmlNode } from '../core/types';
import { getReconciler } from '../dom/reconciler';
import type { LoweringContext } from './lowering/registry';
import { apartLowering, type ApartLowering } from './lowering/walk';
import type { VisualNodeValue } from './nodes';
import { settleAfterWrite } from './settle-after-write';

export class TreeApart {
  private readonly lowering: ApartLowering;
  private drawn: HtmlNode | null = null;
  private asked = false;

  /** @param host The element the tree is written in, which holds nothing else. */
  constructor(
    private readonly host: HTMLElement,
    context: LoweringContext,
    path: string,
  ) {
    this.lowering = apartLowering(context, path);
    this.lowering.owner.buildRequested = () => {
      this.asked = true;
    };
  }

  /** Whether a component of the tree changed its own state since the tree was drawn. */
  get isStale(): boolean {
    return this.asked;
  }

  /** Writes what `node` lowers to. A canvas in it is painted and a room measured in the microtasks that follow, as in a
   * page's own write, and `isStale` then says whether one of them asked for another drawing. */
  draw(node: VisualNodeValue): void {
    this.asked = false;
    const next = this.lowering.lower(node);
    settleAfterWrite('frame');
    getReconciler().reconcile(this.host, this.drawn, next, 0);
    this.drawn = next;
  }

  /** Takes the tree down: every component in it hears, once, that it left. */
  dispose(): void {
    this.lowering.owner.unmountAll();
  }
}
