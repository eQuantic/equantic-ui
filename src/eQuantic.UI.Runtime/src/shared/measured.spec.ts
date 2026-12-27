/**
 * The client half of the C# `Measured`: the size its child was laid out at, the first included, and again only when it
 * changes. happy-dom lays nothing out, so the computed size and the observer are stubs the test drives; that a browser
 * computes these numbers, and reports a resize before it paints, is the e2e's to prove (tasks 6.2 and 6.3).
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { lowerVisualNode, type LoweringContext } from './lowering';
import { commitMeasured, releaseDetachedMeasured } from './measured';
import './measured-node';
import type { HtmlNode } from '../core/types';
import type { VisualNodeValue } from './nodes';
import { photonTheme } from './design-system.generated';
import { effectiveStyle } from './style-atomizer';
import { rendersOfOnePage } from './test-positions';
import type { Size } from './value-types';

function context(): LoweringContext {
  return { textPrimary: photonTheme.textPrimary } as LoweringContext;
}

const box = (style: Record<string, unknown> = {}) => ({ nodeKind: 'box', style });

function measured(onChanged: (size: Size) => void, child: unknown = box()): VisualNodeValue {
  return { nodeKind: 'measured', child, onChanged } as unknown as VisualNodeValue;
}

/** What the browser computes for each element, as `getComputedStyle` answers it. */
const computed = new Map<Element, Partial<CSSStyleDeclaration>>();

const observers: { target?: Element; targets: Element[]; deliver: () => void }[] = [];

/** Renders one page again and again, each pass writing its marker on the one element, as the reconciler does. */
function page(): { element: HTMLElement; write: (node: VisualNodeValue) => HtmlNode } {
  const render = rendersOfOnePage();
  const element = document.createElement('div');
  document.body.append(element);
  return {
    element,
    write: (node) => {
      const lowered = render(() => lowerVisualNode(node, context()));
      mark(element, lowered);
      return lowered;
    },
  };
}

/** Writes the marker a lowered node carries onto the element it stands for; a node with none leaves it bare. */
function mark(element: HTMLElement, lowered: HtmlNode): void {
  const id = lowered.attributes['data-eq-measured'];
  if (id === undefined) element.removeAttribute('data-eq-measured');
  else element.setAttribute('data-eq-measured', id);
}

const nextFrame = () => new Promise<void>((resolve) => requestAnimationFrame(() => resolve()));

function sizes(into: [number, number][]): (size: Size) => void {
  return (size) => into.push([size.width, size.height]);
}

describe('Measured reports the size its child was laid out at', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    computed.clear();
    observers.length = 0;
    vi.spyOn(window, 'getComputedStyle').mockImplementation(
      (element) => (computed.get(element) ?? { width: 'auto', height: 'auto' }) as CSSStyleDeclaration,
    );
    vi.stubGlobal(
      'ResizeObserver',
      class {
        private readonly entry: (typeof observers)[number];
        constructor(callback: ResizeObserverCallback) {
          this.entry = { targets: [], deliver: () => callback([], this as unknown as ResizeObserver) };
          observers.push(this.entry);
        }
        observe(target: Element) {
          this.entry.target ??= target;
          this.entry.targets.push(target);
        }
        unobserve(target: Element) {
          this.entry.targets = this.entry.targets.filter((other) => other !== target);
        }
        disconnect() {
          this.entry.target = undefined;
          this.entry.targets = [];
        }
      },
    );
  });

  afterEach(() => {
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  it('the first size too, then a change, and nothing for a build that changed nothing', () => {
    const seen: [number, number][] = [];
    const { element, write } = page();
    computed.set(element, { width: '200px', height: '100px' });

    write(measured(sizes(seen)));
    commitMeasured();
    expect(seen).toEqual([[200, 100]]);

    computed.set(element, { width: '200px', height: '260px' });
    observers[0].deliver();
    expect(seen).toEqual([
      [200, 100],
      [200, 260],
    ]);

    write(measured(sizes(seen)));
    commitMeasured();
    observers[0].deliver();
    expect(seen).toEqual([
      [200, 100],
      [200, 260],
    ]);
    expect(observers).toHaveLength(1);
  });

  it('a change of width alone, told to the callback the latest pass handed', () => {
    const first: [number, number][] = [];
    const second: [number, number][] = [];
    const { element, write } = page();
    computed.set(element, { width: '200px', height: '100px' });
    write(measured(sizes(first)));
    commitMeasured();

    write(measured(sizes(second)));
    commitMeasured();
    computed.set(element, { width: '320px', height: '100px' });
    observers[0].deliver();

    expect(first).toEqual([[200, 100]]);
    expect(second).toEqual([[320, 100]]);
  });

  it('the laid-out size: a fraction is kept and a transform around it is left out', () => {
    const seen: [number, number][] = [];
    const { element, write } = page();
    computed.set(element, { width: '200.5px', height: '100.5px' });
    // What the other two readings of the same element answer: rounded, and scaled by `scale(0.5)`.
    Object.defineProperty(element, 'offsetWidth', { value: 201, configurable: true });
    Object.defineProperty(element, 'offsetHeight', { value: 101, configurable: true });
    element.getBoundingClientRect = () => ({ width: 100.25, height: 50.25 }) as DOMRect;

    write(measured(sizes(seen)));
    commitMeasured();

    expect(seen).toEqual([[200.5, 100.5]]);
  });

  /** The element of a `Measured` as a stretching column lays it out, 590 wide, holding `inner` as its child. */
  function stretched(inner: HTMLElement): { seen: [number, number][]; element: HTMLElement; pass: () => void } {
    const seen: [number, number][] = [];
    const { element, write } = page();
    computed.set(element, { width: '590px', height: '100px', display: 'block' });
    element.append(inner);
    const pass = () => {
      write(measured(sizes(seen)));
      commitMeasured();
    };
    pass();
    return { seen, element, pass };
  }

  function drawn(style: Partial<CSSStyleDeclaration>, ...children: HTMLElement[]): HTMLElement {
    const element = document.createElement('div');
    element.append(...children);
    computed.set(element, { display: 'block', boxSizing: 'border-box', ...style });
    return element;
  }

  it('the size of a child narrower than the column it stands in, and not of the div around it', async () => {
    const child = drawn({ width: '200px', height: '100px' });
    const { seen, element } = stretched(child);
    expect(seen).toEqual([[200, 100]]);

    // The column is made narrower, and the child is as wide as it was.
    computed.set(element, { width: '400px', height: '100px', display: 'block' });
    observers[0].deliver();
    expect(seen).toEqual([[200, 100]]);

    computed.set(child, { width: '240px', height: '100px', display: 'block', boxSizing: 'border-box' });
    await nextFrame();
    expect(observers[0].targets).toContain(child);
    observers[0].deliver();
    expect(seen).toEqual([
      [200, 100],
      [240, 100],
    ]);
  });

  it('the padding and the border of a child whose width does not count them', () => {
    const { seen } = stretched(
      drawn({
        width: '200px',
        height: '100px',
        boxSizing: 'content-box',
        paddingLeft: '10px',
        paddingRight: '6px',
        borderLeftWidth: '1px',
        borderRightWidth: '1px',
        paddingTop: '4px',
        paddingBottom: '0px',
        borderTopWidth: '0px',
        borderBottomWidth: '2px',
      }),
    );
    expect(seen).toEqual([[218, 106]]);
  });

  it('the size of the box inside a child that draws none, and of the arm that is shown', () => {
    const hidden = drawn({ display: 'none', width: '320px', height: '90px' });
    const shown = drawn({ width: '200px', height: '100px' });
    const contents = { display: 'contents', width: 'auto', height: 'auto' };
    const { seen, pass } = stretched(drawn(contents, drawn(contents, hidden), drawn(contents, shown)));
    expect(seen).toEqual([[200, 100]]);

    // The window crossed a breakpoint: the other arm is shown, and nothing was built.
    computed.set(hidden, { display: 'block', boxSizing: 'border-box', width: '320px', height: '90px' });
    computed.set(shown, { display: 'none', width: '200px', height: '100px' });
    observers[0].deliver();
    expect(seen).toEqual([
      [200, 100],
      [320, 90],
    ]);

    pass();
    expect(seen).toHaveLength(2);
  });

  it('the size of the div around a child that has none of its own, a run of words', () => {
    const { seen } = stretched(drawn({ display: 'inline', width: 'auto', height: 'auto' }));
    expect(seen).toEqual([[590, 100]]);
  });

  it('the size of the element a build put in the place of the child', async () => {
    const { seen, element } = stretched(drawn({ width: '200px', height: '100px' }));
    await nextFrame();
    const next = drawn({ width: '260px', height: '100px' });

    // The child built itself again, and no pass drew the Measured: the element that left is what is heard of.
    element.replaceChildren(next);
    observers[0].deliver();

    expect(seen).toEqual([
      [200, 100],
      [260, 100],
    ]);
    // Observed inside the observer's own callback, an element as deep as the one it heard is an error on the page:
    // `ResizeObserver loop completed with undelivered notifications` (seen in Chromium and in Firefox).
    expect(observers[0].targets).toEqual([element]);
    await nextFrame();
    expect(observers[0].targets).toEqual([element, next]);
  });

  it('nothing of a child whose stated size is no size, in a part of the page not displayed', () => {
    const child = drawn({ width: '200px', height: '100px' });
    const { seen, element } = stretched(child);

    // Not displayed, a length a style states computes to itself, laid out or not.
    computed.set(element, { width: 'auto', height: 'auto', display: 'block' });
    computed.set(child, { width: '300px', height: '100px', display: 'block', boxSizing: 'border-box' });
    observers[0].deliver();

    expect(seen).toEqual([[200, 100]]);
  });

  it('nothing of a box that is not displayed, and nothing of one that comes back as it was', () => {
    const seen: [number, number][] = [];
    const { element, write } = page();
    computed.set(element, { width: '200px', height: '100px' });
    write(measured(sizes(seen)));
    commitMeasured();

    computed.set(element, { width: 'auto', height: 'auto' });
    observers[0].deliver();
    computed.set(element, { width: '200px', height: '100px' });
    observers[0].deliver();

    expect(seen).toEqual([[200, 100]]);
  });

  it('nothing of a filling box not displayed, which computes to the percentage it states', () => {
    const seen: [number, number][] = [];
    const { element, write } = page();
    computed.set(element, { width: '100%', height: '100%' });

    write(measured(sizes(seen), box({ width: { kind: 'fill', value: 0 }, height: { kind: 'fill', value: 0 } })));
    commitMeasured();

    expect(seen).toEqual([]);
  });

  it('an empty box that is laid out, 0 tall', () => {
    const seen: [number, number][] = [];
    const { element, write } = page();
    computed.set(element, { width: '200px', height: '0px' });

    write(measured(sizes(seen)));
    commitMeasured();

    expect(seen).toEqual([[200, 0]]);
  });

  it('from the pass that wrote it, after the write', async () => {
    const seen: [number, number][] = [];
    const render = rendersOfOnePage();
    const lowered = render(() => lowerVisualNode(measured(sizes(seen)), context()));
    // The element arrives the way a rendered one does: after the pass returned.
    const element = document.createElement('div');
    mark(element, lowered);
    computed.set(element, { width: '200px', height: '100px' });
    document.body.append(element);
    expect(seen).toEqual([]);

    await Promise.resolve();

    expect(seen).toEqual([[200, 100]]);
  });

  it('the same position on another element says nothing of a size it already told', () => {
    const seen: [number, number][] = [];
    const { element, write } = page();
    computed.set(element, { width: '200px', height: '100px' });
    write(measured(sizes(seen)));
    commitMeasured();
    element.remove();

    const next = document.createElement('div');
    document.body.append(next);
    computed.set(next, { width: '200px', height: '100px' });
    mark(next, write(measured(sizes(seen))));
    element.removeAttribute('data-eq-measured');
    commitMeasured();

    expect(seen).toEqual([[200, 100]]);
    expect(observers[1].target).toBe(next);
  });

  it('a callback that throws costs its own report, and the next box still hears its size', () => {
    const reported = vi.fn();
    vi.stubGlobal('reportError', reported);
    const seen: [number, number][] = [];
    const refused = new Error('the app threw');
    const column = {
      nodeKind: 'column',
      children: [measured(() => { throw refused; }), measured(sizes(seen))],
    } as unknown as VisualNodeValue;
    const lowered = rendersOfOnePage()(() => lowerVisualNode(column, context()));
    for (const child of lowered.children) {
      const element = document.createElement('div');
      document.body.append(element);
      computed.set(element, { width: '200px', height: '100px' });
      mark(element, child);
    }

    commitMeasured();

    expect(seen).toEqual([[200, 100]]);
    expect(reported).toHaveBeenCalledExactlyOnceWith(refused);
  });

  it('lets go of an element that left the document', () => {
    const { element, write } = page();
    computed.set(element, { width: '200px', height: '100px' });
    write(measured(() => {}));
    commitMeasured();
    expect(observers[0].target).toBe(element);

    element.remove();
    releaseDetachedMeasured();

    expect(observers[0].target).toBeUndefined();
  });

  it("a Measured that takes another's element reports its own first size, and lets the other go", () => {
    const before: [number, number][] = [];
    const after: [number, number][] = [];
    const render = rendersOfOnePage();
    const element = document.createElement('div');
    document.body.append(element);
    computed.set(element, { width: '200px', height: '100px' });
    mark(element, render(() => lowerVisualNode(measured(sizes(before)), context())));
    commitMeasured();

    // Another position, handed the same element: the same page draws the node one level down.
    const column = { nodeKind: 'column', children: [measured(sizes(after))] } as unknown as VisualNodeValue;
    mark(element, render(() => lowerVisualNode(column, context())).children[0]);
    commitMeasured();

    expect(before).toEqual([[200, 100]]);
    expect(after).toEqual([[200, 100]]);
    expect(observers[0].target).toBeUndefined();
    expect(observers[1].target).toBe(element);
  });

  it("is a div that passes its child's fill and cap through, marked, and no target of the pointer", () => {
    const filling = box({ width: { kind: 'fill', value: 0 }, maxWidth: { kind: 'fixed', value: 320 } });
    const lowered = lowerVisualNode(measured(() => {}, filling), context());

    expect(lowered.tag).toBe('div');
    expect(effectiveStyle(lowered)).toContain('width: 100%');
    expect(effectiveStyle(lowered)).toContain('max-width: 320px');
    expect(effectiveStyle(lowered)).not.toContain('pointer-events');
    expect(effectiveStyle(lowered)).not.toContain('height');
    expect(lowered.attributes['data-eq-measured']).toBeTruthy();
    expect(lowered.children).toHaveLength(1);
  });
});
