import { describe, expect, it } from 'vitest';
import { ColorToken } from './value-types';
import { lowerVisualNode } from './lowering';
import './canvas-node';
import './hero-node';
import './focus-nodes';
import './measured-node';
import './sheet-surface-node';
import './web-frame-node';
import { effectiveStyle } from './style-atomizer';
import type { ColorTokenValue, VisualNodeValue } from './nodes';
import { FocusNode } from './components/FocusNode';

/**
 * A wrapper carries its child's WHOLE width contract (C# cross-pin:
 * WrapperLayoutTransparencyTests).
 *
 * Each of these stands between a Fill child and its flex parent, so it takes the child's 100% —
 * otherwise the child's own 100% resolves against a shrink-to-fit box and collapses. None of them
 * took the child's max-width, which left a full-width wrapper holding a narrower block: the child
 * pinned to the start edge, and a centring row with an item already filling it.
 */
const textPrimary: ColorTokenValue = new ColorToken({ r: 0x17, g: 0x1b, b: 0x21, a: 255 }, { r: 0xf2, g: 0xf4, b: 0xf7, a: 255 });
const ctx = { textPrimary };

const capped = () => ({
  nodeKind: 'box',
  style: { width: { kind: 'fill' }, maxWidth: 980 },
  child: { nodeKind: 'text', content: 'panel', role: 'bodyL', maxLines: 0 },
});

// The twin writes ATOMIC CLASSES, not inline style — `effectiveStyle` reconstructs the resting
// declarations from them, which is what the C# side writes literally.
const styleOf = (node: unknown): string =>
  effectiveStyle(node as { attributes: Record<string, string | undefined> });

// A model stands in for the real one: the lowering reads where the text door and the carets stand and
// closes over the rest (a press, a key), so a sheet at rest with its door at its corner is enough to lower
// the host and read its box.
const sheetController = () =>
  ({
    carets: [],
    inputBounds: { x: 0, y: 0, width: 10, height: 10 },
    focusNode: new FocusNode(),
  }) as unknown as never;

describe('a wrapper carries the whole width contract', () => {
  for (const [name, wrap] of [
    ['pressable', (child: unknown) => ({ nodeKind: 'pressable', child, onPressed: () => {} })],
    ['hoverable', (child: unknown) => ({ nodeKind: 'hoverable', child, onChanged: () => {} })],
    ['measured', (child: unknown) => ({ nodeKind: 'measured', child, onChanged: () => {} })],
    ['link', (child: unknown) => ({ nodeKind: 'link', child, destination: '/somewhere' })],
    ['adjustable', (child: unknown) => ({ nodeKind: 'adjustable', child, onAdjust: () => {} })],
    ['progress', (child: unknown) => ({ nodeKind: 'progress', child })],
    // The third role-bearing host, which forwarded neither half until #241.
    ['sheetSurface', (child: unknown) => ({ nodeKind: 'sheetSurface', child, model: sheetController(), notes: [] })],
  ] as const) {
    it(`${name} passes the cap through with the fill`, () => {
      const lowered = lowerVisualNode(wrap(capped()) as unknown as VisualNodeValue, ctx);

      expect(styleOf(lowered)).toContain('width: 100%');
      expect(styleOf(lowered)).toContain('max-width: 980px');
    });
  }

  // A canvas and a frame fill unless they state a width, and a grid when it says so (C# cross-pin:
  // EveryNodeThatStatesAWidth_FillsAcrossThroughAControl, #2938).
  for (const [name, child, across] of [
    ['a canvas', { nodeKind: 'canvas', draw: () => {}, width: { kind: 'fill' }, height: { kind: 'fixed', value: 40 } }, true],
    ['a canvas of a width of its own', { nodeKind: 'canvas', draw: () => {}, width: { kind: 'fixed', value: 60 }, height: { kind: 'fixed', value: 40 } }, false],
    ['a web frame', { nodeKind: 'webFrame', content: { value: 'https://example.com/', isInline: false }, title: 'x', sandbox: 0, width: { kind: 'fill' }, height: { kind: 'fixed', value: 40 } }, true],
    ['a grid that fills', { nodeKind: 'grid', columns: [{ kind: 'hug' }], children: [], width: { kind: 'fill' } }, true],
    ['a grid that does not', { nodeKind: 'grid', columns: [{ kind: 'hug' }], children: [] }, false],
  ] as const) {
    it(`a control around ${name} ${across ? 'takes the width it fills' : 'is as wide as it'}`, () => {
      const lowered = lowerVisualNode({ nodeKind: 'pressable', child, onPressed: () => {} } as unknown as VisualNodeValue, ctx);

      expect(styleOf(lowered).includes('width: 100%')).toBe(across);
    });
  }

  // Across alone: a height of 100% keeps a line as tall as its tallest item from stretching the control to it (C# cross-pin:
  // AControlAroundAPictureOrAGrid_LeavesItsHeightToItsLine, #2938).
  for (const [name, child] of [
    ['a canvas', { nodeKind: 'canvas', draw: () => {} }],
    ['a web frame', { nodeKind: 'webFrame', content: { value: 'https://example.com/', isInline: false }, title: 'x', sandbox: 0, width: { kind: 'fill' }, height: { kind: 'fill' } }],
    ['a grid', { nodeKind: 'grid', columns: [{ kind: 'hug' }], children: [], width: { kind: 'fill' }, height: { kind: 'fill' } }],
  ] as const) {
    it(`a control around ${name} leaves its height to its line`, () => {
      const lowered = lowerVisualNode({ nodeKind: 'pressable', child, onPressed: () => {} } as unknown as VisualNodeValue, ctx);

      expect(styleOf(lowered)).toContain('width: 100%');
      expect(styleOf(lowered)).not.toContain('height: 100%');
    });
  }

  it('the link carries the HEIGHT axis too, as the C# side always has', () => {
    // Half a contract is its own divergence: the C# realizer passes both axes through here, so a
    // Height=Fill child inside a Link filled on the server and hugged in the browser.
    const tall = {
      nodeKind: 'box',
      style: { height: { kind: 'fill' } },
      child: { nodeKind: 'text', content: 'x', role: 'bodyL', maxLines: 0 },
    };
    const lowered = lowerVisualNode(
      { nodeKind: 'link', child: tall, destination: '/somewhere' } as unknown as VisualNodeValue,
      ctx,
    );

    expect(styleOf(lowered)).toContain('height: 100%');
  });

  for (const [name, wrap] of [
    ['simulated', (child: unknown) => ({ nodeKind: 'simulated', child, state: {} })],
    ['inFlow', (child: unknown) => ({ nodeKind: 'inFlow', child })],
    ['hero', (child: unknown) => ({ nodeKind: 'hero', tag: 'photo', child })],
    ['inView', (child: unknown) => ({ nodeKind: 'inView', child, onChanged: () => {} })],
    ['measured', (child: unknown) => ({ nodeKind: 'measured', child, onChanged: () => {} })],
  ] as const) {
    it(`the whole contract reaches through a nested ${name}`, () => {
      // The first three are not in the sweep above — they emit no host of their own — so the only way
      // to exercise their arms is UNDER one that does. A `measured` emits one, and is read through too. `fills` walked them and `capsAt` did not,
      // which handed the role-bearing progress host the child's 100% and none of its maximum: a box
      // announced wider than the bar it names. C# cross-pin:
      // WrapperLayoutTransparencyTests.TheWholeWidthContractReachesThroughAWrapperTheSweepDoesNotList
      const lowered = lowerVisualNode(
        { nodeKind: 'progress', child: wrap(capped()) } as unknown as VisualNodeValue,
        ctx,
      );

      expect(styleOf(lowered)).toContain('width: 100%');
      expect(styleOf(lowered)).toContain('max-width: 980px');
    });
  }

  it('a child with no cap acquires none', () => {
    const plain = {
      nodeKind: 'box',
      style: { width: { kind: 'fill' } },
      child: { nodeKind: 'text', content: 'x', role: 'bodyL', maxLines: 0 },
    };
    const lowered = lowerVisualNode(
      { nodeKind: 'pressable', child: plain, onPressed: () => {} } as unknown as VisualNodeValue,
      ctx,
    );

    expect(styleOf(lowered)).toContain('width: 100%');
    expect(styleOf(lowered)).not.toContain('max-width');
  });
});

describe('a field in a corner of a stack', () => {
  const entry = { nodeKind: 'textEntry', value: '', label: 'Name', role: 'bodyL', lines: 1 };

  // C# cross-pin: WrapperLayoutTransparencyTests.AFieldInACornerOfAStack_StandsInItsCorner. The field's shell is as tall
  // as its container by its class, which centres the field in a row and is no fill.
  for (const [name, field] of [
    ['bare', entry],
    ['with a focus around it', { nodeKind: 'focus', child: entry }],
  ] as const) {
    it(`stands in its corner, ${name}`, () => {
      const lowered = lowerVisualNode(
        {
          nodeKind: 'stack',
          width: { kind: 'fixed', value: 300 },
          height: { kind: 'fixed', value: 400 },
          children: [{ nodeKind: 'positioned', child: field, top: 8, start: 8 }],
        } as unknown as VisualNodeValue,
        ctx,
      );

      const corner = styleOf((lowered as unknown as { children: unknown[] }).children[0]);
      expect(corner).toContain('top: 8px');
      expect(corner).not.toContain('bottom');
    });
  }

  it('is as tall as the row it stands in, and never under its own height', () => {
    const lowered = lowerVisualNode({ nodeKind: 'focus', child: entry } as unknown as VisualNodeValue, ctx);

    expect(styleOf(lowered)).toContain('height: 100%');
    expect(styleOf(lowered)).not.toContain('min-height');
  });
});
