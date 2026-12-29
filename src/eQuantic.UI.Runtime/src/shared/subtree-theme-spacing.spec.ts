/**
 * A theme over part of a page states its own spacing scale, and the browser resolves a step against the NEAREST one
 * (#2448): the lowering writes a space scope on the Theme's child, the marker and the ten `--eq-space-*` variables as atomic
 * classes, where the scale differs from the one in effect, and nothing where it is the same. A step is written
 * `var(--eq-space-s4)`, so the cascade resolves it where the scope puts it. The C# producer and the twin are compared case
 * by case in the parity fixture (`theme-spacing-*`); what is checked here is what only the browser does, and the twin's
 * decisions, case by case as `SubtreeThemeSpacingTests` holds the C# side to them.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { atomicClass, declarationFor, hashState } from './style-atomizer';
import { FontFamily, SpaceScale, type AppTheme } from './value-types';
import { SPACE_STEPS, spaceVariable } from './space-steps';
import { px } from './lowering/styles';
import type { HtmlNode } from '../core/types';

const onGrid = (unit: number): AppTheme =>
  ({ ...photonTheme, spacing: SpaceScale.onGrid(unit) }) as AppTheme;
/** The app's theme and its two other grids, of the modules a case loads (`loaded`): a colour equals one of its own class, so a
 * theme of an earlier load would be a section of other colours. */
let photonTheme: AppTheme;
let SIX: AppTheme;
let EIGHT: AppTheme;

/** The atomic class one space variable's declaration is drawn by under `scale`, as both producers hash it. */
const variable = (rung: (typeof SPACE_STEPS)[number], scale: SpaceScale) =>
  atomicClass(hashState(declarationFor(spaceVariable(rung), px(scale.of(rung)))), 0);

const scopeOf = (scale: SpaceScale) => [
  'eq-space-scope',
  ...SPACE_STEPS.map((rung) => variable(rung, scale)),
];

const classes = (node: HtmlNode | null) =>
  (node?.attributes['class'] ?? '').split(' ').filter(Boolean);

type Lower = (node: unknown) => HtmlNode;

/** The modules the lowering needs, loaded as the bundle loads them: the lowering builds through the engine the barrel registers. */
async function loaded() {
  await import('./runtime-exports');
  ({ photonTheme } = await import('./design-system.generated'));
  SIX = onGrid(6);
  EIGHT = onGrid(8);
  const { lowerVisualNode } = await import('./lowering');
  const vocabulary = await import('./vocabulary');
  const lower: Lower = (node) =>
    lowerVisualNode(node as never, { textPrimary: photonTheme.textPrimary }) as HtmlNode;
  const section = () => {
    const column = new vocabulary.Column(0);
    column.add(new vocabulary.Text('a', 'bodyM') as never);
    column.add(new vocabulary.Text('b', 'bodyM') as never);
    return column;
  };
  const column = (...children: unknown[]) => {
    const node = new vocabulary.Column(0);
    for (const child of children) node.add(child as never);
    return node;
  };
  return { lower, vocabulary, section, column };
}

beforeEach(() => {
  vi.resetModules();
});

afterEach(() => {
  document.body.innerHTML = '';
  vi.restoreAllMocks();
});

describe('a section on another grid scopes its spacing', () => {
  it("writes the marker and the ten variables on its child's own element, adding none", async () => {
    const { lower, vocabulary, section } = await loaded();

    const scoped = lower(new vocabulary.Theme(SIX, section()));
    const bare = lower(section());

    expect(classes(scoped)).toEqual(expect.arrayContaining(scopeOf(SpaceScale.onGrid(6))));
    expect(scoped.tag).toBe(bare.tag);
    expect(scoped.children.length).toBe(bare.children.length);
    expect(
      scoped.attributes['style'],
      'the variables are atomic classes, never an inline tail',
    ).toBeUndefined();
  });

  it('writes nothing where its scale is the one in effect', async () => {
    const { lower, vocabulary, section } = await loaded();

    const same = lower(new vocabulary.Theme(onGrid(4), section()));
    const bare = lower(section());

    expect(classes(same)).toEqual(classes(bare));
  });

  it("leaves the sibling outside the section on the page's scale", async () => {
    const { lower, vocabulary, section, column } = await loaded();

    const page = lower(column(new vocabulary.Theme(SIX, section()), section()));

    expect(classes(page.children[0])).toEqual(
      expect.arrayContaining(scopeOf(SpaceScale.onGrid(6))),
    );
    expect(classes(page.children[1])).not.toContain('eq-space-scope');
    expect(classes(page.children[1])).not.toContain(variable('s4', SpaceScale.onGrid(6)));
    expect(classes(page)).not.toContain('eq-space-scope');
  });

  it('writes the default scale back for a section inside another on a grid of six, and the outer one is in effect again after it', async () => {
    const { lower, vocabulary, section, column } = await loaded();

    const page = lower(
      new vocabulary.Theme(
        SIX,
        column(new vocabulary.Theme(photonTheme, section()), new vocabulary.Text('after', 'bodyM')),
      ),
    );

    expect(classes(page)).toEqual(expect.arrayContaining(scopeOf(SpaceScale.onGrid(6))));
    expect(classes(page.children[0])).toEqual(expect.arrayContaining(scopeOf(SpaceScale.default)));
    expect(classes(page.children[0])).not.toContain(variable('s4', SpaceScale.onGrid(6)));
    expect(classes(page.children[1])).not.toContain('eq-space-scope');
  });

  it('writes nothing for a section naming the scale in effect inside another', async () => {
    const { lower, vocabulary, section, column } = await loaded();

    const page = lower(new vocabulary.Theme(SIX, column(new vocabulary.Theme(SIX, section()))));

    expect(classes(page.children[0])).not.toContain('eq-space-scope');
  });

  it('lets the nearest of two sections on one element win, with one class per variable', async () => {
    const { lower, vocabulary } = await loaded();

    const text = lower(
      new vocabulary.Theme(
        SIX,
        new vocabulary.Theme(EIGHT, new vocabulary.Text('Pricing', 'bodyM')),
      ),
    );

    expect(classes(text)).toEqual(expect.arrayContaining(scopeOf(SpaceScale.onGrid(8))));
    expect(classes(text)).not.toContain(variable('s4', SpaceScale.onGrid(6)));
    expect(classes(text).filter((name) => name === 'eq-space-scope')).toHaveLength(1);
  });

  it("writes the space scope before the face scope's marker, as the C# producer does", async () => {
    const { lower, vocabulary, section } = await loaded();
    const both = {
      ...SIX,
      textFamily: new FontFamily('Fraunces', []),
      monoFamily: new FontFamily('Victor Mono', []),
    } as AppTheme;

    const scoped = lower(new vocabulary.Theme(both, section()));

    expect(scoped.attributes['class']).toMatch(/^eq-space-scope eq-face-scope /);
  });
});

describe('a bridge drawn in a theme of its own scopes its root', () => {
  it("writes the scope where its scale differs from the document's, and nothing where it is the same", async () => {
    const { section } = await loaded();
    const { VisualNodeComponent } = await import('./visual-node-component');

    const scoped = new VisualNodeComponent(section() as never, SIX).render() as HtmlNode;
    const same = new VisualNodeComponent(
      section() as never,
      { ...photonTheme } as AppTheme,
    ).render() as HtmlNode;

    expect(classes(scoped)).toEqual(expect.arrayContaining(scopeOf(SpaceScale.onGrid(6))));
    expect(classes(same)).not.toContain('eq-space-scope');
  });
});

describe("a carried item's copy keeps its section's scale", () => {
  it('carries the space variables the item inherits from its section', async () => {
    await loaded();
    const { lift } = await import('../dom/carry');
    const section = document.createElement('div');
    const item = document.createElement('div');
    section.appendChild(item);
    document.body.appendChild(section);
    // happy-dom resolves no INHERITED custom property, so the item's computed style is the one a browser reports under
    // a section's scope: the ten variables it declares, inherited, beside the font it computes.
    const scale = SpaceScale.onGrid(6);
    const computed: Record<string, string> = Object.fromEntries(
      SPACE_STEPS.map((rung) => [spaceVariable(rung), px(scale.of(rung))]),
    );
    const real = window.getComputedStyle.bind(window);
    vi.spyOn(window, 'getComputedStyle').mockImplementation((element: Element) =>
      element === item
        ? ({
            font: '16px "Fraunces"',
            color: 'rgb(0, 0, 0)',
            direction: 'ltr',
            getPropertyValue: (name: string) => computed[name] ?? '',
          } as unknown as CSSStyleDeclaration)
        : real(element),
    );

    const copy = lift(item, {} as never, []);

    expect(copy.parentElement, 'the copy stands outside the section').toBe(document.body);
    for (const rung of SPACE_STEPS)
      expect(copy.style.getPropertyValue(spaceVariable(rung)), rung).toBe(px(scale.of(rung)));
  });
});
