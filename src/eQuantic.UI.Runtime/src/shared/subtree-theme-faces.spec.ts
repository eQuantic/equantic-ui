/**
 * A theme over part of a page sets the faces of the text under it in the browser, through every render
 * the page makes (#2300): the scope its lowering writes on its child's own element survives a component
 * there lowered again alone, an inner section that appears later is the one written, and a family the
 * section ships is declared the first time the section lowers. The C# producer and the twin are compared
 * case by case in the parity fixture; what is checked here is what only the browser does.
 */

import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { StatefulComponent } from '../core/component';
import { componentLowerings } from './lowered-records';
import { atomicClass, declarationFor, hashState } from './style-atomizer';
import { photonTheme } from './design-system.generated';
import { FontFamily, TypeScale, type AppTheme } from './value-types';
import { Column, Directionality, LoopMotion, Pressable, Text, Theme } from './vocabulary';
import type { VisualNodeValue } from './nodes';

const nextFrame = () =>
  new Promise<void>((resolve) =>
    requestAnimationFrame(() => requestAnimationFrame(() => resolve())),
  );

const FRAUNCES = '"Fraunces", system-ui, -apple-system, sans-serif';
const NEWSREADER = '"Newsreader", system-ui, -apple-system, sans-serif';
const VICTOR_MONO = '"Victor Mono", ui-monospace, \'SFMono-Regular\', Menlo, Consolas, monospace';
const MONO_FALLBACK = "ui-monospace, 'SFMono-Regular', Menlo, Consolas, monospace";

/** The atomic class one face variable's declaration is drawn by, as both producers hash it. */
const variable = (name: string, value: string) => atomicClass(hashState(declarationFor(name, value)), 0);

/** Photon's theme with faces of its own: the section every case places. */
function faced(text: string, mono = 'Victor Mono'): AppTheme {
  return {
    ...photonTheme,
    textFamily: new FontFamily(text),
    monoFamily: new FontFamily(mono),
  } as AppTheme;
}

/** A page whose tree is what `tree` answers, and which can be told to build itself again. */
class Page extends StatefulComponent {
  constructor(private readonly tree: () => VisualNodeValue) {
    super();
  }

  build(): VisualNodeValue {
    return this.tree();
  }

  /** The page's own state changes: it builds and lowers whole. */
  rebuild(): void {
    this.setState(() => {});
  }
}

/**
 * A component whose root carries an inline variable of its own that moves with its state: a loop whose
 * start is ten times its count. A parent's inline tail on that root would be replayed over the new value.
 */
class Glider extends StatefulComponent {
  count = 0;

  build(): VisualNodeValue {
    const press = new Pressable(
      new Text(`glide: ${this.count}`, 'label'),
      () => this.setState(() => this.count++),
      {
        label: 'bump',
      },
    );
    return new LoopMotion(press, 'slideX', this.count / 10, 1, 1000) as unknown as VisualNodeValue;
  }
}

/** A component whose root is wrapped, once pressed, in a section of its own with other faces. */
class Rebrands extends StatefulComponent {
  pressed = false;

  build(): VisualNodeValue {
    const press = new Pressable(
      new Text('rebrand', 'label'),
      () => this.setState(() => (this.pressed = true)),
      {
        label: 'bump',
      },
    );
    return (this.pressed
      ? new Theme(faced('Newsreader'), press)
      : press) as unknown as VisualNodeValue;
  }
}

/** A component whose root reads left to right in a subtree of its own until it is pressed. */
class Unfences extends StatefulComponent {
  pressed = false;

  build(): VisualNodeValue {
    const press = new Pressable(
      new Text('unfence', 'label'),
      () => this.setState(() => (this.pressed = true)),
      {
        label: 'bump',
      },
    );
    return (this.pressed
      ? press
      : new Directionality('leftToRight', press)) as unknown as VisualNodeValue;
  }
}

function mount(page: Page): HTMLElement {
  const container = document.createElement('div');
  document.body.appendChild(container);
  page.mount(container);
  return container;
}

/** Presses the one button, counting what lowered, then has the page lower whole, for the DOM to compare with. */
async function pressAndCompare(page: Page, container: HTMLElement) {
  const before = componentLowerings();
  (container.querySelector('button[aria-label="bump"]') as HTMLElement).click();
  await nextFrame();
  const lowered = componentLowerings() - before;
  const patched = container.innerHTML;
  page.rebuild();
  await nextFrame();
  return { lowered, patched, whole: container.innerHTML };
}

/** The class attribute of the element a section's scope stands on, token by token, or none when no element carries one. */
function scopeClasses(container: HTMLElement): string[] {
  return (container.querySelector('.eq-face-scope')?.getAttribute('class') ?? '')
    .split(' ')
    .filter(Boolean);
}

/** A component whose build returns another, so the two share one root (review of #2315). */
class Outer extends StatefulComponent {
  build(): VisualNodeValue {
    return new Rebrands() as unknown as VisualNodeValue;
  }
}

/** A component beside the section that never changes: it lowers only when the whole page does. */
class Still extends StatefulComponent {
  build(): VisualNodeValue {
    return new Text('still', 'label') as unknown as VisualNodeValue;
  }
}

function column(...children: unknown[]): VisualNodeValue {
  const node = new Column(0);
  for (const child of children) node.add(child as never);
  return node as unknown as VisualNodeValue;
}

beforeEach(() => {
  document.body.innerHTML = '';
});

describe('a section keeps its faces through the renders the page makes', () => {
  it('keeps the scope on the root of a component lowered again, whose own inline variable moved', async () => {
    const page = new Page(
      () => new Theme(faced('Fraunces'), new Glider()) as unknown as VisualNodeValue,
    );
    const container = mount(page);
    expect(scopeClasses(container)).toEqual(
      expect.arrayContaining([
        'eq-face-scope',
        variable('--eq-font-family', FRAUNCES),
        variable('--eq-font-mono', VICTOR_MONO),
      ]),
    );

    const { patched, whole } = await pressAndCompare(page, container);

    expect(patched, 'the loop starts where its new state says, and the scope is still there').toBe(
      whole,
    );
    expect(whole).toContain('--eq-loop-from: 10%');
    expect(scopeClasses(container)).toEqual(
      expect.arrayContaining([
        'eq-face-scope',
        variable('--eq-font-family', FRAUNCES),
        variable('--eq-font-mono', VICTOR_MONO),
      ]),
    );
  });

  it('does not patch alone the child of a section, which gains a section of its own: one class per variable', async () => {
    const page = new Page(() => column(new Theme(faced('Fraunces'), new Rebrands()), new Still()));
    const container = mount(page);

    const { lowered, patched, whole } = await pressAndCompare(page, container);

    expect(
      lowered,
      'the section read what its child lowered to, so the page lowered whole, its other component too',
    ).toBe(2);
    expect(patched).toBe(whole);
    const classes = scopeClasses(container);
    expect(classes.filter((name) => name === 'eq-face-scope')).toHaveLength(1);
    expect(classes).toContain(variable('--eq-font-family', NEWSREADER));
    expect(classes, 'the inner section is the nearest').not.toContain(
      variable('--eq-font-family', FRAUNCES),
    );
  });

  it('does not patch alone a child the section reached through another component that shares its root', async () => {
    const page = new Page(() => column(new Theme(faced('Fraunces'), new Outer()), new Still()));
    const container = mount(page);

    const { lowered, patched, whole } = await pressAndCompare(page, container);

    expect(
      lowered,
      'both components that share the root were reached, so the page lowered whole',
    ).toBe(3);
    expect(patched).toBe(whole);
    const classes = scopeClasses(container);
    expect(classes.filter((name) => name === 'eq-face-scope')).toHaveLength(1);
    expect(classes).toContain(variable('--eq-font-family', NEWSREADER));
    expect(classes).not.toContain(variable('--eq-font-family', FRAUNCES));
  });
});

/**
 * The design's open question on `Directionality` (#2300): its lowering decides `dir` from its child's
 * attributes and never says it read them, so a component under it whose own inner `Directionality` goes
 * is patched alone, and the outer direction is never written. Recorded as failing: Bug #2309 is the fix, and
 * the day it lands this case fails, and comes out as a plain `it`.
 */
describe('a direction keeps itself through the renders the page makes', () => {
  it.fails(
    'writes the outer direction on a child whose own direction went, as a whole lowering does (#2309)',
    async () => {
      const page = new Page(
        () => new Directionality('rightToLeft', new Unfences()) as unknown as VisualNodeValue,
      );
      const container = mount(page);
      expect((container.firstElementChild as HTMLElement).getAttribute('dir')).toBe('ltr');

      const { patched, whole } = await pressAndCompare(page, container);

      expect(whole).toContain('dir="rtl"');
      expect(patched).toBe(whole);
    },
  );
});

describe('a family a section ships', () => {
  /** The document's font set, enough for the declarations to run: none of its faces fails here. */
  const fonts = { forEach: () => {}, addEventListener: () => {} };

  beforeEach(() => {
    vi.resetModules();
    Object.defineProperty(document, 'fonts', { configurable: true, value: fonts });
    vi.stubGlobal('fetch', () => Promise.resolve({ ok: true, text: () => Promise.resolve('') }));
  });

  afterEach(() => {
    delete (document as { fonts?: unknown }).fonts;
    document.querySelectorAll('style').forEach((element) => element.remove());
    vi.unstubAllGlobals();
  });

  /** The families the document's `@font-face` rules declare. */
  function declaredFamilies(): string[] {
    const families: string[] = [];
    for (const sheet of Array.from(document.styleSheets))
      for (const rule of Array.from(sheet.cssRules) as CSSFontFaceRule[])
        if (rule.cssText.startsWith('@font-face'))
          families.push(rule.style.getPropertyValue('font-family').replace(/"/g, ''));
    return families;
  }

  it('is declared in the document the first time the section lowers', async () => {
    // The modules were reset, so the runtime is loaded again as the bundle loads it: the lowering
    // builds through the element engine its export barrel registers.
    await import('./runtime-exports');
    const { lowerVisualNode } = await import('./lowering');
    const vocabulary = await import('./vocabulary');
    const values = await import('./value-types');
    const { photonTheme: theme } = await import('./design-system.generated');
    const shipped = new values.FontFamily(
      'Fraunces',
      new values.FontFile('Acme.App', 'eQuantic.UI.Fonts/Fraunces.ttf', 400, 400),
    );
    const section = {
      ...theme,
      textFamily: shipped,
      monoFamily: new values.FontFamily('Victor Mono'),
    } as AppTheme;

    lowerVisualNode(
      new vocabulary.Theme(section, new vocabulary.Text('Pricing', 'bodyM')) as never,
      {
        textPrimary: theme.textPrimary,
      },
    );
    await new Promise((resolve) => setTimeout(resolve, 0));

    expect(declaredFamilies()).toContain('Fraunces');
  });
});

/**
 * A component under a section measures in the face its text is drawn in (#2300): a code block's column
 * is measured in the section's code face, which the context resolves where it stands, before the owner's
 * measurer, which answers the page's theme, is asked.
 */
describe('a section measures in its faces', () => {
  beforeEach(() => {
    vi.resetModules();
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("hands the canvas the section's code face for a code block under it", async () => {
    const fonts: string[] = [];
    let current = '';
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({
      get font() {
        return current;
      },
      set font(value: string) {
        current = value;
        fonts.push(value);
      },
      measureText: (text: string) => ({ width: text.length * 7 }),
    } as unknown as CanvasRenderingContext2D);
    await import('./runtime-exports');
    const { lowerVisualNode } = await import('./lowering');
    const vocabulary = await import('./vocabulary');
    const values = await import('./value-types');
    const { CodeBlock } = await import('./components/CodeBlock');
    const { photonTheme: theme } = await import('./design-system.generated');
    const section = {
      ...theme,
      textFamily: new values.FontFamily('Fraunces'),
      monoFamily: new values.FontFamily('Victor Mono'),
    } as AppTheme;

    lowerVisualNode(new vocabulary.Theme(section, new CodeBlock('let x = 1;', 'csharp')) as never, {
      textPrimary: theme.textPrimary,
    });

    expect(fonts.length, 'the block measured its gutter and its column').toBeGreaterThan(0);
    for (const font of fonts)
      expect(font, 'measured in the code face').toMatch(/px "Victor Mono", /);
  });
  it("measures a section that names no code face in the platform's, under a page whose theme names one", async () => {
    const fonts: string[] = [];
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({
      set font(value: string) {
        fonts.push(value);
      },
      measureText: (text: string) => ({ width: text.length * 7 }),
    } as unknown as CanvasRenderingContext2D);
    const { measurePhotonText, setPhotonTheme } = await import('./photon-context');
    const values = await import('./value-types');
    const { photonTheme: theme } = await import('./design-system.generated');
    setPhotonTheme({ ...theme, monoFamily: new values.FontFamily('Probe Mono') } as AppTheme);
    // What the page's theme stylesheet declares for its code face on `:root`.
    document.documentElement.style.setProperty('--eq-font-mono', `"Probe Mono", ${MONO_FALLBACK}`);
    const plain = { ...theme, textFamily: undefined, monoFamily: undefined } as AppTheme;

    measurePhotonText(
      'let x = 1;',
      { size: 13, lineHeight: 20, weight: 'regular', tracking: 0, mono: true },
      TypeScale.none,
      plain,
    );

    document.documentElement.style.removeProperty('--eq-font-mono');
    expect(fonts).toEqual([`400 13px ${MONO_FALLBACK}`]);
  });
  /**
   * A bridge drawn in a theme of its own (`VisualNodeComponent`) is a themed subtree, as Photon draws it in its
   * frame's theme (review of #2315): where its faces differ from the document's, its root carries the face scope,
   * and its text is measured and drawn in the bridge's faces, a section inside it compared with them. Where they
   * are the document's, nothing is written and the text is measured in the document's stack.
   */
  async function bridge(
    theme: (base: AppTheme, family: (name: string) => unknown) => AppTheme,
    content: 'code' | 'list',
  ) {
    const fonts: string[] = [];
    vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({
      set font(value: string) {
        fonts.push(value);
      },
      measureText: (text: string) => ({ width: text.length * 7 }),
    } as unknown as CanvasRenderingContext2D);
    await import('./runtime-exports');
    const values = await import('./value-types');
    const slots = await import('./theme-slots');
    const { VisualNodeComponent } = await import('./visual-node-component');
    const { CodeBlock } = await import('./components/CodeBlock');
    const { List } = await import('./components/List');
    const { ListItem } = await import('./components/ListItem');
    const { photonTheme: base } = await import('./design-system.generated');
    const code = new CodeBlock('let x = 1;', 'csharp');
    const node =
      content === 'code'
        ? code
        : new List([new ListItem(code)], true, new slots.ListTheme({ itemHeight: 61 }));
    const drawn = new VisualNodeComponent(
      node as never,
      theme(base, (name) => new values.FontFamily(name)),
    ).render();
    return { drawn, fonts, markup: JSON.stringify(drawn) };
  }

  it("scopes the root of a bridge whose faces differ from the document's, and measures in its faces", async () => {
    const { drawn, fonts } = await bridge(
      (base, family) => ({ ...base, monoFamily: family('Victor Mono') }) as AppTheme,
      'code',
    );

    expect((drawn.attributes['class'] ?? '').split(' ')).toEqual(
      expect.arrayContaining(['eq-face-scope', variable('--eq-font-mono', VICTOR_MONO)]),
    );
    expect(fonts.length).toBeGreaterThan(0);
    for (const font of fonts)
      expect(font, 'measured in the face it is drawn in').toMatch(/px "Victor Mono", /);
  });

  it("measures and draws a styled list in such a bridge in one face, its section being the bridge's", async () => {
    const { drawn, fonts, markup } = await bridge(
      (base, family) => ({ ...base, monoFamily: family('Victor Mono') }) as AppTheme,
      'list',
    );

    expect((drawn.attributes['class'] ?? '').split(' ')).toEqual(
      expect.arrayContaining(['eq-face-scope', variable('--eq-font-mono', VICTOR_MONO)]),
    );
    expect(
      markup.split('eq-face-scope').length - 1,
      "the list's own theme has the bridge's faces",
    ).toBe(1);
    expect(fonts.length).toBeGreaterThan(0);
    for (const font of fonts)
      expect(font, 'measured in the face it is drawn in').toMatch(/px "Victor Mono", /);
  });

  it("writes nothing for a bridge whose faces are the document's, and measures in the document's stack", async () => {
    const { fonts, markup } = await bridge((base) => ({ ...base }) as AppTheme, 'code');

    expect(markup).not.toContain('eq-face-scope');
    expect(fonts.length).toBeGreaterThan(0);
    for (const font of fonts) expect(font).toMatch(/px ui-monospace, /);
  });

  it("hands a plain owner's measurer the section's theme with the style it resolved", async () => {
    await import('./runtime-exports');
    const { lowerVisualNode } = await import('./lowering');
    const vocabulary = await import('./vocabulary');
    const values = await import('./value-types');
    const { CodeBlock } = await import('./components/CodeBlock');
    const { photonTheme: theme } = await import('./design-system.generated');
    const section = { ...theme, monoFamily: new values.FontFamily('Victor Mono') } as AppTheme;
    const asked: unknown[][] = [];
    const owner = {
      theme,
      typeScale: TypeScale.none,
      density: 'comfortable',
      measureText: (...args: unknown[]) => {
        asked.push(args);
        return 70;
      },
      monoAdvance: () => 7,
    };

    lowerVisualNode(new vocabulary.Theme(section, new CodeBlock('let x = 1;', 'csharp')) as never, {
      textPrimary: theme.textPrimary,
      componentContext: owner,
    });

    expect(asked.length).toBeGreaterThan(0);
    for (const [, style, faces] of asked) {
      expect((style as { family?: { name: string } }).family?.name).toBe('Victor Mono');
      expect(faces, 'the faces the stack behind the family is read from').toBe(section);
    }
  });
});

/**
 * The copy a sorted item is carried as is laid over the page outside the app's root, so it takes what the item
 * inherits with it (#2117): the face variables of the section it stands in among them, or the code inside a
 * dragged row of a section is shown in the document's code face until it is dropped (review of #2315).
 */
describe("a carried item's copy keeps its section's faces", () => {
  afterEach(() => {
    document.body.innerHTML = '';
    vi.restoreAllMocks();
  });

  it('carries the face variables the item inherits from its section', async () => {
    const { lift } = await import('../dom/carry');
    const section = document.createElement('div');
    const item = document.createElement('div');
    section.appendChild(item);
    document.body.appendChild(section);
    // happy-dom resolves no INHERITED custom property, so the item's computed style is the one a browser reports
    // under a section's scope: the two variables the scope declares, inherited, beside the font it computes.
    const computed: Record<string, string> = {
      '--eq-font-family': FRAUNCES,
      '--eq-font-mono': VICTOR_MONO,
    };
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
    expect(copy.style.getPropertyValue('--eq-font-family')).toBe(FRAUNCES);
    expect(copy.style.getPropertyValue('--eq-font-mono')).toBe(VICTOR_MONO);
  });
});
