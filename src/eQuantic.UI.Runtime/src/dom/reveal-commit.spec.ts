/**
 * When an ask is answered (#676): after the write of the render the same handler asked for, whichever of the two came first,
 * and at once with none on its way. Driven through a page, as an app is.
 */
import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import * as afterWrites from '../shared/after-write';
import { GlobalKey } from '../shared/components/GlobalKey';
import { photonTheme } from '../shared/design-system.generated';
import { KEY_MARKER } from '../shared/key-marks';
import { setPhotonTheme } from '../shared/photon-context';
import { Column, Text } from '../shared/vocabulary';

setPhotonTheme(photonTheme);

const settled = async () => {
  for (let turn = 0; turn < 5; turn++) await new Promise((resolve) => setTimeout(resolve, 0));
};
/** Waits until `holds` stops failing: how long the turns of an answer take is the machine's. */
const until = (holds: () => void) => vi.waitFor(holds, { timeout: 5000, interval: 5 });

const key = new GlobalKey('step');

class Steps extends StatefulComponent {
  more = false;
  /** Lines that carry a key, each with where it stands on the page. */
  lines: [GlobalKey, number][] = [];
  build() {
    const column = new Column();
    for (const [line, top] of this.lines) {
      const text = new Text(`${top}`, 'bodyM', photonTheme.textPrimary);
      text.globalKey = line;
      column.add(text);
    }
    column.add(new Text('the first step', 'bodyM', photonTheme.textPrimary));
    if (this.more) {
      const step = new Text('the next step', 'bodyM', photonTheme.textPrimary);
      step.globalKey = key;
      column.add(step);
    }
    return column;
  }
}

/** What stood under the key each time something scrolled to it. */
let shown: (string | null)[] = [];
/** Where the page was sent, each time. */
let tops: number[] = [];
let steps: Steps;
/** A second tree in the page. */
let other: Steps;

// The module the first ask downloads, which takes this runner longer than the turns a case waits.
beforeAll(() => import('./reveal'));

beforeEach(async () => {
  shown = [];
  tops = [];
  document.body.innerHTML = '<div id="app"></div><div id="other"></div>';
  Object.defineProperty(document, 'scrollingElement', {
    configurable: true,
    value: document.documentElement,
  });
  Object.defineProperty(document.documentElement, 'scrollHeight', {
    configurable: true,
    value: 5000,
  });
  Element.prototype.getClientRects = () => [new DOMRect(0, 900, 100, 50)] as unknown as DOMRectList;
  Element.prototype.getBoundingClientRect = function (this: Element) {
    return new DOMRect(0, Number(this.textContent) || 900, 100, 50);
  };
  Element.prototype.scrollTo = function (to: ScrollToOptions) {
    tops.push(to.top!);
    shown.push(document.querySelector(`[${KEY_MARKER}]`)?.textContent ?? null);
  } as typeof Element.prototype.scrollTo;
  steps = new Steps();
  steps.mount(document.getElementById('app')!);
  other = new Steps();
  other.mount(document.getElementById('other')!);
  await settled();
});

afterEach(() => {
  steps.unmount();
  other.unmount();
  document.body.innerHTML = '';
});

/** A handler's `SetState`. */
const set = (change: () => void, page: Steps = steps) =>
  (page as unknown as { setState(change: () => void): void }).setState(change);
const add = () => set(() => (steps.more = true));

describe('an ask to bring a node into view', () => {
  it('shows the node the same handler adds, when it asks after the state is set', async () => {
    add();
    key.ensureVisible('start');
    await until(() => expect(shown).toEqual(['the next step']));
  });

  it('and when it asks before', async () => {
    key.ensureVisible('start');
    add();
    await until(() => expect(shown).toEqual(['the next step']));
  });

  it('is answered with no render on its way', async () => {
    add();
    await settled();
    expect(shown).toEqual([]);
    key.ensureVisible('start');
    await until(() => expect(shown).toEqual(['the next step']));
  });

  it('is answered in the order it was made, of two trees too', async () => {
    const [first, second, third] = [new GlobalKey(), new GlobalKey(), new GlobalKey()];
    set(
      () =>
        (steps.lines = [
          [first, 1000],
          [third, 3000],
        ]),
    );
    set(() => (other.lines = [[second, 2000]]), other);
    await settled();
    for (const each of [first, second, third]) each.ensureVisible('start');
    await until(() => expect(tops).toEqual([3000]));
  });

  it('is answered where a tree still holds the key when another let it go', async () => {
    const shared = new GlobalKey();
    set(() => (steps.lines = [[shared, 1000]]));
    await settled();
    set(() => (other.lines = [[shared, 2000]]), other);
    await settled();
    set(() => (other.lines = []), other);
    await settled();
    shared.ensureVisible('start');
    await until(() => expect(tops).toEqual([1000]));
  });

  it('is answered once', async () => {
    add();
    key.ensureVisible('start');
    key.ensureVisible('start');
    await settled();
    set(() => {});
    await settled();
    expect(shown).toHaveLength(1);
  });

  it('waits for the write once for all the asks of a tree', async () => {
    // A key of its own: the pages of the cases before still hold theirs, and an ask of it reaches them all.
    const line = new GlobalKey();
    set(() => (steps.lines = [[line, 1000]]));
    await settled();
    const waits = vi.spyOn(afterWrites, 'afterWrite');
    const waited = async (asks: number) => {
      waits.mockClear();
      for (let ask = 0; ask < asks; ask++) line.ensureVisible('start');
      // Behind the downloads the asks began, each of which comes in its own time.
      await import('./reveal');
      await settled();
      return waits.mock.calls.length;
    };
    const ofOne = await waited(1);
    expect(ofOne).toBeGreaterThan(0);
    expect(await waited(3)).toBe(ofOne);
    waits.mockRestore();
  });
});
