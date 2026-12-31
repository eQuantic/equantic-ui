/**
 * A scroll view asked to stand where what it holds is not all there yet (#2854): a `LayoutBuilder` builds a pass after the
 * one that wrote its box, and a custom layout has its size once its delegate ran. The unit environment lays nothing out, so
 * the browser's part is played: each text says how tall it is, a box is as tall as the texts in it, and an offset past the
 * end stops there. What the browsers do themselves is `scroll-view-place.spec.ts`, in the end-to-end suite.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { CustomMultiChildLayout } from './custom-layout-nodes';
import { LayoutBuilder } from './layout-builder-node';
import { MultiChildLayoutDelegate } from './layout-delegates';
import type { VisualNodeValue } from './nodes';
import { BoxConstraints, Point, ScrollRequest, Size } from './value-types';
import { Column, LayoutId, Pressable, ScrollView, Text } from './vocabulary';

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

const VIEWPORT = 200;
/** How wide every box is given. */
let across = 300;
/** How far each scroller is, as the browser would hold it. */
const offsets = new WeakMap<Element, number>();

/** How tall what an element holds is. A custom layout not laid out yet has the size of none of its children. */
function heightOf(element: Element): number {
  if (element.hasAttribute('data-eq-custom-layout')) return parseFloat((element as HTMLElement).style.height) || 0;
  if (element.childElementCount > 0) return [...element.children].reduce((sum, child) => sum + heightOf(child), 0);
  return Number(element.textContent) || 0;
}

const reach = (view: Element) => Math.max(0, heightOf(view) - VIEWPORT);

beforeEach(() => {
  across = 300;
  document.body.innerHTML = '';
  vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(VIEWPORT);
  vi.spyOn(Element.prototype, 'scrollTop', 'get').mockImplementation(function (this: Element) {
    return Math.min(offsets.get(this) ?? 0, reach(this));
  });
  vi.spyOn(Element.prototype, 'scrollTop', 'set').mockImplementation(function (this: Element, to: number) {
    offsets.set(this, Math.min(to, reach(this)));
  });
  vi.spyOn(HTMLElement.prototype, 'getBoundingClientRect').mockImplementation(function (this: HTMLElement) {
    // Under size containment, a box sized by content is as tall as it is told, and as wide as its parent.
    const contained = this.style.getPropertyValue('contain') === 'size';
    const intrinsic = parseFloat(this.style.getPropertyValue('contain-intrinsic-size').split(' ')[1] ?? '0') || 0;
    const height = contained ? intrinsic : heightOf(this);
    return { width: across, height, top: 0, left: 0, right: across, bottom: height, x: 0, y: 0, toJSON: () => ({}) } as DOMRect;
  });
});

afterEach(() => vi.restoreAllMocks());

const tall = (height: number) => new Text(String(height), 'label') as unknown as VisualNodeValue;
const column = (...children: unknown[]): VisualNodeValue => {
  const made = new Column(0);
  for (const child of children) made.add(child as never);
  return made as unknown as VisualNodeValue;
};
const builder = (build: (room: BoxConstraints) => VisualNodeValue) => new LayoutBuilder(build as never) as unknown as VisualNodeValue;

interface Config {
  offset?: number;
  request?: ScrollRequest;
  offsetCorrection?: number;
  /** What the press around the view is: a tree's item is a `div` and any other a `button`, so a view whose press becomes
   * one is written in another element. */
  role?: 'treeItem';
}

/** A page of one scroll view, over what `content` answers at each build. */
class Page extends StatefulComponent {
  constructor(readonly content: () => VisualNodeValue, readonly config: Config) {
    super();
  }

  change(edit: () => void): void {
    this.setState(edit);
  }

  build(): VisualNodeValue {
    const { role, offset = 0, request = null, offsetCorrection = null } = this.config;
    const scroller = new ScrollView(
      this.content() as never,
      'vertical',
      undefined,
      VIEWPORT,
      offsetCorrection,
      offset,
      request,
    );
    return column(new Pressable(scroller, () => undefined, 'Read', null, false, null, role));
  }
}

const mount = (content: () => VisualNodeValue, config: Config): Page => {
  const container = document.createElement('div');
  document.body.append(container);
  const page = new Page(content, config);
  page.mount(container);
  return page;
};
const view = () => document.querySelector<HTMLElement>('[data-eq-scroll]')!;
const request = (offset: number, version = 1) => Object.assign(new ScrollRequest(version), { offset });

/** Its one child, as tall as it is. */
class Alone extends MultiChildLayoutDelegate {
  override layout(constraints: BoxConstraints): Size {
    const child = this.layoutChild(0, new BoxConstraints(0, constraints.maxWidth));
    this.positionChild(0, new Point(0, 0));
    return new Size(constraints.maxWidth, child.height);
  }
}

describe('a scroll view over what is not all there yet', () => {
  it('opens at its offset once the builder built', async () => {
    mount(() => builder(() => tall(2400)), { offset: 500 });
    await nextFrame();
    expect(view().scrollTop).toBe(500);
  });

  it('honours a request of its first frame once the builder built', async () => {
    mount(() => builder(() => tall(2400)), { request: request(500) });
    await nextFrame();
    expect(view().scrollTop).toBe(500);
  });

  it('waits for a builder inside the builder too', async () => {
    mount(() => builder(() => column(tall(300), builder(() => tall(2400)))), { offset: 500 });
    await nextFrame();
    await nextFrame();
    expect(view().scrollTop).toBe(500);
  });

  it('waits for a custom layout to have its size', async () => {
    mount(() => {
      const layout = new CustomMultiChildLayout(new Alone());
      layout.add(new LayoutId(0, tall(2400) as never));
      return layout as unknown as VisualNodeValue;
    }, { offset: 500 });
    await nextFrame();
    expect(view().scrollTop).toBe(500);
  });

  it('goes to the end of a custom layout that grew in the pass that asks for it', async () => {
    let height = 300;
    const config: { request?: ScrollRequest } = { request: request(500, 1) };
    const page = mount(() => {
      const layout = new CustomMultiChildLayout(new Alone());
      layout.add(new LayoutId(0, tall(height) as never));
      return layout as unknown as VisualNodeValue;
    }, config);
    await nextFrame();
    expect(view().scrollTop, 'the end of what it holds').toBe(100);
    page.change(() => {
      height = 2400;
      config.request = request(2200, 2);
    });
    await nextFrame();
    expect(view().scrollTop, 'the end of what it holds now').toBe(2200);
  });

  it('waits for a builder that builds again for the room of the pass that asks', async () => {
    const config: { request?: ScrollRequest } = { request: request(500, 1) };
    // In a narrower room the same words take more lines.
    const page = mount(() => builder((room) => tall(room.maxWidth < 300 ? 2400 : 300)), config);
    await nextFrame();
    expect(view().scrollTop, 'the end of what it holds').toBe(100);
    page.change(() => {
      across = 200;
      config.request = request(2200, 2);
    });
    await nextFrame();
    expect(view().scrollTop, 'the end of what it holds in that room').toBe(2200);
  });

  it('stays at the end of content that is all there, and does not follow it when more comes', async () => {
    let height = 300;
    const page = mount(() => tall(height), { offset: 500 });
    await nextFrame();
    expect(view().scrollTop, 'the end of what it holds').toBe(100);
    page.change(() => (height = 2400));
    await nextFrame();
    expect(view().scrollTop, 'where it stands').toBe(100);
  });

  it('stays at the end of what the builder built, and does not follow it when more comes', async () => {
    let height = 300;
    const page = mount(() => builder(() => tall(height)), { offset: 500 });
    await nextFrame();
    expect(view().scrollTop, 'the end of what it holds').toBe(100);
    page.change(() => (height = 2400));
    await nextFrame();
    expect(heightOf(view()), 'the builder built again').toBe(2400);
    expect(view().scrollTop, 'where it stands').toBe(100);
  });

  it('leaves a reader where they went before the builder built', async () => {
    mount(() => column(tall(300), builder(() => tall(2400))), { offset: 500 });
    await Promise.resolve();
    await Promise.resolve();
    expect(view().scrollTop, 'as far as it goes for now').toBe(100);
    view().scrollTop = 40;
    view().dispatchEvent(new Event('scroll'));
    await nextFrame();
    expect(heightOf(view()), 'the builder built').toBe(2700);
    expect(view().scrollTop).toBe(40);
  });

  it('goes back where it stood in another element, once what is new in it was built', async () => {
    let content = () => tall(2400);
    const config: Config = { offset: 500 };
    const page = mount(() => content(), config);
    await nextFrame();
    const before = view();
    expect(before.scrollTop).toBe(500);
    page.change(() => {
      content = () => column(tall(300), builder(() => tall(2400)));
      config.role = 'treeItem';
    });
    for (let turn = 0; view() === before && turn < 20; turn++) await Promise.resolve();
    expect(view(), 'another element').not.toBe(before);
    await Promise.resolve();
    await Promise.resolve();
    expect(view().scrollTop, 'as far as it goes for now').toBe(100);
    view().dispatchEvent(new Event('scroll'));
    await nextFrame();
    expect(heightOf(view()), 'the builder built').toBe(2700);
    expect(view().scrollTop).toBe(500);
  });

  it('is moved by a correction from where it is going, and not from where it waits', async () => {
    const config: Config = { offset: 500, offsetCorrection: 0 };
    // The inner builder builds a pass after the outer one: the correction comes in between.
    const page = mount(() => {
      const inner = builder(() => tall(2400));
      return column(tall(300), builder(() => {
        config.offsetCorrection = 80;
        return inner;
      }));
    }, config);
    await nextFrame();
    page.change(() => undefined);
    await nextFrame();
    expect(heightOf(view()), 'the builders built').toBe(2700);
    expect(view().scrollTop).toBe(580);
  });

  it('is not taken from where it was asked to stand by the event of its own scroll', async () => {
    mount(() => column(tall(300), builder(() => tall(2400))), { offset: 500 });
    await Promise.resolve();
    await Promise.resolve();
    view().dispatchEvent(new Event('scroll'));
    await nextFrame();
    expect(view().scrollTop).toBe(500);
  });
});
