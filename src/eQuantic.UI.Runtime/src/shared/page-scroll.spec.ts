import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatelessComponent } from '../core/component';
import { LayoutHost, type LayoutClass } from '../core/layout-host';
import type { VisualNodeValue } from './nodes';
import { photonTheme } from './design-system.generated';
import { setPhotonTheme } from './photon-context';
import { Row, ScrollView, Text, type VisualNode } from './vocabulary';

setPhotonTheme(photonTheme);

/**
 * What a navigation does to a scroll view (#2641). Where one stands is its position's, and a page's positions are its
 * own: the sidebar each page builds is a view of that page and starts at its own offset, though the reconciler hands the
 * next page the same element. A layout's positions outlive its pages, so a sidebar that keeps its place is the layout's.
 */
describe('a scroll view across a navigation', () => {
  beforeEach(() => {
    vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(200);
  });
  afterEach(() => {
    vi.restoreAllMocks();
    document.body.innerHTML = '';
  });

  /** A row of `first` and `second`. */
  const row = (first: VisualNode, second: VisualNode): Row => {
    const node = new Row(0);
    node.add(first);
    node.add(second);
    return node;
  };
  const sidebar = (): ScrollView => new ScrollView(new Text('sidebar', 'bodyM'));

  const host = (): HTMLElement => {
    const root = document.createElement('div');
    document.body.append(root);
    return root;
  };
  /** The sidebar's element, the row's first child. */
  const sidebarIn = (root: HTMLElement): HTMLElement => root.firstElementChild!.firstElementChild as HTMLElement;
  /** The sidebar the reader scrolled to 300, once the pass's commit has run. */
  const scrolled = async (root: HTMLElement): Promise<HTMLElement> => {
    await Promise.resolve();
    const view = sidebarIn(root);
    view.scrollTop = 300;
    view.dispatchEvent(new Event('scroll'));
    return view;
  };

  it('starts the next page\'s own at its start, in the element it takes over', async () => {
    class First extends StatelessComponent {
      build(): VisualNodeValue {
        return row(sidebar(), new Text('first', 'bodyM'));
      }
    }
    class Second extends StatelessComponent {
      build(): VisualNodeValue {
        return row(sidebar(), new Text('second', 'bodyM'));
      }
    }
    const root = host();
    const first = new First();
    first.mount(root);
    const view = await scrolled(root);

    new Second().mountReconcile(root, first.getCurrentTree());
    first.disposeQuietly();
    await Promise.resolve();

    expect(root.textContent).toContain('second');
    expect(sidebarIn(root), 'the reconciler keeps the element').toBe(view);
    expect(view.scrollTop).toBe(0);
  });

  it('leaves a layout\'s where it stands', async () => {
    class Page extends StatelessComponent {
      constructor(private readonly name: string) {
        super();
      }
      build(): VisualNodeValue {
        return new Text(this.name, 'bodyM');
      }
    }
    class Layout extends StatelessComponent {
      constructor(private readonly body: VisualNode) {
        super();
      }
      build(): VisualNodeValue {
        return row(sidebar(), this.body);
      }
    }
    const root = host();
    const layout = new LayoutHost(Layout as unknown as LayoutClass, new Page('first'));
    layout.mount(root);
    const view = await scrolled(root);

    layout.show(new Page('second'));
    await Promise.resolve();

    expect(root.textContent).toContain('second');
    expect(sidebarIn(root)).toBe(view);
    expect(view.scrollTop).toBe(300);
  });
});
