import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { Reconciler } from '../dom/reconciler';
import { COLLAPSE_MARKER, PINNED_MARKER } from './markers';
import { installScrolledController, resetScrolledController, syncScrolledPinned } from './scrolled-pinned';
import { Box, BoxStyle, Pinned, Text } from './vocabulary';

/**
 * How far each collapsing header has collapsed (C# `Pinned.CollapseExtent`, #1558): the runtime's per-frame pass,
 * the one that already marks a header scrolled, writes `--eq-collapse` on the header from where it is DRAWN:
 * `clamp((Offset - drawnTop) / CollapseExtent, 0, 1)`, the boxes inside blending into their `Collapsed` look by it.
 * The header's rectangle is read against the surface it pins to, as `position: sticky` pins against it, and the
 * Offset from its computed `top` (`Offset - CollapseExtent`), which the lowering wrote.
 */
describe('a collapsing header publishes how far it has collapsed', () => {
  const VARIABLE = '--eq-collapse';
  const rect = (top: number, height: number): DOMRect =>
    ({ top, height, bottom: top + height, left: 0, right: 0, width: 0, x: 0, y: top, toJSON: () => ({}) }) as DOMRect;

  /** The page's own surface, and a header drawn wherever `drawn.top` says: a bar 200dp tall that collapses by 144. */
  const drawn = { top: 0 };
  const header = (offset = 0, extent = 144): HTMLElement => {
    const element = document.createElement('div');
    element.setAttribute(PINNED_MARKER, '1');
    element.setAttribute(COLLAPSE_MARKER, String(extent));
    element.style.top = `${offset - extent}px`;
    element.getBoundingClientRect = () => rect(drawn.top, 200);
    return element;
  };
  const fraction = (element: HTMLElement): string => element.style.getPropertyValue(VARIABLE);

  // The controller syncs once per frame, so a scroll is read after the frame that follows it.
  const frame = (): Promise<void> => new Promise((resolve) => requestAnimationFrame(() => resolve()));
  const scrollTo = async (top: number): Promise<void> => {
    drawn.top = top;
    document.dispatchEvent(new Event('scroll'));
    await frame();
  };

  beforeEach(() => {
    document.body.innerHTML = '';
    drawn.top = 0;
    Object.defineProperty(window, 'scrollY', { value: 0, configurable: true });
    installScrolledController();
  });

  afterEach(() => {
    resetScrolledController();
    vi.restoreAllMocks();
  });

  it('is nothing at rest, a half at half, and all of it once collapsed', async () => {
    const bar = header();
    document.body.append(bar);

    syncScrolledPinned();
    expect(fraction(bar)).toBe('0');
    await scrollTo(-72);
    expect(fraction(bar)).toBe('0.5');
    await scrollTo(-144);
    expect(fraction(bar)).toBe('1');
  });

  it('stays at its ends: pinned, released past its parent, or pulled past the start', async () => {
    const bar = header();
    document.body.append(bar);

    await scrollTo(-400);
    expect(fraction(bar), 'released by the end of its parent').toBe('1');
    await scrollTo(30);
    expect(fraction(bar), 'drawn below where it rests').toBe('0');
  });

  it('counts from the offset it pins at, which is its computed top and the extent', async () => {
    const bar = header(56);
    document.body.append(bar);

    await scrollTo(56);
    expect(fraction(bar), 'at rest, under the 56dp above it').toBe('0');
    await scrollTo(-16);
    expect(fraction(bar)).toBe('0.5');
    await scrollTo(-88);
    expect(fraction(bar)).toBe('1');
  });

  it("reads the header against the surface it pins to, which is its scroller's start and not the page's", async () => {
    const bar = header();
    const panel = document.createElement('div');
    panel.style.overflowY = 'auto';
    panel.getBoundingClientRect = () => rect(100, 400);
    panel.append(bar);
    document.body.append(panel);

    await scrollTo(100);
    expect(fraction(bar), 'drawn at the panel start').toBe('0');
    await scrollTo(28);
    expect(fraction(bar), '72dp above it').toBe('0.5');
  });

  it('writes the one number for the many scroll events of a frame, and nothing for a frame that moved nothing', async () => {
    const bar = header();
    document.body.append(bar);
    syncScrolledPinned();
    const write = vi.spyOn(bar.style, 'setProperty');

    drawn.top = -36;
    document.dispatchEvent(new Event('scroll'));
    drawn.top = -72;
    document.dispatchEvent(new Event('scroll'));
    document.dispatchEvent(new Event('scroll'));
    await frame();
    expect(write).toHaveBeenCalledTimes(1);
    expect(fraction(bar), 'the frame reads the header where the frame found it').toBe('0.5');

    document.dispatchEvent(new Event('scroll'));
    await frame();
    expect(write, 'a scroll that moved nothing wrote nothing').toHaveBeenCalledTimes(1);
  });

  it('writes the header that collapses and leaves every other header alone', async () => {
    const plain = document.createElement('div');
    plain.setAttribute(PINNED_MARKER, '1');
    document.body.append(plain);

    await scrollTo(-72);
    expect(fraction(plain)).toBe('');
  });

  // The controller was installed by a header with a scrolled style of its own, or a box that asked: a header that only
  // collapses must install it too, or its boxes never move.
  it('is tracked once a header that collapses is lowered', async () => {
    resetScrolledController();
    const lowered = new Pinned(new Box(new BoxStyle({ height: 200 })), 0, { collapseExtent: 144 }).render();
    const bar = document.createElement('div');
    for (const [name, value] of Object.entries(lowered.attributes)) if (typeof value === 'string') bar.setAttribute(name, value);
    bar.style.top = '-144px';
    bar.getBoundingClientRect = () => rect(drawn.top, 200);
    document.body.append(bar);

    await scrollTo(-72);
    expect(fraction(bar)).toBe('0.5');
  });

  it('keeps the value through a render of the page, which never wrote it', async () => {
    const tree = (label: string) =>
      new Pinned(new Box(new BoxStyle({ height: 200 }), new Text(label)), 0, { collapseExtent: 144 }).render();
    const page = document.createElement('div');
    document.body.append(page);
    const reconciler = new Reconciler();
    const first = tree('one');
    reconciler.reconcile(page, null, first);
    const bar = page.firstElementChild as HTMLElement;
    bar.getBoundingClientRect = () => rect(drawn.top, 200);

    await scrollTo(-72);
    expect(fraction(bar)).toBe('0.5');

    reconciler.reconcile(page, first, tree('two'));
    expect(page.firstElementChild, 'the same element, patched in place').toBe(bar);
    expect(bar.textContent).toContain('two');
    expect(fraction(bar), 'before the next scroll').toBe('0.5');

    await scrollTo(-144);
    expect(fraction(bar), 'and after it').toBe('1');
  });

  // The property is the runtime's, so the runtime takes it away too: left on a header the page rendered again without a
  // collapse, it would hand its boxes a fraction nothing publishes any more, where Photon hands them the one around it.
  it('drops the value once a render takes the collapse away, so its boxes take the one around it', async () => {
    const tree = (collapseExtent: number) =>
      new Pinned(new Box(new BoxStyle({ height: 200 }), new Text('bar')), 0, { collapseExtent }).render();
    const page = document.createElement('div');
    document.body.append(page);
    const reconciler = new Reconciler();
    const collapsing = tree(144);
    reconciler.reconcile(page, null, collapsing);
    const bar = page.firstElementChild as HTMLElement;
    bar.getBoundingClientRect = () => rect(drawn.top, 200);

    await scrollTo(-72);
    expect(fraction(bar)).toBe('0.5');

    reconciler.reconcile(page, collapsing, tree(0));
    expect(page.firstElementChild, 'the same element, patched in place').toBe(bar);
    expect(bar.hasAttribute(COLLAPSE_MARKER), 'the lowering wrote no collapse').toBe(false);

    await scrollTo(-100);
    expect(fraction(bar)).toBe('');
  });
});
