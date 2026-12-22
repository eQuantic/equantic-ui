import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { StatefulComponent, StatelessComponent } from '../core/component';
import { PINNED_MARKER } from './markers';
import type { VisualNodeValue } from './nodes';
import { LOWEST_PINNED_LAYER, PINNED_LAYER, syncPinnedLayers } from './pinned-layers';
import { Box, BoxStyle, Column, InView, Pinned, Text } from './vocabulary';

/**
 * Which pinned header is over which (#2337): Photon's order (`EmitVisitor.EmitChildren`, a node's other children first
 * and its pinned ones after them), said as `z-index` once the page is written. The pages here are MOUNTED, so what is
 * read is what the lowering wrote and the pass set, and no header is told apart by a fixture's own attribute.
 * What the eye sees at the push-off is read in a browser: `tests/e2e/tests/field-guide-collapse.spec.ts`.
 */
describe('a pinned header is over the headers its siblings pin', () => {
  const nextFrame = () =>
    new Promise<void>((resolve) =>
      requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
    );
  const label = (text: string) => new Text(text, 'bodyM');
  const pinned = (name: string, options: Record<string, unknown> = {}) =>
    new Pinned(label(name), 0, options as never);
  const column = (...children: unknown[]) => {
    const node = new Column(0);
    for (const child of children) node.add(child as never);
    return node;
  };
  const section = (name: string, ...inside: unknown[]) =>
    column(pinned(name), label(`${name} rows`), ...inside);

  let content: () => unknown;
  let page: { redraw(): void };

  async function mount(build: () => unknown): Promise<void> {
    content = build;
    class Page extends StatefulComponent {
      build(): VisualNodeValue {
        return content() as VisualNodeValue;
      }
      redraw(): void {
        this.setState(() => {});
      }
    }
    const root = document.createElement('div');
    document.body.appendChild(root);
    const mounted = new Page();
    mounted.mount(root);
    page = mounted;
    await nextFrame();
  }

  /** The layer of the header that says `name`: what is written on it, or the one every header is lowered at. */
  const layer = (name: string): number => {
    const header = Array.from(document.querySelectorAll<HTMLElement>(`[${PINNED_MARKER}]`)).find(
      (h) => h.textContent === name,
    );
    if (!header) throw new Error(`no header says ${name}`);
    return header.style.zIndex === '' ? PINNED_LAYER : Number(header.style.zIndex);
  };

  beforeEach(() => {
    document.body.innerHTML = '';
  });
  afterEach(() => {
    document.body.innerHTML = '';
    syncPinnedLayers();
  });

  it('puts the bar over the header of every section, before it or after it', async () => {
    await mount(() => column(section('before'), pinned('bar'), section('after')));

    expect(layer('bar')).toBe(PINNED_LAYER);
    expect(layer('before')).toBe(PINNED_LAYER - 1);
    expect(layer('after')).toBe(PINNED_LAYER - 1);
  });

  it('goes one lower for each section a header is in', async () => {
    await mount(() =>
      column(pinned('bar'), section('outer', column(label('between'), section('inner')))),
    );

    expect([layer('bar'), layer('outer'), layer('inner')]).toEqual([100, 99, 98]);
  });

  it('leaves two headers of one parent on one layer, where the later is over the earlier', async () => {
    await mount(() => column(pinned('first'), pinned('second'), label('rows')));

    expect([layer('first'), layer('second')]).toEqual([100, 100]);
  });

  it('counts a bar a component builds, and one in a wrapper that draws no box', async () => {
    class Bar extends StatelessComponent {
      build(): VisualNodeValue {
        return pinned('built') as never;
      }
    }
    await mount(() =>
      column(
        column(new Bar(), section('under the built')),
        column(new InView(pinned('wrapped') as never, () => {}), section('under the wrapped')),
      ),
    );

    expect(layer('under the built')).toBe(99);
    expect(layer('wrapped')).toBe(100);
    expect(layer('under the wrapped')).toBe(99);
  });

  it('starts again inside a header, which is a stacking context', async () => {
    const inside = () => column(pinned('toolbar'), section('in the bar'));
    await mount(() => column(new Pinned(inside() as never, 0), label('rows')));

    expect(layer('toolbar')).toBe(100);
    expect(layer('in the bar')).toBe(99);
  });

  it('puts nothing under a floating header, which has a band of its own', async () => {
    await mount(() => column(pinned('floating', { float: true }), section('after')));

    expect(layer('after')).toBe(100);
  });

  it('never goes under what elevation lifts', async () => {
    const deep = (level: number): unknown =>
      level === 0 ? section('deepest') : section(`level ${level}`, deep(level - 1));
    await mount(() => deep(120));

    expect(layer('deepest')).toBe(LOWEST_PINNED_LAYER);
  });

  it('follows the page: the bar goes, and the section header is over everything again', async () => {
    let bar = true;
    await mount(() =>
      bar ? column(pinned('bar'), section('after')) : column(label('no bar'), section('after')),
    );
    expect(layer('after')).toBe(99);

    bar = false;
    page.redraw();
    await nextFrame();

    expect(layer('after')).toBe(100);
  });

  it('takes its layer off an element that is no header any more', async () => {
    let header = true;
    await mount(() =>
      column(
        pinned('bar'),
        header
          ? section('after')
          : column(new Box(new BoxStyle({ width: 10 }), label('a box now')), label('after rows')),
      ),
    );
    const element = Array.from(document.querySelectorAll<HTMLElement>(`[${PINNED_MARKER}]`)).find(
      (h) => h.textContent === 'after',
    )!;
    expect(element.style.zIndex).toBe('99');

    header = false;
    page.redraw();
    await nextFrame();

    expect(element.style.zIndex).toBe('');
  });
});
