/**
 * A menu's own style and its item builder in the browser's twins (#1612): the menu a trigger opens and the one a
 * request opens lay their style over the theme's Menu slot, a retained menu adopts the one a rebuild hands it, and
 * a builder draws what each item shows, in the item's colour, while the item's label stays its accessible name.
 * The C# Merge and the builder the twins were transpiled from are read on the server in
 * MenuItemBuilderRealizerTests and on Photon in MenuItemBuilderTests.
 */
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import type { HtmlNode } from '../core/types';
import { StatefulComponent } from '../core/component';
import { resetContextController } from '../dom/context-request';
import { resetShortcuts } from '../dom/shortcuts';
import { photonTheme } from './design-system.generated';
import { setPhotonTheme } from './photon-context';
import { effectiveStyle } from './style-atomizer';
import { AppThemeExtensions, MenuTheme } from './theme-slots';
import { Box, BoxStyle, Pressable, Text } from './vocabulary';
import { ContextRequest, Point } from './value-types';
import { ContextMenu } from './components/ContextMenu';
import { Menu } from './components/Menu';
import { MenuItem } from './components/MenuItem';

const labels = ['Rename', 'Delete'];
const shown = ['Rename the report', 'Delete it for good'];
const items = () => [new MenuItem(labels[0]), Object.assign(new MenuItem(labels[1]), { destructive: true })];

const collect = (node: HtmlNode, found: HtmlNode[] = []): HtmlNode[] => {
  found.push(node);
  for (const child of node.children ?? []) if (typeof child === 'object' && child !== null && 'tag' in child) collect(child, found);
  return found;
};

/** The menu after a press of its trigger: the instance keeps its open state, and the next render draws its panel. */
function openedRoot(menu: Menu): HtmlNode {
  const trigger = collect(menu.render()).find((node) => node.tag === 'button' && node.events?.click);
  expect(trigger).toBeDefined();
  trigger!.events.click();
  return menu.render();
}

const opened = (menu: Menu): HtmlNode[] => collect(openedRoot(menu));

const pathTo = (node: HtmlNode, text: string): HtmlNode[] | null => {
  if (node.textContent === text) return [node];
  for (const child of node.children ?? []) {
    if (typeof child !== 'object' || child === null || !('tag' in child)) continue;
    const below = pathTo(child, text);
    if (below) return [node, ...below];
  }
  return null;
};

/** The colour `text` is drawn in: the last `color` declared on the way down to it, a button's `inherit` aside. */
function drawnIn(root: HtmlNode, text: string): string | null {
  const path = pathTo(root, text);
  expect(path).not.toBeNull();
  let drawn: string | null = null;
  for (const node of path!)
    for (const colour of effectiveStyle(node).match(/(?<![-\w])color: ?[^;]+/g) ?? [])
      if (!colour.endsWith('inherit')) drawn = colour.trim();
  return drawn;
}

const minWidths = (nodes: HtmlNode[]) =>
  nodes.map((node) => effectiveStyle(node)).flatMap((style) => style.match(/min-width: \d+px/g) ?? []);

describe("a menu's own style (real eqc output)", () => {
  beforeEach(() => setPhotonTheme(AppThemeExtensions.with(photonTheme, null, null, null, null, null, null, null, null,
    new MenuTheme({ menuMinWidth: 211 }))));
  afterEach(() => setPhotonTheme(photonTheme));

  it("lays its own style over the theme's Menu slot", () => {
    expect(minWidths(opened(new Menu(new Text('Actions'), items())))).toContain('min-width: 211px');

    const own = minWidths(opened(new Menu(new Text('Actions'), items(), null, new MenuTheme({ menuMinWidth: 233 }))));
    expect(own).toContain('min-width: 233px');
    expect(own).not.toContain('min-width: 211px');
  });

  it('a retained menu adopts the style and the builder its parent hands it', () => {
    const menu = new Menu(new Text('Actions'), items(), null, new MenuTheme({ menuMinWidth: 233 }));
    expect(minWidths(opened(menu))).toContain('min-width: 233px');

    menu.adoptConfig(new Menu(new Text('Actions'), items(), null, new MenuTheme({ menuMinWidth: 251 }),
      (index: number) => new Text(shown[index])));
    const nodes = collect(menu.render());
    expect(minWidths(nodes)).toContain('min-width: 251px');
    const texts = nodes.map((node) => node.textContent).filter((text): text is string => typeof text === 'string');
    expect(texts).toEqual(expect.arrayContaining(shown));
  });

  // The colour is the one the text is DRAWN in, the last declared on the way down to it, so a text that wrote a
  // colour of its own over the row's fails here. It is compared with the one the menu's own label is drawn in for a
  // destructive item, so the test follows however a token is spelled in CSS (MenuItemBuilderRealizerTests reads it
  // the same way on the server).
  it("a builder's content takes the item's colour where it names none", () => {
    const one = (destructive: boolean) => [Object.assign(new MenuItem(labels[1]), { destructive })];
    const destructive = drawnIn(openedRoot(new Menu(new Text('Actions'), one(true))), labels[1]);
    expect(destructive).not.toBeNull();

    const built = (isDestructive: boolean) =>
      drawnIn(openedRoot(new Menu(new Text('Actions'), one(isDestructive), null, null, () => new Text(shown[1]))), shown[1]);
    expect(built(true)).toBe(destructive);
    expect(built(false)).not.toBeNull();
    expect(built(false)).not.toBe(destructive);
  });

  // A context menu opens where a person asks for it, which its request answers, and the next render draws its panel.
  it("a context menu lays its own style over the theme's Menu slot", () => {
    const asked = (style: MenuTheme | null) => {
      const menu = new ContextMenu(new Text('file'), items(), null, style);
      menu.render();
      menu.request(new ContextRequest(new Point(10, 10)));
      return minWidths(collect(menu.render()));
    };
    expect(asked(null)).toContain('min-width: 211px');

    const own = asked(new MenuTheme({ menuMinWidth: 233 }));
    expect(own).toContain('min-width: 233px');
    expect(own).not.toContain('min-width: 211px');
  });
});

class Page extends StatefulComponent {
  build(): never {
    return new ContextMenu(
      new Pressable(new Box(new BoxStyle({ width: 200, height: 40 }), new Text('file', 'bodyM', photonTheme.textPrimary)), () => {}),
      items(),
      null,
      null,
      (index: number) => new Text(shown[index]),
    ) as never;
  }
}

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

async function until(seen: () => boolean, frames = 30): Promise<void> {
  for (let frame = 0; frame < frames && !seen(); frame++) await nextFrame();
  expect(seen()).toBe(true);
}

describe("a context menu's item builder, asked for in the browser", () => {
  beforeEach(() => {
    setPhotonTheme(photonTheme);
    document.body.innerHTML = '';
  });

  afterEach(() => {
    resetContextController();
    resetShortcuts();
  });

  it("draws what the builder gives while each item keeps its label as its name", async () => {
    const host = document.createElement('div');
    document.body.appendChild(host);
    new Page().mount(host);
    const target = host.querySelector('[data-eq-context]') as HTMLElement;
    target.getBoundingClientRect = () => ({ left: 10, top: 20, width: 200, height: 40 }) as DOMRect;

    target.dispatchEvent(new MouseEvent('contextmenu', { bubbles: true, cancelable: true, button: 2, clientX: 130, clientY: 50 }));
    await until(() => host.querySelectorAll('[role="menuitem"]').length === 2);

    const rows = Array.from(host.querySelectorAll('[role="menuitem"]'));
    expect(rows.map((row) => row.getAttribute('aria-label'))).toEqual(labels);
    expect(rows.map((row) => row.textContent)).toEqual(shown);
  });
});
