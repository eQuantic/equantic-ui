/**
 * What a target picks for itself inside a section takes the section's colours (#2310, #2311): the ink of a text that names
 * none, a field's text and caret, and everything the page's stylesheet reads by variable. The lowering writes ONE class
 * with every `--eq-color-*` of the section's theme on its child's own element, says the ink again where no foreground is
 * in effect, and reads a literal back to a variable through the section's own colours. The C# producer and the twin are
 * compared case by case in the parity fixture (`theme-colours-*`), and `SubtreeThemeColoursTests` holds the server to the
 * same decisions. What only the browser does is here: a component of a section drawn again alone.
 */

import { beforeEach, describe, expect, it } from 'vitest';
import { StatefulComponent } from '../core/component';
import type { HtmlNode } from '../core/types';
import { tokenValue } from './css-values';
import { photonTheme } from './design-system.generated';
import { lowerVisualNode } from './lowering';
import { componentLowerings } from './lowered-records';
import { COLOR_SCOPE } from './markers';
import { sectionInEffect, setPhotonTheme } from './photon-context';
import { atomicClass, blockClass, declarationFor, hashState, HEADER_COLLAPSED, restingDeclaration, stateStyle } from './style-atomizer';
import { colorsOf, SCROLLBARS } from './theme-colors';
import { ColorToken, SpaceScale, type AppTheme } from './value-types';
import { VisualNodeComponent } from './visual-node-component';
import { Box, BoxStyle, Brush, Column, DrawingPattern, Pinned, Pressable, Row, SolidBrush, StyleDiff, Text, TextEntry, Theme, VectorDrawing, VectorPaint, VectorShape } from './vocabulary';

const rgb = (r: number, g: number, b: number, a = 255) => ({ r, g, b, a });
const IVORY = new ColorToken(rgb(250, 240, 220), rgb(30, 20, 10));
const PLUM = new ColorToken(rgb(90, 20, 80), rgb(240, 200, 235));
/** One colour in both modes. */
const BONE = new ColorToken(rgb(250, 240, 220), rgb(250, 240, 220));

const themed = (changes: Partial<AppTheme>): AppTheme => ({ ...photonTheme, ...changes }) as AppTheme;
const BRAND = themed({ textPrimary: IVORY, background: PLUM });
const OTHER = themed({ textPrimary: PLUM, background: IVORY });

/** The atomic class of one declaration, as both producers hash it. */
const declarationClassFor = (name: string, value: string) => atomicClass(hashState(declarationFor(name, value)), 0);

const lower = (node: unknown): HtmlNode => lowerVisualNode(node as never, { textPrimary: photonTheme.textPrimary }) as HtmlNode;
const classes = (node: HtmlNode): string[] => (node.attributes['class'] ?? '').split(' ').filter(Boolean);
const block = (theme: AppTheme): string => blockClass(colorsOf(theme).block);
const ink = (theme: AppTheme): string =>
  declarationClassFor('color', `var(--eq-ink, var(--eq-color-text-primary, ${colorsOf(theme).textPrimary}))`);
/** A text that names no colour, and a column of two. */
const plain = (content = 'a') => new Text(content, 'bodyM');
const column = (...children: unknown[]): Column => {
  const node = new Column(0);
  for (const child of children) node.add(child as never);
  return node;
};
const box = (style: Partial<BoxStyle>, child: unknown): Box => new Box(Object.assign(new BoxStyle(), style), child as never);
const filled = (color: ColorToken): Box => box({ background: Brush.solid(color) }, plain());
const state = (foreground: ColorToken): StyleDiff => Object.assign(new StyleDiff(), { foreground });

beforeEach(() => {
  document.body.innerHTML = '';
  setPhotonTheme(photonTheme);
});

describe('a section of other colours scopes them', () => {
  it("writes the marker, one class with every colour and the ink on its child's own element, adding none", () => {
    const scoped = lower(new Theme(BRAND, column(plain(), plain('b'))));
    const bare = lower(column(plain(), plain('b')));

    expect(classes(scoped)).toEqual(expect.arrayContaining([COLOR_SCOPE, block(BRAND), ink(BRAND)]));
    expect(classes(scoped).filter((name) => !classes(bare).includes(name))).toHaveLength(3);
    expect(scoped.tag).toBe(bare.tag);
    expect(scoped.children).toEqual(bare.children);
    expect(scoped.attributes['style'], 'the colours are a class, never an inline tail').toBeUndefined();
    expect(colorsOf(BRAND).block).toContain('--eq-color-background:');
    expect(colorsOf(BRAND).block.split(';')).toHaveLength(60);
  });

  it('writes nothing where its colours are the ones in effect, and what stands in it finds the outer colours', () => {
    const same = themed({ spacing: SpaceScale.onGrid(4) });
    let seen: AppTheme | null = null;
    const probe = new Pressable(plain(), null);
    Object.defineProperty(probe, 'label', { get: () => ((seen = sectionInEffect().colors), 'probe') });

    expect(classes(lower(new Theme(same, column(plain()))))).toEqual(classes(lower(column(plain()))));
    lower(new Theme(same, probe));

    expect(seen, 'a theme made for a row is read as the theme around it').toBe(photonTheme);
  });

  it('leaves what stands outside it alone, and is over after it', () => {
    const page = lower(column(new Theme(BRAND, column(plain())), column(plain())));

    expect(classes(page.children[0])).toContain(COLOR_SCOPE);
    expect(classes(page.children[1])).toEqual(classes(lower(column(plain()))));
    expect(classes(page)).not.toContain(COLOR_SCOPE);
    expect(sectionInEffect().theme).toBe(photonTheme);
  });

  it("writes the page's colours back for a section of the page's theme inside another", () => {
    const page = lower(new Theme(BRAND, column(new Theme(photonTheme, column(plain())), plain('after'))));

    expect(classes(page.children[0])).toEqual(expect.arrayContaining([COLOR_SCOPE, block(photonTheme), ink(photonTheme)]));
    expect(classes(page.children[1])).not.toContain(COLOR_SCOPE);
  });

  it('lets the nearest of two sections on one element win, with one block and one ink', () => {
    const text = lower(new Theme(BRAND, new Theme(OTHER, plain())));

    expect(classes(text).filter((name) => name === COLOR_SCOPE)).toHaveLength(1);
    expect(classes(text)).toEqual(expect.arrayContaining([block(OTHER), ink(OTHER)]));
    expect(classes(text)).not.toContain(block(BRAND));
    expect(classes(text)).not.toContain(ink(BRAND));
  });

  it('writes another class for a theme that differs only at more contrast', () => {
    const base = photonTheme.textPrimary;
    const louder = themed({ textPrimary: new ColorToken(base.light, base.dark, rgb(1, 2, 3), rgb(4, 5, 6)) });

    const scoped = lower(new Theme(louder, plain()));

    expect(classes(scoped)).toContain(block(louder));
    expect(block(louder)).not.toBe(block(photonTheme));
  });

  it("reads a literal back to a variable through the section's colours, never the page's", () => {
    const page = colorsOf(photonTheme);
    // The page's own background, which is the text's in the section, and the section's background.
    const other = themed({ background: PLUM, textPrimary: photonTheme.background });
    const inside = lower(new Theme(other, column(filled(photonTheme.background), filled(PLUM))));

    expect(page.block).toContain('--eq-color-background:');
    expect(restingDeclaration(inside.children[0], 'background-color')).toMatch(/^var\(--eq-color-text-primary, /);
    expect(restingDeclaration(inside.children[1], 'background-color')).toMatch(/^var\(--eq-color-background, /);
  });
});

describe("the ink of what names no colour is the nearest theme's, under a foreground above", () => {
  it('writes none under a box that states a foreground, and the scope all the same', () => {
    const root = lower(box({ foreground: PLUM }, new Theme(BRAND, plain())));
    const scoped = root.children[0];

    expect(classes(scoped)).toEqual(expect.arrayContaining([COLOR_SCOPE, block(BRAND)]));
    expect(restingDeclaration(scoped, 'color'), "the box's colour is inherited").toBeUndefined();
  });

  it("writes none over a colour the section's child says itself", () => {
    const scoped = lower(new Theme(BRAND, new Text('a', 'bodyM', PLUM)));

    expect(classes(scoped)).toContain(block(BRAND));
    expect(restingDeclaration(scoped, 'color')).not.toContain('--eq-ink');
  });

  it('hands a foreground that only a state says to the section below, through the cascade', () => {
    const root = lower(box({ hover: state(PLUM) as never }, new Theme(BRAND, plain())));

    expect(stateStyle(root, ':hover')).toContain('--eq-ink: currentcolor');
    expect(restingDeclaration(root.children[0], 'color')).toMatch(/^var\(--eq-ink, /);
  });

  it('writes the variable of no state where the box has a foreground at rest', () => {
    const root = lower(box({ foreground: IVORY, hover: state(PLUM) as never }, new Theme(BRAND, plain())));

    expect(stateStyle(root, ':hover')).not.toContain('--eq-ink');
    expect(restingDeclaration(root.children[0], 'color')).toBeUndefined();
  });

  it("starts a collapsing header's colour from the section's ink on the section's own root, and from what it inherits elsewhere", () => {
    const bar = () => box({ collapsed: state(PLUM) as never }, plain());
    const collapsed = (node: HtmlNode) => stateStyle(node, HEADER_COLLAPSED);

    const own = collapsed(lower(new Theme(BRAND, bar())));
    expect(own).toContain(`* 100%), ${tokenValue(IVORY)})`);
    expect(own).not.toContain(', currentcolor)');
    expect(collapsed(lower(new Theme(BRAND, column(bar()))).children[0])).toContain(', currentcolor)');
    expect(collapsed(lower(box({ foreground: IVORY }, new Theme(BRAND, bar()))).children[0])).toContain(', currentcolor)');
  });

  it("scopes the control that is a section's child, whose text inherits its ink", () => {
    const control = lower(new Theme(BRAND, new Pressable(plain(), () => {})));

    expect(control.tag).toBe('button');
    expect(classes(control)).toEqual(expect.arrayContaining([COLOR_SCOPE, block(BRAND), ink(BRAND)]));
  });

  it("draws a field's text in the section's ink", () => {
    const inside = lower(new Theme(BRAND, column(new TextEntry('a'))));
    const itself = lower(new Theme(BRAND, new TextEntry('a')));

    expect(classes(inside)).toContain(ink(BRAND));
    expect(restingDeclaration(inside.children[0].children[0], 'color'), 'the field inherits it').toBe('inherit');
    expect(classes(itself), "a field that is the section's child carries it").toContain(ink(BRAND));
    expect(restingDeclaration(itself.children[0], 'color')).toBe('inherit');
  });
});

/** The fills a drawing tile can be a layer of, each built with a tint for it, or with none (C# `Tiled`). */
const art = new VectorDrawing(0, 0, 10, 10, [new VectorShape('M0 0H10V10H0Z', new VectorPaint('inherit', rgb(0, 0, 0)))]);
const tile = (tint?: ColorToken): DrawingPattern => new DrawingPattern(art, 20, undefined, tint);
const fillOf = (background: Brush): StyleDiff => Object.assign(new StyleDiff(), { background });
const TILED: Record<string, (tint?: ColorToken) => unknown> = {
  'a box': (tint) => box({ background: tile(tint) }, plain()),
  "a box's hover": (tint) => box({ hover: fillOf(tile(tint)) as never }, plain()),
  'a row': (tint) => Object.assign(new Row(0), { background: tile(tint) }),
  'a header once it is scrolled': (tint) => Object.assign(new Pinned(plain()), { scrolledStyle: fillOf(tile(tint)) }),
  'a header that collapses': (tint) =>
    Object.assign(
      new Pinned(
        box(
          {
            background: Brush.layered([
              Object.assign(new SolidBrush(photonTheme.surface), { clipTo: 'content' }),
              tile(tint),
            ]),
            collapsed: fillOf(Brush.solid(PLUM)) as never,
          },
          plain(),
        ),
      ),
      { collapseExtent: 144 },
    ),
};

describe('a drawing tile that names no tint', () => {
  // An image that differs by mode is written through a variable, whose name says nothing of the ink, so the second
  // section's ink is one colour where the page's is two.
  it.each(Object.keys(TILED).flatMap((fill) => [[fill, IVORY] as const, [fill, BONE] as const]))(
    "is drawn in the section's ink in %s",
    (fill, textPrimary) => {
      const section = themed({ textPrimary });
      const written = (tint?: ColorToken): string => JSON.stringify(lower(new Theme(section, column(TILED[fill](tint)))));

      expect(written()).toBe(written(textPrimary));
      expect(written(), "the page's ink is another").not.toBe(written(photonTheme.textPrimary));
    },
  );
});

describe("the browser's scrollbars in a section", () => {
  const stated = themed({ scrollbarThumb: PLUM, textPrimary: IVORY });

  it("are the section's when its theme states them, the platform's when only the page's does, and unsaid otherwise", () => {
    expect(restingDeclaration(lower(new Theme(stated, plain())), 'scrollbar-color')).toBe(SCROLLBARS);
    const back = lower(new Theme(stated, column(new Theme(BRAND, plain()))));
    expect(restingDeclaration(back.children[0], 'scrollbar-color')).toBe('auto');
    expect(restingDeclaration(lower(new Theme(BRAND, plain())), 'scrollbar-color')).toBeUndefined();
  });
});

describe('a bridge drawn in a theme of its own scopes its root', () => {
  const render = (theme?: AppTheme) => new VisualNodeComponent(column(plain()) as never, theme).render() as HtmlNode;

  it("where its colours differ from the document's, and writes nothing where they are the same", () => {
    expect(classes(render(BRAND))).toEqual(expect.arrayContaining([COLOR_SCOPE, block(BRAND), ink(BRAND)]));
    expect(classes(render(themed({})))).not.toContain(COLOR_SCOPE);
    expect(classes(render())).not.toContain(COLOR_SCOPE);
    expect(sectionInEffect().theme, 'the section is over with the bridge').toBe(photonTheme);
  });
});

// ---- a component of a section drawn again alone ----------------------------------------------------------------

type Tree = () => unknown;

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

/** The component under test, as the page keeps it: the first made, which the engine keeps. */
let changing: Changes | null = null;

/** A component that builds one tree until its state changes, and another from then on. */
class Changes extends StatefulComponent {
  changed = false;

  constructor(
    private readonly before: Tree,
    private readonly after: Tree,
  ) {
    super();
    changing ??= this;
  }

  change(): void {
    this.setState(() => (this.changed = true));
  }

  build(): never {
    return (this.changed ? this.after() : this.before()) as never;
  }
}

/** A component beside the section that never changes: it lowers only when the whole page does. */
class Still extends StatefulComponent {
  build(): never {
    return new Text('still', 'label') as never;
  }
}

class Page extends StatefulComponent {
  constructor(private readonly tree: Tree) {
    super();
  }

  build(): never {
    return column(this.tree(), new Still()) as never;
  }

  rebuild(): void {
    this.setState(() => {});
  }
}

/** Mounts the page, changes the one component, and answers what lowered, the DOM the patch left and the DOM a whole lowering leaves. */
async function change(tree: Tree) {
  changing = null;
  const page = new Page(tree);
  const container = document.createElement('div');
  document.body.appendChild(container);
  page.mount(container);
  const before = componentLowerings();
  changing!.change();
  await nextFrame();
  const lowered = componentLowerings() - before;
  const patched = container.innerHTML;
  page.rebuild();
  await nextFrame();
  return { lowered, patched, whole: container.innerHTML, container };
}

const scoped = (container: HTMLElement, theme: AppTheme) => container.querySelector(`.${COLOR_SCOPE}.${block(theme)}`);

describe('a component of a section drawn again alone', () => {
  it("keeps the scope and the ink on its root, which is the section's child", async () => {
    const { lowered, patched, whole, container } = await change(
      () => new Theme(BRAND, new Changes(() => plain('before'), () => box({ padding: undefined as never }, plain('after')))),
    );

    expect(lowered, 'a section costs its page no whole lowering').toBe(1);
    expect(patched).toBe(whole);
    expect(patched).toContain('after');
    expect(scoped(container, BRAND)?.classList.contains(ink(BRAND))).toBe(true);
  });

  it('gives way to a section its child gains, and to a colour its child gains', async () => {
    const section = await change(() => new Theme(BRAND, new Changes(() => plain(), () => new Theme(OTHER, plain()))));
    expect(section.lowered).toBe(1);
    expect(section.patched).toBe(section.whole);
    expect(scoped(section.container, OTHER)).not.toBeNull();
    expect(scoped(section.container, BRAND)).toBeNull();

    const colour = await change(() => new Theme(BRAND, new Changes(() => plain(), () => new Text('a', 'bodyM', PLUM))));
    expect(colour.lowered).toBe(1);
    expect(colour.patched).toBe(colour.whole);
    expect(colour.patched).not.toContain(ink(BRAND));
  });

  it("reads its literals through the section's colours, and its texts under the foreground above", async () => {
    // The field is there before and after: one that first appears has the page decide the labels around it again (#2751).
    const deep = await change(
      () =>
        new Theme(
          BRAND,
          column(
            new Changes(
              () => column(plain(), new TextEntry('a')),
              () => column(filled(PLUM), new TextEntry('a')),
            ),
          ),
        ),
    );
    expect(deep.lowered).toBe(1);
    expect(deep.patched).toBe(deep.whole);
    expect(deep.patched).toContain(declarationClassFor('background-color', `var(--eq-color-background, ${tokenValue(PLUM)})`));

    const under = await change(
      () => box({ foreground: PLUM }, column(new Changes(() => plain(), () => new Theme(BRAND, plain())))),
    );
    expect(under.lowered).toBe(1);
    expect(under.patched).toBe(under.whole);
    expect(scoped(under.container, BRAND)).not.toBeNull();
    expect(under.patched, 'the foreground above is still in effect').not.toContain(ink(BRAND));
  });
});
