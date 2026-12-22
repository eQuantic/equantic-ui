/**
 * The mode the app draws in, as the page's frame answers it (#2613): the app's choice while it has one, the system's
 * otherwise, light until a page that follows the system settles. What shows it builds when it moves, whoever moved it,
 * and nothing else does.
 */
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { EscapeHatchPage, StatefulComponent, StatelessComponent } from '../core/component';
import { LayoutHost } from '../core/layout-host';
import { Component, type HtmlNode, type RenderContext } from '../core/types';
import { componentLowerings } from '../shared/lowered-records';
import type { VisualNodeValue } from '../shared/nodes';
import { setPhotonDensity, type ComponentContext } from '../shared/photon-context';
import { Column, Text } from '../shared/vocabulary';
import { appMode, chooseAppMode, forgetAppMode, settleAppMode } from './app-mode';
import { pageServed } from './test-app-mode';

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));
const root = document.documentElement;

afterEach(() => {
  forgetAppMode();
  root.removeAttribute('data-theme');
  root.style.colorScheme = '';
});

describe("the frame's answer for the mode", () => {
  it('is light until a page that follows the system settles, and the browser is not asked before', () => {
    const system = pageServed('light dark', true);

    expect(appMode()).toBe('light');
    expect(system.asked).toBe(0);
  });

  it("answers the system's once the page settles, and tells the page, since it was built light", () => {
    const system = pageServed('light dark', true);
    const changed = vi.fn();

    expect(settleAppMode(changed)).toBe(true);
    expect(changed).toHaveBeenCalledTimes(1);
    expect(appMode()).toBe('dark');
    expect(system.asked).toBe(1);
  });

  it('tells the page nothing when it settles in the mode it was built in', () => {
    pageServed('light dark', false);
    const changed = vi.fn();

    expect(settleAppMode(changed)).toBe(false);
    expect(changed).not.toHaveBeenCalled();
  });

  it.each(['light', 'dark'] as const)('is the %s the server painted, before it settles and after', (stated) => {
    pageServed(stated, stated === 'light');
    const changed = vi.fn();

    expect(appMode()).toBe(stated);
    expect(settleAppMode(changed)).toBe(false);
    expect(appMode()).toBe(stated);
    expect(changed).not.toHaveBeenCalled();
  });

  it('follows the system while the app chose nothing, and tells the page of each change once', () => {
    const system = pageServed('light dark', false);
    const changed = vi.fn();
    settleAppMode(changed);

    system.report(true);
    expect(appMode()).toBe('dark');
    expect(changed).toHaveBeenCalledTimes(1);

    system.report(true);
    expect(changed, 'the same scheme again changes nothing').toHaveBeenCalledTimes(1);

    system.report(false);
    expect(appMode()).toBe('light');
    expect(changed).toHaveBeenCalledTimes(2);
  });

  it("keeps the app's choice when the system changes", () => {
    const system = pageServed('light dark', false);
    const changed = vi.fn();
    settleAppMode(changed);
    chooseAppMode('light');

    system.report(true);

    expect(appMode()).toBe('light');
    expect(root.getAttribute('data-theme')).toBe('light');
    expect(changed).not.toHaveBeenCalled();
  });

  it("goes back to the system's when the app hands it back, and follows it from there", () => {
    const system = pageServed('dark', false);
    const changed = vi.fn();
    settleAppMode(changed);

    chooseAppMode(null);
    expect(appMode()).toBe('light');
    expect(root.style.colorScheme).toBe('light dark');
    expect(root.getAttribute('data-theme'), 'a sheet served dark has no rule for the system').toBe('light');
    expect(changed).toHaveBeenCalledTimes(1);

    system.report(true);
    expect(appMode()).toBe('dark');
    expect(root.getAttribute('data-theme')).toBe('dark');
    expect(changed).toHaveBeenCalledTimes(2);
  });

  it('tells the page, once it settles, of a mode the app applied while the page mounted', () => {
    pageServed('light dark', false);
    expect(appMode()).toBe('light');
    chooseAppMode('dark');
    const changed = vi.fn();

    expect(settleAppMode(changed)).toBe(true);
    expect(changed).toHaveBeenCalledTimes(1);
    expect(settleAppMode(changed), 'told once').toBe(false);
  });

  it('leaves the root of a page nobody touched as it was served', () => {
    const system = pageServed('light dark', false);
    settleAppMode(() => {});

    system.report(true);

    expect(root.hasAttribute('data-theme')).toBe(false);
    expect(root.style.colorScheme).toBe('light dark');
  });
});

describe('what builds when the mode moves', () => {
  let builds: Record<string, number>;
  const built = (name: string) => {
    builds[name] = (builds[name] ?? 0) + 1;
  };
  const text = (value: string) => new Text(value, 'label') as unknown as VisualNodeValue;

  /** Shows the mode, as a switch does. */
  class Switch extends StatefulComponent {
    build(context: unknown): VisualNodeValue {
      built('switch');
      return text(`switch ${(context as ComponentContext).appMode}`);
    }
  }

  /** Reads the theme, as nearly every component does. */
  class ThemeReader extends StatefulComponent {
    build(context: unknown): VisualNodeValue {
      built('theme');
      return text((context as ComponentContext).theme ? 'themed' : '');
    }
  }

  class Bystander extends StatefulComponent {
    build(): VisualNodeValue {
      built('bystander');
      return text('bystander');
    }
  }

  class Page extends StatefulComponent {
    constructor(private readonly parts: () => unknown[]) {
      super();
    }

    build(_context: unknown): VisualNodeValue {
      built('page');
      const column = new Column(0);
      for (const child of this.parts()) column.add(child as never);
      return column as unknown as VisualNodeValue;
    }
  }

  /** A page that shows the mode itself, which it does with no position to be registered. */
  class PageThatShowsIt extends Page {
    override build(context: unknown): VisualNodeValue {
      const column = super.build(context) as unknown as Column;
      column.add(text(`page ${(context as RenderContext).appMode}`) as never);
      return column as unknown as VisualNodeValue;
    }
  }

  beforeEach(() => {
    builds = {};
    document.body.innerHTML = '';
    setPhotonDensity('comfortable');
  });

  const mount = (page: { mount(container: HTMLElement): void }) => {
    const container = document.createElement('div');
    document.body.appendChild(container);
    page.mount(container);
    return container;
  };
  /** The page as the boot tells it. */
  const told = (page: object) => () => (page as { _appModeChanged(): void })._appModeChanged();

  it('is the switch alone: no page, no reader of the theme, and the rest of the DOM is the same nodes', async () => {
    const system = pageServed('light dark', false);
    const page = new Page(() => [new Switch(), new ThemeReader(), new Bystander()]);
    const dom = mount(page);
    settleAppMode(told(page));
    await nextFrame();
    expect(builds).toEqual({ page: 1, switch: 1, theme: 1, bystander: 1 });
    const nodes = [...dom.querySelectorAll('*')];
    const lowered = componentLowerings();

    system.report(true);
    await nextFrame();

    expect(dom.textContent).toBe('switch darkthemedbystander');
    expect(builds).toEqual({ page: 1, switch: 2, theme: 1, bystander: 1 });
    expect(componentLowerings() - lowered).toBe(1);
    const after = [...dom.querySelectorAll('*')];
    expect(nodes.every((node) => after.includes(node))).toBe(true);
  });

  it('is the switch, whichever part of the app chose the mode', async () => {
    pageServed('light dark', false);
    const page = new Page(() => [new Switch(), new ThemeReader()]);
    const dom = mount(page);
    settleAppMode(told(page));

    chooseAppMode('dark');
    await nextFrame();

    expect(dom.textContent).toBe('switch darkthemed');
    expect(builds).toEqual({ page: 1, switch: 2, theme: 1 });
  });

  it('is nothing where no component shows the mode', async () => {
    const system = pageServed('light dark', false);
    const page = new Page(() => [new ThemeReader(), new Bystander()]);
    mount(page);
    settleAppMode(told(page));
    const lowered = componentLowerings();

    system.report(true);
    await nextFrame();

    expect(builds).toEqual({ page: 1, theme: 1, bystander: 1 });
    expect(componentLowerings()).toBe(lowered);
  });

  it('is the page, when its own build shows the mode', async () => {
    const system = pageServed('light dark', false);
    const page = new PageThatShowsIt(() => [new Bystander()]);
    const dom = mount(page);
    settleAppMode(told(page));

    system.report(true);
    await nextFrame();

    expect(dom.textContent).toBe('bystanderpage dark');
    expect(builds.page).toBe(2);
  });

  it('is the page, when it is an element that composes what shows the mode', async () => {
    const system = pageServed('light dark', false);
    /** Shows the mode with no position: a tree of elements renders it, and it joins the page's pass. */
    class ComposedSwitch extends StatelessComponent {
      build(context: RenderContext): VisualNodeValue {
        built('switch');
        return text(`switch ${context.appMode}`);
      }
    }
    class ElementPage extends Component {
      private readonly shown = new ComposedSwitch();

      render(): HtmlNode {
        return { tag: 'main', attributes: {}, events: {}, children: [this.shown.render()] } as unknown as HtmlNode;
      }
    }
    const page = new EscapeHatchPage(new ElementPage());
    const dom = mount(page);
    settleAppMode(told(page));
    expect(dom.textContent).toBe('switch light');

    system.report(true);
    await nextFrame();

    expect(dom.textContent).toBe('switch dark');
    expect(builds).toEqual({ switch: 2 });
  });

  it('is the switch alone under a layout, where the page and the layout stand at positions', async () => {
    const system = pageServed('light dark', false);
    class Layout extends StatefulComponent {
      constructor(private readonly body: VisualNodeValue) {
        super();
      }

      build(_context: unknown): VisualNodeValue {
        built('layout');
        const column = new Column(0);
        column.add(new Switch() as never);
        column.add(this.body as never);
        return column as unknown as VisualNodeValue;
      }
    }
    const host = new LayoutHost(Layout as never, new Page(() => [new ThemeReader()]) as never);
    const dom = mount(host);
    settleAppMode(told(host));

    system.report(true);
    await nextFrame();

    expect(dom.textContent).toBe('switch darkthemed');
    expect(builds).toEqual({ layout: 1, page: 1, switch: 2, theme: 1 });
  });

  it('adopts what the server built light under a dark system, then shows the mode it is drawn in', async () => {
    pageServed('light dark', false);
    const markup = mount(new Page(() => [new Switch(), new ThemeReader()])).innerHTML;
    document.body.innerHTML = '';
    pageServed('light dark', true);
    const said = vi.spyOn(console, 'warn');
    const container = document.createElement('div');
    container.innerHTML = markup;
    document.body.appendChild(container);
    builds = {};
    const page = new Page(() => [new Switch(), new ThemeReader()]);

    page.mount(container);
    expect(container.textContent).toBe('switch lightthemed');
    expect(said).not.toHaveBeenCalled();
    said.mockRestore();

    settleAppMode(told(page));
    await nextFrame();
    expect(container.textContent).toBe('switch darkthemed');
    expect(builds).toEqual({ page: 1, switch: 2, theme: 1 });
  });
});
