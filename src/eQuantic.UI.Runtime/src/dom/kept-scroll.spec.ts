/**
 * What a reorder moves stands where it was scrolled to (#2853). The unit environment lays nothing out and forgets nothing,
 * so the browser's part is played here as it was measured: `insertBefore` takes the offsets of every scroller in what it
 * moves, and Firefox's `moveBefore` does too, with no scroll event for either. What the browsers do themselves is
 * `scroll-view-place.spec.ts`, in the end-to-end suite.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { HtmlNode } from '../core/types';
import { followScrolls } from './kept-scroll';
import { Reconciler } from './reconciler';

const proto = Element.prototype as Element & { moveBefore?: (node: Node, child: Node | null) => void };

/** Forgets the offsets inside a node the browser moves, one that is in the page already. */
function forget(node: Node): void {
  if (!(node instanceof Element) || !node.isConnected) return;
  for (const element of [node, ...node.querySelectorAll('*')]) {
    element.scrollTop = 0;
    element.scrollLeft = 0;
  }
}

const view = (id: string): HtmlNode => ({ tag: 'section', attributes: { id: `${id}-view` }, events: {}, children: [] });
const item = (id: string): HtmlNode => ({ tag: 'div', key: id, attributes: { id }, events: {}, children: [view(id)] });
const list = (ids: string): HtmlNode => ({ tag: 'main', attributes: {}, events: {}, children: [...ids].map(item) });
const at = (id: string): HTMLElement => document.getElementById(id)!;

/** Scrolls an element as a browser does: the offset, and the event that says so, which does not bubble. */
function scroll(id: string, left: number, top: number): void {
  at(id).scrollLeft = left;
  at(id).scrollTop = top;
  at(id).dispatchEvent(new Event('scroll'));
}

for (const [browser, moves] of [['insertBefore, as Safari has', false], ['a moveBefore that forgets, as Firefox has', true]] as const)
  describe(`a reorder by ${browser}`, () => {
    let reconciler: Reconciler;
    let shown: HtmlNode;
    const show = (ids: string) => {
      const next = list(ids);
      reconciler.reconcile(document.body, shown, next);
      shown = next;
    };

    beforeEach(() => {
      document.body.innerHTML = '';
      followScrolls();
      reconciler = new Reconciler();
      shown = list('abcd');
      reconciler.reconcile(document.body, null, shown);
      const insert = proto.insertBefore;
      vi.spyOn(proto, 'insertBefore').mockImplementation(function (this: Element, node: Node, child: Node | null) {
        forget(node);
        return insert.call(this, node, child);
      });
      if (moves)
        proto.moveBefore = function (this: Element, node: Node, child: Node | null) {
          forget(node);
          insert.call(this, node, child);
        };
    });

    afterEach(() => {
      vi.restoreAllMocks();
      delete proto.moveBefore;
    });

    it('leaves every scroller inside what moved where it stood, on both axes', () => {
      scroll('a-view', 0, 120);
      scroll('b-view', -40, 0);
      scroll('d-view', 30, 240);

      show('dcab');

      expect([...document.body.firstElementChild!.children].map((child) => child.id)).toEqual(['d', 'c', 'a', 'b']);
      expect([at('a-view').scrollLeft, at('a-view').scrollTop]).toEqual([0, 120]);
      expect([at('b-view').scrollLeft, at('b-view').scrollTop]).toEqual([-40, 0]);
      expect([at('d-view').scrollLeft, at('d-view').scrollTop]).toEqual([30, 240]);
      expect(at('c-view').scrollTop).toBe(0);
    });

    it('leaves an item that scrolls itself where it stood', () => {
      scroll('a', 0, 90);
      show('bcda');
      show('dcba');
      expect(at('a').scrollTop).toBe(90);
    });

    it('takes where a scroller is now, and not where it was when it was heard', () => {
      scroll('d-view', 0, 240);
      // The end of content that shrank pulls it back, and the event for that comes a frame later.
      at('d-view').scrollTop = 60;
      show('dabc');
      expect(at('d-view').scrollTop).toBe(60);
    });

    it('reads no offset of a list that nothing in was scrolled', () => {
      const read = vi.spyOn(at('d-view'), 'scrollTop', 'get');
      show('dabc');
      expect(read).not.toHaveBeenCalled();
    });
  });

describe('a heading written at another level', () => {
  it('leaves what it holds scrolled as it was', () => {
    document.body.innerHTML = '';
    followScrolls();
    const heading = (tag: string): HtmlNode => ({ tag, attributes: {}, events: {}, children: [view('title')] });
    const reconciler = new Reconciler();
    reconciler.reconcile(document.body, null, heading('h1'));
    scroll('title-view', 60, 0);

    const append = proto.append;
    vi.spyOn(proto, 'append').mockImplementation(function (this: Element, ...nodes: (Node | string)[]) {
      for (const node of nodes) if (node instanceof Element) node.scrollLeft = 0;
      return append.apply(this, nodes);
    });
    reconciler.reconcile(document.body, heading('h1'), heading('h2'));
    vi.restoreAllMocks();

    expect(at('title-view').parentElement!.tagName).toBe('H2');
    expect(at('title-view').scrollLeft).toBe(60);
  });
});

describe('a layer that leaves', () => {
  it('fades out at the end of the page scrolled as it was', () => {
    document.body.innerHTML = '';
    followScrolls();
    const layer: HtmlNode = {
      tag: 'div',
      attributes: { id: 'layer', class: 'eq-overlay' },
      events: {},
      children: [{ tag: 'div', attributes: { 'data-eq-exit': 'fade' }, events: {}, children: [view('terms')] }],
    };
    const page = (...children: HtmlNode[]): HtmlNode => ({ tag: 'main', attributes: {}, events: {}, children });
    const reconciler = new Reconciler();
    reconciler.reconcile(document.body, null, page(layer));
    scroll('terms-view', 0, 320);

    const append = proto.appendChild;
    vi.spyOn(proto, 'appendChild').mockImplementation(function (this: Element, node: Node) {
      // It was taken out before it is put in again, and a scroller out of the page stands nowhere.
      if (node instanceof Element) for (const element of node.querySelectorAll('*')) element.scrollTop = 0;
      return append.call(this, node);
    });
    reconciler.reconcile(document.body, page(layer), page());
    vi.restoreAllMocks();

    expect(at('layer').parentElement).toBe(document.body);
    expect(at('terms-view').scrollTop).toBe(320);
    at('layer').remove();
  });
});
