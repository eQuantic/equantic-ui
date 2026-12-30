import { effectiveStyle } from './style-atomizer';
import { Border, ColorToken } from './value-types';
import { describe, expect, it } from 'vitest';
import type { ColorTokenValue, VisualNodeValue } from './nodes';
import { num } from './css-values';
import { lowerVisualNode, px, tokenValue } from './lowering';
import './web-frame-node';
import { StatelessComponent } from '../core/component';
import webFrameAttributes from './web-frame-attributes.fixture.json';

/**
 * Hydration-parity tests: these expectations are CROSS-PINNED with the C# WebRealizerTests — the
 * literal strings below also appear there, asserted against the SSR output. If either side drifts,
 * one of the two suites fails; hydration correctness is exactly this equality.
 */

const rgb = (r: number, g: number, b: number, a = 255) => ({ r, g, b, a });
const token = (
  light: [number, number, number],
  dark: [number, number, number],
): ColorTokenValue => (new ColorToken(rgb(...light), rgb(...dark)));

// PhotonTheme values (pinned by the C# DesignTokenTests).
const primaryBase = token([0x00, 0x50, 0xa0], [0x76, 0xba, 0xff]);
const borderStrong = token([0xc9, 0xce, 0xd6], [0x4c, 0x56, 0x64]);
const textPrimary = token([0x17, 0x1b, 0x21], [0xf2, 0xf4, 0xf7]);
const textMuted = token([0x5f, 0x6b, 0x7a], [0xac, 0xb7, 0xc5]);

const ctx = { textPrimary };

const box = (style: Record<string, unknown>, child?: VisualNodeValue): VisualNodeValue =>
  ({ nodeKind: 'box', style, child }) as VisualNodeValue;

describe('token → CSS formatting (mirrors C# TokenCss)', () => {
  it('formats light-dark pairs and collapses equal modes', () => {
    expect(tokenValue(primaryBase)).toBe('light-dark(#0050a0, #76baff)');
    expect(tokenValue(token([255, 255, 255], [255, 255, 255]))).toBe('#ffffff');
  });

  it('carries alpha as 8-digit hex', () => {
    // The scrim token: 40% light / 56% dark (0x66 / 0x8f) — pinned by the C# CSS generator tests too.
    expect(tokenValue(new ColorToken(rgb(0x0b, 0x0e, 0x12, 102), rgb(0, 0, 0, 143)))).toBe(
      'light-dark(#0b0e1266, #0000008f)',
    );
  });

  it('formats px like C# "0.##"', () => {
    expect(px(0)).toBe('0');
    expect(px(16)).toBe('16px');
    expect(px(3.5)).toBe('3.5px');
    expect(px(0.1)).toBe('0.1px');
  });

  // Each row is `TokenCss.Px` measured on .NET 10, and TokenCssPxTests pins the server's side (#729).
  it.each([
    [1.005, '1.01px'],
    [2.675, '2.68px'],
    [0.125, '0.13px'],
    [540.125, '540.13px'],
    [0.005, '0.01px'],
    [0.004, '0px'],
    [-0.001, '-0px'],
    [-0.005, '-0.01px'],
    [-1.005, '-1.01px'],
    [0.995, '1px'],
    [99.999, '100px'],
    [123456.79, '123456.8px'],
    [16777216, '16777220px'],
    [1e10, '10000000000px'],
    [3.3333333, '3.33px'],
    [1.5e-5, '0px'],
    [1234566.5, '1234566px'],
    [1234567.5, '1234568px'],
    [123456.25, '123456.2px'],
    [1000000.5, '1000000px'],
    [Number.NaN, 'NaNpx'],
    [Number.POSITIVE_INFINITY, 'Infinitypx'],
    [Number.NEGATIVE_INFINITY, '-Infinitypx'],
  ])('writes %f as the server writes it', (dp, text) => {
    expect(px(Math.fround(dp))).toBe(text);
  });

  // Each row is `TokenCss.Number` measured on .NET 10, which TokenCssPxTests pins too.
  it.each([
    [1.00005, '1.0001'],
    [0.33335, '0.3334'],
    [5e-5, '0.0001'],
    [-1e-5, '-0'],
    [-0, '-0'],
    [1234.5625, '1234.562'],
    [1.5e-7, '0'],
    [0.1, '0.1'],
  ])('writes the bare number %f as the server writes it', (value, text) => {
    expect(num(value)).toBe(text);
  });
});

describe('lowering — identity', () => {
  it("a node's key becomes the reconciler's key on the element it lowers to", () => {
    // The one Key both realizers read: Photon spells it into the path, the web hands it to the
    // keyed diff — so a virtualized row that changed position is moved, not rebuilt.
    const keyed = { ...box({}), key: '17' } as VisualNodeValue;
    expect(lowerVisualNode(keyed, ctx).key).toBe('17');
    expect(lowerVisualNode(box({}), ctx).key).toBeUndefined();
  });
});

describe('lowering — cross-pinned with the C# WebRealizer', () => {
  it('Box lowers to div with the EXACT pinned style string', () => {
    const node = lowerVisualNode(
      box({
        width: { kind: 'fixed', value: 120 },
        height: { kind: 'fixed', value: 40 },
        padding: { start: 16, top: 0, end: 16, bottom: 0 },
        background: primaryBase,
        cornerRadius: { topLeft: 10, topRight: 10, bottomRight: 10, bottomLeft: 10 },
        border: new Border(1, borderStrong as unknown as ColorToken),
      }),
      ctx,
    );

    expect(node.tag).toBe('div');
    // CROSS-PIN: this literal is asserted verbatim by WebRealizerTests.Box_ExactStyleString_CrossPin.
    expect(effectiveStyle(node)).toBe(
      'background-color: light-dark(#0050a0, #76baff); border-radius: 10px; border: 1px solid light-dark(#c9ced6, #4c5664); flex-shrink: 0; height: 40px; padding: 0 16px 0 16px; width: 120px',
    );
    // border-box and a target by the layout box's class, whose rule the theme's stylesheet states once (#2283).
    expect(node.attributes['class']?.split(' ')[0]).toBe('eq-box');
  });

  it('Row lowers to flex with spec defaults (cross center) and gap', () => {
    const row: VisualNodeValue = {
      nodeKind: 'row',
      gap: 8,
      main: 'spaceBetween',
      cross: 'center',
      children: [
        box({ width: { kind: 'fixed', value: 20 }, height: { kind: 'fixed', value: 20 } }),
      ],
    } as VisualNodeValue;

    const node = lowerVisualNode(row, ctx);
    expect(effectiveStyle(node)).toContain('display: flex');
    expect(effectiveStyle(node)).toContain('flex-direction: row');
    expect(effectiveStyle(node)).toContain('justify-content: space-between');
    expect(effectiveStyle(node)).toContain('align-items: center');
    expect(effectiveStyle(node)).toContain('gap: 8px');
  });

  it.each([
    ['start', 'flex-start'],
    ['center', 'safe center'],
    ['end', 'safe flex-end'],
    ['spaceBetween', 'space-between'],
  ] as const)('a line whose main axis is %s never pushes its start out of reach (#2596)', (main, css) => {
    for (const nodeKind of ['row', 'column'] as const) {
      const line = {
        nodeKind,
        gap: 0,
        main,
        cross: 'center',
        children: [box({ width: { kind: 'fixed', value: 20 }, height: { kind: 'fixed', value: 20 } })],
      } as VisualNodeValue;
      expect(effectiveStyle(lowerVisualNode(line, ctx)).split('; ')).toContain(`justify-content: ${css}`);
    }
  });

  it('Column defaults to stretch', () => {
    const column: VisualNodeValue = {
      nodeKind: 'column',
      gap: 0,
      main: 'start',
      cross: 'stretch',
      children: [],
    } as VisualNodeValue;
    expect(effectiveStyle(lowerVisualNode(column, ctx))).toContain('align-items: stretch');
  });

  it('Text lowers to a role-classed span with the ellipsis contract', () => {
    const text: VisualNodeValue = {
      nodeKind: 'text',
      content: 'Saldo disponível',
      role: 'caption',
      color: textMuted,
      maxLines: 1,
    } as VisualNodeValue;

    const node = lowerVisualNode(text, ctx);
    expect(node.tag).toBe('span');
    expect(node.attributes['class']).toMatch(/^eq-type-caption(?: |$)/);
    expect(effectiveStyle(node)).toContain('color: light-dark(#5f6b7a, #acb7c5)');
    expect(effectiveStyle(node)).toContain('white-space: pre');
    expect(effectiveStyle(node)).toContain('text-overflow: ellipsis');
    expect(node.children[0].textContent).toBe('Saldo disponível');
  });

  // #614: a text with no colour of its own writes none and inherits the foreground above it, or the
  // document's TextPrimary (the C# twin's WebLoweringVisitor.Text).
  it('Text with no colour inherits it, and honors StyleOverride', () => {
    const text: VisualNodeValue = {
      nodeKind: 'text',
      content: 'Continuar',
      role: 'label',
      maxLines: 1,
      styleOverride: { size: 15, lineHeight: 15, weight: 'semiBold', tracking: 0.1 },
    } as VisualNodeValue;

    const style = effectiveStyle(lowerVisualNode(text, ctx));
    expect(style).not.toContain('color:');
    expect(style).toContain('font-size: calc(0.9375 * var(--eq-rem))');
    expect(style).toContain('font-weight: 600');
    expect(style).toContain('letter-spacing: 0.006667em');
  });

  it('Text slants when the node asks for it', () => {
    const text: VisualNodeValue = {
      nodeKind: 'text',
      content: 'ementa',
      role: 'bodyM',
      maxLines: 0,
      italic: true,
    } as VisualNodeValue;

    expect(effectiveStyle(lowerVisualNode(text, ctx))).toContain('font-style: italic');
  });

  /**
   * The two things a RUN carries that the paragraph around it does not — and both were missing
   * from this side until 0.2.0-preview.28. The size one is the sharper story: the server sized a
   * markdown code span at 13.5 and hydration re-sized it to the paragraph's own size, so every
   * inline `code` on a documentation page grew the moment the page booted.
   */
  it('a rich run carries its own slant and its own size', () => {
    const text: VisualNodeValue = {
      nodeKind: 'text',
      content: '',
      role: 'bodyM',
      maxLines: 0,
      spans: [
        { content: 'plain ' },
        { content: 'emphasis', italic: true },
        { content: ' and ' },
        {
          content: 'code',
          mono: true,
          styleOverride: { size: 13.5, lineHeight: 20, weight: 'regular', tracking: 0 },
        },
      ],
    } as VisualNodeValue;

    const runs = lowerVisualNode(text, ctx).children;
    expect(effectiveStyle(runs[1])).toContain('font-style: italic');
    expect(effectiveStyle(runs[3])).toContain('font-size: clamp(6.75px, calc(0.84375 * var(--eq-rem)), 27px)');
    // An unemphasised run states nothing: a declaration nobody asked for is a class nobody shares.
    expect(effectiveStyle(runs[0])).not.toContain('font-style');
    expect(effectiveStyle(runs[0])).not.toContain('font-size');
  });

  /** #2825 (C# twin: InlineLinkTests): the paragraph inherits the `none` of a row or a column that paints nothing. */
  it('a run that links takes the pointer, and one that links nowhere takes none', () => {
    const text: VisualNodeValue = {
      nodeKind: 'text',
      content: '',
      role: 'bodyM',
      maxLines: 0,
      spans: [
        { content: 'Read the ' },
        { content: 'terms', destination: '/terms' },
        { content: ', not ' },
        { content: 'this', destination: 'javascript:alert(1)' },
      ],
    } as VisualNodeValue;

    const runs = lowerVisualNode(text, ctx).children;
    expect(runs.map((run) => effectiveStyle(run).includes('pointer-events: auto'))).toEqual([false, true, false, false]);
  });

  it('Pressable lowers to a neutralized button wiring onPressed to click', () => {
    let fired = false;
    const pressable: VisualNodeValue = {
      nodeKind: 'pressable',
      child: { nodeKind: 'text', content: 'Go', role: 'label', maxLines: 1 },
      onPressed: () => {
        fired = true;
      },
      label: 'Go',
    } as VisualNodeValue;

    const node = lowerVisualNode(pressable, ctx);
    expect(node.tag).toBe('button');
    expect(node.attributes['aria-label']).toBe('Go');
    // The button's reset is the class every pressable carries, whose rule the theme's stylesheet states once, and the
    // pointer an enabled one's (#2283): none of it is an atomic declaration of the element's (C# twin, WebRealizerTests).
    expect(node.attributes['class']).toBe('eq-pressable eq-press');
    expect(effectiveStyle(node)).not.toContain('background');
    expect(effectiveStyle(node)).not.toContain('border');
    expect(effectiveStyle(node)).not.toContain('cursor');

    (node.events['click'] as () => void)();
    expect(fired).toBe(true);
  });

  /** C# twin: WebLoweringVisitor's Pressable (tabindex) and CodeEditorCompletionTests (Photon). */
  it('Pressable that may not take the keyboard leaves the Tab order and cancels the focus move of its press', () => {
    let fired = false;
    const pressable: VisualNodeValue = {
      nodeKind: 'pressable',
      child: { nodeKind: 'text', content: 'Bold', role: 'label', maxLines: 1 },
      onPressed: () => {
        fired = true;
      },
      canRequestFocus: false,
    } as VisualNodeValue;

    const node = lowerVisualNode(pressable, ctx);
    expect(node.attributes['tabindex']).toBe('-1');
    let prevented = false;
    (node.events['mousedown'] as unknown as (event: unknown) => void)({
      preventDefault: () => {
        prevented = true;
      },
    });
    expect(prevented, 'the browser would otherwise move the focus to the pressable').toBe(true);
    (node.events['click'] as () => void)();
    expect(fired, 'the press itself still runs').toBe(true);

    const taking = lowerVisualNode({ ...pressable, canRequestFocus: undefined } as VisualNodeValue, ctx);
    expect(taking.attributes['tabindex']).toBeUndefined();
    expect(taking.events['mousedown']).toBeUndefined();
  });

  it('Pressable disabled that may not take the keyboard says so and still cancels its press (#1122)', () => {
    // A browser sends no mousedown from a disabled button, and takes the keyboard from the code all the same.
    const node = lowerVisualNode(
      {
        nodeKind: 'pressable',
        child: { nodeKind: 'text', content: 'X', role: 'label', maxLines: 1 },
        onPressed: () => {},
        disabled: true,
        canRequestFocus: false,
      } as VisualNodeValue,
      ctx,
    );
    expect(node.attributes['aria-disabled']).toBe('true');
    expect(node.attributes['disabled']).toBeUndefined();
    expect(node.events['click']).toBeUndefined();
    let prevented = false;
    (node.events['mousedown'] as unknown as (event: unknown) => void)({
      preventDefault: () => (prevented = true),
    });
    expect(prevented).toBe(true);
  });

  /** C# twin and Photon: APressableThatLentItselfIsOneStopTests. */
  it('Pressable that may not take the keyboard is the button it holds, and a press on that button is the button\'s (#2646)', () => {
    const words = (content: string) => ({ nodeKind: 'text', content, role: 'label', maxLines: 1 });
    const button = { nodeKind: 'pressable', child: words('Help'), onPressed: () => {}, label: 'Help' };
    const node = lowerVisualNode(
      { nodeKind: 'pressable', child: button, onPressed: () => {}, canRequestFocus: false } as VisualNodeValue,
      ctx,
    );
    expect([node.tag, node.attributes['role'], node.attributes['tabindex']]).toEqual(['span', undefined, undefined]);
    expect([node.children[0].tag, node.children[0].attributes['tabindex']]).toEqual(['button', undefined]);

    const wrapper = document.createElement('span');
    const inside = document.createElement('button');
    const text = document.createElement('b');
    wrapper.append(inside);
    inside.append(text);
    wrapper.addEventListener('mousedown', node.events['mousedown'] as unknown as EventListener);
    const keeps = (on: Element) => !on.dispatchEvent(new MouseEvent('mousedown', { bubbles: true, cancelable: true }));
    expect([keeps(wrapper), keeps(inside), keeps(text)], 'the wrapper keeps the keyboard where it is, the button takes it')
      .toEqual([true, false, false]);
  });

  /** A menu's row is no such pair: the keyboard stays on the trigger, whatever the press lands on in the row (#1812). */
  it('Pressable that may not take the keyboard and is not its content keeps every press inside from moving it (#2646)', () => {
    const words = (content: string) => ({ nodeKind: 'text', content, role: 'label', maxLines: 1 });
    const pin = { nodeKind: 'pressable', child: words('Pin'), onPressed: () => {}, label: 'Pin' };
    const row = { nodeKind: 'row', gap: 0, children: [words('Report'), pin] };
    for (const item of [{ child: pin, role: 'menuItem' }, { child: row, role: 'menuItem' }, { child: row }]) {
      const node = lowerVisualNode(
        { nodeKind: 'pressable', onPressed: () => {}, canRequestFocus: false, ...item } as unknown as VisualNodeValue,
        ctx,
      );
      expect(node.attributes['tabindex']).toBe('-1');
      const element = document.createElement('span');
      const inside = document.createElement('button');
      element.append(inside);
      element.addEventListener('mousedown', node.events['mousedown'] as unknown as EventListener);
      const moves = inside.dispatchEvent(new MouseEvent('mousedown', { bubbles: true, cancelable: true }));
      expect(moves, 'the browser would focus the button, and the menu closes with it').toBe(false);
    }
  });

  it('Pressable disabled swallows the handler and sets the attribute', () => {
    const pressable: VisualNodeValue = {
      nodeKind: 'pressable',
      child: { nodeKind: 'text', content: 'X', role: 'label', maxLines: 1 },
      onPressed: () => {},
      disabled: true,
    } as VisualNodeValue;

    const node = lowerVisualNode(pressable, ctx);
    expect(node.attributes['disabled']).toBe('');
    expect(node.events['click']).toBeUndefined();
    expect(effectiveStyle(node)).not.toContain('cursor');
  });

  /** C# twin: HitSlopTests (#622), where the lift goes through a child that draws no box and stops at one that does. */
  it('Pressable lifts nothing under a child that draws a box, whatever its classes are called (#2133)', () => {
    // `height:38px` hashes to `vc191n`: as `eq-vc191n`, the child read as an adaptive gate, which draws
    // no box, and the box under it was lifted in the browser and not on the server.
    const pressable: VisualNodeValue = {
      nodeKind: 'pressable',
      child: box(
        { width: { kind: 'fixed', value: 36 }, height: { kind: 'fixed', value: 38 } },
        box({ width: { kind: 'fixed', value: 16 } }),
      ),
      onPressed: () => {},
    } as VisualNodeValue;

    const node = lowerVisualNode(pressable, ctx);
    const child = node.children[0];
    expect(effectiveStyle(child)).toContain('height: 38px');
    expect(child.children[0].attributes['class'] ?? '').not.toContain('eq-lift');
  });

  it('Flexible lowers to basis-zero grow with min-width 0 (truncation contract)', () => {
    const row: VisualNodeValue = {
      nodeKind: 'row',
      gap: 0,
      main: 'start',
      cross: 'center',
      children: [
        {
          nodeKind: 'flexible',
          flex: 2,
          child: { nodeKind: 'text', content: 't', role: 'bodyM', maxLines: 0 },
        } as VisualNodeValue,
      ],
    } as VisualNodeValue;

    const wrapper = lowerVisualNode(row, ctx).children[0];
    expect(effectiveStyle(wrapper)).toContain('flex: 2 1 0%');
    expect(effectiveStyle(wrapper)).toContain('min-width: 0');
  });

  // The C# twin asserts the same two shapes (WebRealizerTests): a positive basis is what lets a
  // wrapping row break instead of squeezing, and the pair has to hash to the same class on both
  // sides or hydration repaints what SSR already drew.
  it('Flexible carries its own basis and shrink', () => {
    const row: VisualNodeValue = {
      nodeKind: 'row',
      gap: 0,
      main: 'start',
      cross: 'center',
      wrap: true,
      children: [
        {
          nodeKind: 'flexible',
          flex: 1,
          basis: 220,
          child: { nodeKind: 'text', content: 't', role: 'bodyM', maxLines: 0 },
        } as VisualNodeValue,
        {
          nodeKind: 'flexible',
          flex: 1,
          basis: 180,
          shrink: 0,
          child: { nodeKind: 'text', content: 't', role: 'bodyM', maxLines: 0 },
        } as VisualNodeValue,
      ],
    } as VisualNodeValue;

    const children = lowerVisualNode(row, ctx).children;
    expect(effectiveStyle(children[0])).toContain('flex: 1 1 220px');
    expect(effectiveStyle(children[1])).toContain('flex: 1 0 180px');
  });

  // `overflow` and `text-overflow` are inert on a non-replaced inline box, and a Text lowers to a
  // span — so without a display the ellipsis contract did nothing and a squeezed text painted out
  // of its parent.
  it('a single-line Text is a block, so the ellipsis contract applies', () => {
    const text: VisualNodeValue = {
      nodeKind: 'text',
      content: 'Saldo disponível',
      role: 'caption',
      maxLines: 1,
    } as VisualNodeValue;

    const style = effectiveStyle(lowerVisualNode(text, ctx));
    expect(style).toContain('display: block');
    expect(style).toContain('overflow: hidden');
    expect(style).toContain('text-overflow: ellipsis');
  });

  it('Spacer follows the flex axis (flexible and fixed)', () => {
    const row: VisualNodeValue = {
      nodeKind: 'row',
      gap: 0,
      main: 'start',
      cross: 'center',
      children: [
        { nodeKind: 'spacer', flex: 1, fixedLength: 0 } as VisualNodeValue,
        { nodeKind: 'spacer', flex: 0, fixedLength: 24 } as VisualNodeValue,
      ],
    } as VisualNodeValue;

    const node = lowerVisualNode(row, ctx);
    expect(effectiveStyle(node.children[0])).toBe('flex: 1 1 0%');
    expect(node.children[0].attributes['aria-hidden']).toBe('true');
    // flex-shrink precedes width — the C# HtmlStyle.ToCssString canonical order.
    expect(effectiveStyle(node.children[1])).toBe('flex-shrink: 0; width: 24px');

    const column = { ...row, nodeKind: 'column', cross: 'stretch' } as unknown as VisualNodeValue;
    expect(effectiveStyle(lowerVisualNode(column, ctx).children[1])).toBe(
      'flex-shrink: 0; height: 24px',
    );
  });

  // The title used to read "srcdoc wins": the node carried `source` and `document` as two nullable
  // strings and the realizer picked one. WebContent makes that unrepresentable on both sides, so
  // what is pinned now is that the ONE content value names the ONE attribute.
  it('WebFrame lowers to a sandboxed iframe — one content attribute, sandbox always present', () => {
    const frame: VisualNodeValue = {
      nodeKind: 'webFrame',
      content: { value: '<!doctype html><p>hello</p>', isInline: true },
      sandbox: 3, // Scripts | SameOrigin — the [Flags] number as it crosses the bridge
      title: 'Live preview',
      width: { kind: 'fill', value: 0 },
      height: { kind: 'fixed', value: 360 },
    } as unknown as VisualNodeValue;

    const node = lowerVisualNode(frame, ctx);
    expect(node.tag).toBe('iframe');
    expect(node.attributes['srcdoc']).toBe('<!doctype html><p>hello</p>');
    expect(node.attributes['src']).toBeUndefined();
    expect(node.attributes['sandbox']).toBe('allow-scripts allow-same-origin');
    expect(node.attributes['title']).toBe('Live preview');
    expect(effectiveStyle(node)).toContain('width: 100%');
    expect(effectiveStyle(node)).toContain('height: 360px');
    expect(effectiveStyle(node)).toContain('border: 0');

    // Locked frame: the attribute stays, EMPTY — omitting it would be no isolation at all.
    const locked = lowerVisualNode(
      {
        nodeKind: 'webFrame',
        content: { value: '/x', isInline: false },
        sandbox: 0,
      } as unknown as VisualNodeValue,
      ctx,
    );
    expect(locked.attributes['sandbox']).toBe('');
    expect(locked.attributes['src']).toBe('/x');
    expect(locked.attributes['srcdoc']).toBeUndefined();
  });

  // The server's half writes the fixture (WebFrameRealizerTests.TheAttributesArePinnedForTheBrowsersHalf):
  // every flag alone, the default, the locked frame and every flag at once. A capability one half hands
  // over and the other does not is a wallet that appears until the page finishes loading (#1228).
  it('WebFrame writes sandbox and allow as the server does, for every flag', () => {
    const table = webFrameAttributes as Record<string, { sandbox: string; allow: string | null }>;
    expect(Object.keys(table).length).toBeGreaterThan(10);
    for (const [sandbox, expected] of Object.entries(table)) {
      const node = lowerVisualNode(
        { nodeKind: 'webFrame', content: { value: '/x', isInline: false }, sandbox: Number(sandbox), title: 'Frame' } as unknown as VisualNodeValue,
        ctx,
      );
      expect({ sandbox: node.attributes['sandbox'], allow: node.attributes['allow'] ?? null }, `sandbox ${sandbox}`).toEqual(expected);
    }
  });

  // The C# side asserts the same thing in WebFrameRealizerTests.TheDefaultContentDrawsNeitherAttribute.
  it('WebFrame with no content draws neither attribute', () => {
    const empty = lowerVisualNode(
      { nodeKind: 'webFrame', sandbox: 1, title: 'Empty' } as unknown as VisualNodeValue,
      ctx,
    );
    expect(empty.attributes['src']).toBeUndefined();
    expect(empty.attributes['srcdoc']).toBeUndefined();
    expect(empty.attributes['title']).toBe('Empty');
  });

  it('a single line keeps its spaces, as Photon draws them (#983), and folds a break into the line', () => {
    const entry = {
      nodeKind: 'text',
      content: '  a  b',
      role: 'bodyM',
      maxLines: 1,
    } as VisualNodeValue;
    expect(effectiveStyle(lowerVisualNode(entry, ctx))).toContain('white-space: pre');
    expect(effectiveStyle(lowerVisualNode(entry, ctx))).not.toContain('nowrap');

    const broken = { ...entry, content: 'first\nsecond' } as unknown as VisualNodeValue;
    expect(effectiveStyle(lowerVisualNode(broken, ctx))).toContain('white-space: nowrap');
  });

  it('single-line MONO text keeps its spaces (nowrap would collapse the indentation)', () => {
    const code: VisualNodeValue = {
      nodeKind: 'text',
      content: '    private int _count;',
      role: 'bodyM',
      mono: true,
      maxLines: 1,
    } as VisualNodeValue;
    expect(effectiveStyle(lowerVisualNode(code, ctx))).toContain('white-space: pre');
    expect(effectiveStyle(lowerVisualNode(code, ctx))).not.toContain('white-space: nowrap');

    const label = { ...code, mono: false, content: 'a long\nlabel' } as unknown as VisualNodeValue;
    expect(effectiveStyle(lowerVisualNode(label, ctx))).toContain('white-space: nowrap');
  });

  it('Components expand via build(context) — the write-once client path', () => {
    // A component, as transpiled code makes one: the element engine builds a `UiComponent`, and the
    // lowering draws what its position built.
    class PayButton extends StatelessComponent {
      build(): VisualNodeValue {
        return box({ background: primaryBase, height: { kind: 'fixed', value: 40 } }, {
          nodeKind: 'text',
          content: 'Pay',
          role: 'label',
          maxLines: 1,
        } as VisualNodeValue);
      }
    }
    const component = new PayButton() as unknown as VisualNodeValue;

    const node = lowerVisualNode(component, ctx);
    expect(node.tag).toBe('div');
    expect(effectiveStyle(node)).toContain('background-color: light-dark(#0050a0, #76baff)');
    expect(node.children[0].tag).toBe('span');
  });
});

/**
 * FIXED means fixed. A flex item's `flex-shrink` is 1 by default, so a box with an explicit width
 * beside an overflowing sibling was quietly squeezed — the code editor's gutter lost width on
 * exactly the lines whose code ran past the viewport, and every line number in it slid left.
 * Photon never shrinks a fixed box; the web mirror must not either.
 */
describe('a fixed size does not shrink', () => {
  const fixed = (value: number) => ({ kind: 'fixed' as const, value });

  it('a fixed-width box refuses to shrink beside an overflowing sibling', () => {
    const gutter = box({ width: fixed(68) }, undefined);
    expect(effectiveStyle(lowerVisualNode(gutter as VisualNodeValue, ctx))).toContain(
      'flex-shrink: 0',
    );
  });

  it('a fixed-height row refuses to shrink in a column', () => {
    const row = {
      nodeKind: 'row',
      gap: 0,
      main: 'start',
      cross: 'center',
      height: fixed(18),
      children: [],
    } as unknown as VisualNodeValue;
    expect(effectiveStyle(lowerVisualNode(row, ctx))).toContain('flex-shrink: 0');
  });

  it('leaves HUG and FILL alone — those shrink by design (a long label ellipsizes)', () => {
    const hug = box({}, undefined);
    const fill = box({ width: { kind: 'fill' as const, value: 0 } }, undefined);
    expect(effectiveStyle(lowerVisualNode(hug as VisualNodeValue, ctx))).not.toContain(
      'flex-shrink',
    );
    expect(effectiveStyle(lowerVisualNode(fill as VisualNodeValue, ctx))).not.toContain(
      'flex-shrink',
    );
  });
});

/**
 * The web half of "a box with a decided height hands it down" — cross-pinned with the C#
 * DecidedHeightRealizerTests and with the engine's own DecidedHeightTests. CSS gives this for free
 * on the width and nothing on the height, so the height is said out loud.
 */
describe('a decided height reaches the child', () => {
  const bar = (height: unknown, child: Record<string, unknown>): VisualNodeValue =>
    ({
      nodeKind: 'box',
      style: { width: { kind: 'fill' }, height },
      child,
    }) as VisualNodeValue;

  const row = { nodeKind: 'row', gap: 8, children: [] };

  it('a hugging row inside a bar is told to fill it', () => {
    const node = lowerVisualNode(bar({ kind: 'fixed', value: 56 }, row), ctx);
    expect(effectiveStyle(node.children[0])).toContain('height: 100%');
  });

  it('a box that decided nothing says nothing', () => {
    const node = lowerVisualNode(bar({ kind: 'hug' }, row), ctx);
    expect(effectiveStyle(node.children[0])).not.toContain('height');
  });

  it('a child with its own height is never overruled', () => {
    const sized = { nodeKind: 'box', style: { height: { kind: 'fixed', value: 20 } } };
    const node = lowerVisualNode(bar({ kind: 'fixed', value: 56 }, sized), ctx);
    const style = effectiveStyle(node.children[0]);
    expect(style).toContain('height: 20px');
    expect(style).not.toContain('height: 100%');
  });
});
