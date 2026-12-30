/**
 * What a reorder moves stands where it was scrolled to (#2853). The unit environment lays nothing out and forgets nothing,
 * so the browser's part is played here as it was measured: `insertBefore` takes the offsets of every scroller in what it
 * moves, and Firefox's `moveBefore` does too, with no scroll event for either. What the browsers do themselves is
 * `scroll-view-place.spec.ts`, in the end-to-end suite.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { HtmlNode } from '../core/types';
import type { GlidingView } from './glide';
import { followScrolls, giveScrollsBack } from './kept-scroll';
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
      giveScrollsBack();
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

    it('reads where each stands before the first write, and asks nothing until the last is made', () => {
      scroll('d-view', 0, 240);
      const heard: string[] = [];
      const read = Object.getOwnPropertyDescriptor(Element.prototype, 'scrollTop')!;
      vi.spyOn(at('d-view'), 'scrollTop', 'get').mockImplementation(function (this: Element) {
        heard.push([...document.body.firstElementChild!.children].map((child) => child.id).join(''));
        return read.get!.call(this) as number;
      });
      const next = list('edac');
      reconciler.reconcile(document.body, shown, next);
      expect(heard, 'with b gone and e not there yet, a scroller around the list would be cut').toEqual(['abcd']);
      giveScrollsBack();
      expect(heard.slice(1).every((order) => order === 'edac')).toBe(true);
      vi.restoreAllMocks();
      expect(at('d-view').scrollTop).toBe(240);
    });

    it('asks nothing back of a page nothing moved in', () => {
      scroll('d-view', 0, 240);
      const to = vi.spyOn(at('d-view'), 'scrollTo');
      reconciler.reconcile(document.body, shown, list('abcde'));
      // At its start, as one the browser forgot is: only what moved tells the two apart.
      at('d-view').scrollTop = 0;
      giveScrollsBack();
      expect(to).not.toHaveBeenCalled();
      expect(at('d-view').scrollTop).toBe(0);
    });

    it('sends a glide of the runtime\'s own on from where the browser forgot it', () => {
      scroll('d-view', 0, 240);
      const from: number[] = [];
      (at('d-view') as GlidingView).__eqGlide = { goOn: (grown) => void from.push(grown, at('d-view').scrollTop), end: () => undefined };
      show('dabc');
      expect(from).toEqual([0, 240]);
    });

    it('leaves a scroller the browser gives its own offset back to, as an arm of the page is shown', () => {
      scroll('a-view', 0, 300);
      // With no box, a scroller says 0 wherever it stands, and stands there again as it is given one.
      let shownArm = false;
      const read = Object.getOwnPropertyDescriptor(Element.prototype, 'scrollTop')!;
      vi.spyOn(at('a-view'), 'scrollTop', 'get').mockImplementation(function (this: Element) {
        return shownArm ? (read.get!.call(this) as number) : 0;
      });
      const to = vi.spyOn(at('a-view'), 'scrollTo');
      const next = list('adbc');
      reconciler.reconcile(document.body, shown, next);
      shownArm = true;
      giveScrollsBack();
      expect(to).not.toHaveBeenCalled();
      expect(at('a-view').scrollTop).toBe(300);
    });

    it('leaves a scroller the browser kept on the lines a reader looks at, as others came above them', () => {
      scroll('a-view', 0, 200);
      const next = list('adbc');
      reconciler.reconcile(document.body, shown, next);
      at('a-view').scrollTop = 250;
      giveScrollsBack();
      expect(at('a-view').scrollTop).toBe(250);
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
    giveScrollsBack();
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
    giveScrollsBack();
    scroll('terms-view', 0, 320);

    const append = proto.appendChild;
    vi.spyOn(proto, 'appendChild').mockImplementation(function (this: Element, node: Node) {
      // It was taken out before it is put in again, and a scroller out of the page stands nowhere.
      if (node instanceof Element) for (const element of node.querySelectorAll('*')) element.scrollTop = 0;
      return append.call(this, node);
    });
    reconciler.reconcile(document.body, page(layer), page());
    giveScrollsBack();
    vi.restoreAllMocks();

    expect(at('layer').parentElement).toBe(document.body);
    expect(at('terms-view').scrollTop).toBe(320);
    at('layer').remove();
  });
});

describe('a write no pass settles', () => {
  it('leaves nothing for the next one to give back', async () => {
    document.body.innerHTML = '';
    followScrolls();
    const reconciler = new Reconciler();
    reconciler.reconcile(document.body, null, list('abc'));
    scroll('c-view', 0, 300);
    reconciler.reconcile(document.body, list('abc'), list('abcd'));
    await Promise.resolve();
    scroll('c-view', 0, 40);
    const insert = proto.insertBefore;
    vi.spyOn(proto, 'insertBefore').mockImplementation(function (this: Element, node: Node, child: Node | null) {
      forget(node);
      return insert.call(this, node, child);
    });
    reconciler.reconcile(document.body, list('abcd'), list('dcab'));
    giveScrollsBack();
    vi.restoreAllMocks();
    expect(at('c-view').scrollTop).toBe(40);
  });
});

describe('a move of a page nothing was scrolled in', () => {
  it('is not counted in a later write, which moves nothing', async () => {
    vi.resetModules();
    const fresh = await import('./kept-scroll');
    const { Reconciler: Fresh } = await import('./reconciler');
    document.body.innerHTML = '';
    fresh.followScrolls();
    const reconciler = new Fresh();
    reconciler.reconcile(document.body, null, list('abc'));
    reconciler.reconcile(document.body, list('abc'), list('cab'));
    await Promise.resolve();
    scroll('c-view', 0, 300);
    reconciler.reconcile(document.body, list('cab'), list('cabd'));
    at('c-view').scrollTop = 0;
    fresh.giveScrollsBack();
    expect(at('c-view').scrollTop).toBe(0);
  });
});

describe('the page the server wrote', () => {
  it('keeps what a reader scrolled before the runtime listened', async () => {
    vi.resetModules();
    const fresh = await import('./kept-scroll');
    const { Reconciler: Fresh } = await import('./reconciler');
    document.body.innerHTML = '';
    const reconciler = new Fresh();
    reconciler.reconcile(document.body, null, list('abc'));
    at('c-view').scrollTop = 700;
    fresh.followScrolls();
    vi.spyOn(proto, 'insertBefore').mockImplementation(function (this: Element, node: Node, child: Node | null) {
      forget(node);
      return Node.prototype.insertBefore.call(this, node, child);
    });
    reconciler.reconcile(document.body, list('abc'), list('cab'));
    fresh.giveScrollsBack();
    vi.restoreAllMocks();
    expect(at('c-view').scrollTop).toBe(700);
  });
});
