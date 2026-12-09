import { describe, it, expect, beforeEach, afterEach } from 'vitest';
import { lowerVisualNode } from './lowering';
import {
  adaptiveGateOpen,
  adaptiveGateRules,
  effectiveStyle,
  isAdaptiveGate,
  resetAtomizerForTests,
} from './style-atomizer';
import { photonTheme } from './design-system.generated';
import { StatelessComponent } from '../core/component';
import type { HtmlNode } from '../core/types';
import { AdaptiveNode, Box, BoxStyle } from './vocabulary';
import type { LoweringContext } from './lowering';
import type { VisualNodeValue } from './nodes';

/** A write-once stateless twin: a component, which the element engine builds where it stands. */
class BuildsIt extends StatelessComponent {
  constructor(private readonly built: VisualNodeValue) {
    super();
  }

  build(): VisualNodeValue {
    return this.built;
  }
}

const styles = (node: HtmlNode): string[] => [effectiveStyle(node), ...node.children.flatMap(styles)];

/**
 * An adaptive node as transpiled code makes one, from the fields a literal would carry: the element
 * engine asks the node itself for the arm a size class resolves (`resolve`), which a literal cannot
 * answer, and the lowering then draws every arm as before.
 */
const adaptive = (fields: Record<string, unknown>): VisualNodeValue =>
  Object.assign(
    new AdaptiveNode(
      fields.compact as never,
      (fields.medium ?? null) as never,
      (fields.expanded ?? null) as never,
    ),
    fields,
  ) as unknown as VisualNodeValue;

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };
const marker = (): VisualNodeValue =>
  ({
    nodeKind: 'box',
    style: { width: { kind: 'fixed', value: 10 }, height: { kind: 'fixed', value: 10 } },
  }) as unknown as VisualNodeValue;

/** Spec S6 client lowering — gate classes and media blobs byte-identical to the C# realizer. */
describe('S6 adaptive lowering (C# cross-pin)', () => {
  beforeEach(() => resetAtomizerForTests());

  it('three variants gate as compact/medium/expanded, rules land in the registry', () => {
    const node = lowerVisualNode(
      adaptive({
        compact: marker(),
        medium: marker(),
        expanded: marker(),
      }) as unknown as VisualNodeValue,
      ctx,
    );
    expect(node.children).toHaveLength(3);
    // The range is IN the name (dp), so a design's own breakpoints need no shared registry.
    expect(node.children[0].attributes['class']).toBe('eq-vc600');
    expect(node.children[1].attributes['class']).toBe('eq-vm600-840');
    expect(node.children[2].attributes['class']).toBe('eq-vx840');

    const sheet = document.getElementById('eq-atomic') as HTMLStyleElement;
    const rules = [...(sheet.sheet?.cssRules ?? [])].map((r) => r.cssText).join('\n');
    expect(rules).toContain('min-width: 600px');
    expect(rules).toContain('min-width: 840px');
  });

  it('compact+expanded: compact serves the medium range (fallback parity with native)', () => {
    const node = lowerVisualNode(
      adaptive({ compact: marker(), expanded: marker() }) as unknown as VisualNodeValue,
      ctx,
    );
    expect(node.children).toHaveLength(2);
    expect(node.children[0].attributes['class']).toBe('eq-vc840');
  });

  it("custom thresholds gate at the DESIGN's breakpoint, not the spec's", () => {
    // The handoff header swaps nav↔hamburger at 1024 — gating at 840 is what let the nav overlap
    // the logo on tablets.
    const node = lowerVisualNode(
      adaptive({
        compact: marker(),
        expanded: marker(),
        expandedFrom: 1024,
      }) as unknown as VisualNodeValue,
      ctx,
    );
    expect(node.children[0].attributes['class']).toBe('eq-vc1024');
    expect(node.children[1].attributes['class']).toBe('eq-vx1024');

    const sheet = document.getElementById('eq-atomic') as HTMLStyleElement;
    const rules = [...(sheet.sheet?.cssRules ?? [])].map((r) => r.cssText).join('\n');
    expect(rules).toContain('min-width: 1024px');
  });

  it('a lone compact is not gated', () => {
    const node = lowerVisualNode(
      adaptive({ compact: marker() }) as unknown as VisualNodeValue,
      ctx,
    );
    expect(node.attributes['class'] ?? '').not.toContain('eq-v');
  });

  it('a fractional threshold names a gate a selector can reach (#669)', () => {
    // A dot in a selector opens a second class: `.eq-vc703.7037` is `eq-vc703` followed by
    // `.7037`, which cannot be one, so the browser dropped every rule of the gate and each arm
    // showed at every width. The SAME literals S6AdaptiveRealizerTests pins on the server.
    const node = lowerVisualNode(
      adaptive({
        compact: marker(),
        medium: marker(),
        expanded: marker(),
        expandedFrom: Math.fround(703.7037),
      }) as unknown as VisualNodeValue,
      ctx,
    );
    const gates = node.children.map((gate) => gate.attributes['class']);
    expect(gates).toEqual(['eq-vc600', 'eq-vm600-703_7037', 'eq-vx703_7037']);
    for (const gate of gates) expect(gate).toMatch(/^-?[_a-zA-Z][_a-zA-Z0-9-]*$/);
    expect(adaptiveGateRules('eq-vm600-703_7037').join('')).toBe(
      '.eq-vm600-703_7037{display:none}@media (min-width: 600px) and (max-width: 703.6837px){.eq-vm600-703_7037{display:contents}}',
    );
    expect(adaptiveGateRules('eq-vx703_7037').join('')).toBe(
      '.eq-vx703_7037{display:none}@media (min-width: 703.7037px){.eq-vx703_7037{display:contents}}',
    );
  });

  it.each([
    [1066.6667, 'eq-vx1066_6667', '@media (min-width: 1066.6667px)'],
    [2133.3333, 'eq-vx2133_3333', '@media (min-width: 2133.3333px)'],
    [1279.9999, 'eq-vx1279_9999', '@media (min-width: 1279.9999px)'],
  ])('a threshold of %d keeps its four decimals, as the server spells it', (from, gate, media) => {
    // The value arrives as the C# float it was authored as (eqc writes a float constant through
    // Math.fround), and both producers spell that single's exact value.
    const node = lowerVisualNode(
      adaptive({
        compact: marker(),
        expanded: marker(),
        expandedFrom: Math.fround(from),
      }) as unknown as VisualNodeValue,
      ctx,
    );
    expect(node.children[1].attributes['class']).toBe(gate);
    expect(adaptiveGateRules(gate)[1]).toBe(`${media}{.${gate}{display:contents}}`);
  });

  it("a spacer arm keeps its space on the parent's axis (#670)", () => {
    // The gates are display:contents, so an arm is laid out by the adaptive node's PARENT, and a
    // Spacer lowered on no axis lowered to nothing. Same literals as S6AdaptiveRealizerTests.
    const fixed = (length: number) =>
      ({ nodeKind: 'spacer', flex: 0, fixedLength: length }) as unknown as VisualNodeValue;
    const arms = () =>
      (adaptive({
        compact: fixed(24),
        expanded: fixed(64),
        expandedFrom: 980,
      })) as unknown as VisualNodeValue;
    const flex = (nodeKind: string, children: VisualNodeValue[]) =>
      ({
        nodeKind,
        gap: 0,
        main: 'start',
        cross: 'stretch',
        children,
      }) as unknown as VisualNodeValue;
    const text = (content: string) =>
      ({ nodeKind: 'text', content, role: 'bodyM' }) as unknown as VisualNodeValue;

    const down = lowerVisualNode(flex('column', [text('above'), arms(), text('below')]), ctx)
      .children[1].children;
    const across = lowerVisualNode(flex('row', [arms()]), ctx).children[0].children;

    expect(down).toHaveLength(2);
    expect(effectiveStyle(down[0].children[0])).toBe('flex-shrink: 0; height: 24px');
    expect(effectiveStyle(down[1].children[0])).toBe('flex-shrink: 0; height: 64px');
    expect(effectiveStyle(across[0].children[0])).toBe('flex-shrink: 0; width: 24px');
  });

  it('a positioned arm is anchored in its stack (#671)', () => {
    // An AdaptiveNode is no layer of its own: each ARM is, placed as a direct child would be.
    // Same literals as S6AdaptiveRealizerTests (the order is effectiveStyle's, alphabetical).
    const sized = (width: number, height: number) =>
      ({
        nodeKind: 'box',
        style: { width: { kind: 'fixed', value: width }, height: { kind: 'fixed', value: height } },
      }) as unknown as VisualNodeValue;
    const stack = {
      nodeKind: 'stack',
      align: 'topStart',
      children: [
        sized(400, 300),
        adaptive({
          compact: { nodeKind: 'box', style: {} },
          expanded: { nodeKind: 'positioned', child: sized(32, 32), top: 0, end: 0 },
          expandedFrom: 980,
        }),
      ],
    } as unknown as VisualNodeValue;

    const layer = lowerVisualNode(stack, ctx).children[1];

    expect(effectiveStyle(layer)).toBe('display: contents');
    expect(effectiveStyle(layer.children[0].children[0])).toContain('grid-area: 1 / 1');
    expect(effectiveStyle(layer.children[1].children[0])).toBe(
      'inset-inline-end: 0; position: absolute; top: 0; z-index: 2',
    );
  });

  it('an arm aligns itself in its line and spans its grid', () => {
    // The rest of what a parent reads off a direct child, placed on the arm. The node carries a
    // placement of its own that no arm asks for, and it is never read, so the compact arm stays
    // unaligned and unspanned. Same assertions as
    // S6AdaptiveRealizerTests.AnArm_AlignsItselfInItsLine_AndSpansItsGrid.
    const sized = (extra: Record<string, unknown>) =>
      ({
        nodeKind: 'box',
        style: { width: { kind: 'fixed', value: 10 }, height: { kind: 'fixed', value: 10 } },
        ...extra,
      }) as unknown as VisualNodeValue;
    const row = {
      nodeKind: 'row',
      gap: 0,
      main: 'start',
      cross: 'start',
      children: [
        adaptive({
          alignSelf: 'center',
          compact: marker(),
          expanded: sized({ alignSelf: 'end' }),
        }),
      ],
    } as unknown as VisualNodeValue;
    const grid = {
      nodeKind: 'grid',
      columns: [
        { kind: 'fill', value: 1 },
        { kind: 'fill', value: 1 },
      ],
      gap: 0,
      children: [
        adaptive({ gridSpan: 2, compact: marker(), expanded: sized({ gridSpan: 2 }) }),
      ],
    } as unknown as VisualNodeValue;

    const line = lowerVisualNode(row, ctx).children[0].children;
    const cells = lowerVisualNode(grid, ctx).children[0].children;

    expect(effectiveStyle(line[1].children[0])).toContain('align-self: flex-end');
    expect(effectiveStyle(line[0].children[0])).not.toContain('align-self');
    expect(effectiveStyle(cells[1].children[0])).toContain('grid-column: span 2');
    expect(effectiveStyle(cells[0].children[0])).not.toContain('grid-column');
  });

  // The SAME arms S6AdaptiveRealizerTests pins on the server, out of a component (#738): through one
  // component and through two, the arms a component builds are placed by the line or grid it stands in.
  it('a line and a grid see through a component to the arms it builds', () => {
    const sized = (extra: Record<string, unknown>) =>
      ({
        nodeKind: 'box',
        style: { width: { kind: 'fixed', value: 10 }, height: { kind: 'fixed', value: 10 } },
        ...extra,
      }) as unknown as VisualNodeValue;
    const marker = () => ({ nodeKind: 'box', style: {} }) as unknown as VisualNodeValue;
    const builds = (built: VisualNodeValue) => new BuildsIt(built) as unknown as VisualNodeValue;
    const twinArms = () => {
      const expanded = new Box(new BoxStyle({ width: 10, height: 10 }));
      expanded.alignSelf = 'end';
      return new AdaptiveNode(new Box(new BoxStyle({})), null, expanded) as unknown as VisualNodeValue;
    };
    const arms = (extra: Record<string, unknown>) =>
      (adaptive({ compact: marker(), expanded: sized(extra) })) as unknown as VisualNodeValue;
    const row = (child: VisualNodeValue) =>
      ({ nodeKind: 'row', gap: 0, main: 'start', cross: 'start', children: [child] }) as unknown as VisualNodeValue;
    const grid = {
      nodeKind: 'grid',
      columns: [
        { kind: 'fill', value: 1 },
        { kind: 'fill', value: 1 },
      ],
      gap: 0,
      children: [builds(arms({ gridSpan: 2 }))],
    } as unknown as VisualNodeValue;

    const twin = new BuildsIt(twinArms()) as unknown as VisualNodeValue;
    for (const child of [builds(builds(arms({ alignSelf: 'end' }))), twin]) {
      const line = lowerVisualNode(row(child), ctx).children[0].children;
      expect(effectiveStyle(line[1].children[0])).toContain('align-self: flex-end');
    }
    const cells = lowerVisualNode(grid, ctx).children[0].children;
    expect(effectiveStyle(cells[1].children[0])).toContain('grid-column: span 2');
  });

  it('the rule stops at the first node that is neither a component nor the arms', () => {
    const inner = {
      nodeKind: 'box',
      style: { width: { kind: 'fixed', value: 10 } },
      child: adaptive({
        compact: { nodeKind: 'box', style: {} },
        expanded: { nodeKind: 'box', style: {}, alignSelf: 'end' },
      }),
    } as unknown as VisualNodeValue;
    const row = {
      nodeKind: 'row',
      gap: 0,
      main: 'start',
      cross: 'start',
      children: [new BuildsIt(inner)],
    } as unknown as VisualNodeValue;

    expect(styles(lowerVisualNode(row, ctx)).join(';')).not.toContain('align-self');
  });

  it('the rules are the C# AdaptiveGates.Css blobs, byte for byte', () => {
    // The SAME literals S6AdaptiveRealizerTests pins on the server. The registry's cssText cannot
    // say this — a stylesheet reformats what it is given — so the strings are read before insertion.
    expect(adaptiveGateRules('eq-vc600').join('')).toBe(
      '.eq-vc600{display:contents}@media (min-width: 600px){.eq-vc600{display:none}}',
    );
    expect(adaptiveGateRules('eq-vm600-840').join('')).toBe(
      '.eq-vm600-840{display:none}@media (min-width: 600px) and (max-width: 839.98px){.eq-vm600-840{display:contents}}',
    );
    expect(adaptiveGateRules('eq-vx840').join('')).toBe(
      '.eq-vx840{display:none}@media (min-width: 840px){.eq-vx840{display:contents}}',
    );
  });
});

/**
 * Whether an arm is on screen, asked of the browser with the media condition its gate's CSS writes
 * — the question a keyboard shortcut declared inside the arm needs answered at every keypress.
 * Pinned at the thresholds themselves, where a range is off by one if it is off at all.
 */
describe('S6 which arm is on screen', () => {
  const happyDOM = (
    window as unknown as {
      happyDOM: { setViewport(viewport: { width: number; height: number }): void };
    }
  ).happyDOM;
  const at = (width: number) => happyDOM.setViewport({ width, height: 900 });

  afterEach(() => at(1024));

  it.each([
    [599, true, false, false],
    [600, false, true, false],
    [839, false, true, false],
    [840, false, false, true],
  ])('at %ipx: compact %s, medium %s, expanded %s', (width, compact, medium, expanded) => {
    at(width);
    expect(adaptiveGateOpen('eq-vc600')).toBe(compact);
    expect(adaptiveGateOpen('eq-vm600-840')).toBe(medium);
    expect(adaptiveGateOpen('eq-vx840')).toBe(expanded);
  });

  it('an open-ended middle arm stays shown past its threshold', () => {
    at(2000);
    expect(adaptiveGateOpen('eq-vm600')).toBe(true);
    at(599);
    expect(adaptiveGateOpen('eq-vm600')).toBe(false);
  });

  it('a fractional threshold is read back from the name at its decimals', () => {
    at(703);
    expect(adaptiveGateOpen('eq-vc703_7037')).toBe(true);
    expect(adaptiveGateOpen('eq-vx703_7037')).toBe(false);
    at(704);
    expect(adaptiveGateOpen('eq-vc703_7037')).toBe(false);
    expect(adaptiveGateOpen('eq-vx703_7037')).toBe(true);
  });

  it('a name that is not a gate hides nothing', () => {
    at(700);
    expect(adaptiveGateOpen('eq-something-else')).toBe(true);
  });

  it('a class that only starts as a gate does is no gate, and hides nothing (#2133)', () => {
    at(700);
    // An atomic class's hash can spell the start of a gate's name (`height:38px` is `vc191n`). Read as
    // a middle or expanded gate, its threshold was NaN, matched no width and took the element away.
    for (const name of [
      'eq-vc191n',
      'eq-vx191n',
      'eq-vm1a',
      'eq-vc0600',
      'eq-vc703_70',
      'eq-vx600-840',
      'eq-vc',
    ]) {
      expect(isAdaptiveGate(name), name).toBe(false);
      expect(adaptiveGateRules(name), name).toEqual([]);
      expect(adaptiveGateOpen(name), name).toBe(true);
    }
    for (const name of ['eq-vc600', 'eq-vm600-840', 'eq-vm600', 'eq-vx840', 'eq-vc703_7037']) {
      expect(isAdaptiveGate(name), name).toBe(true);
    }
  });
});

/**
 * The twin of the C# `AdaptiveNode.ResolveWidth` (#1465): the arm for a window's width at the node's own
 * thresholds, which the element tree the browser builds holds, missing arms falling back toward compact.
 */
describe('resolveWidth', () => {
  const compact = new Box();
  const medium = new Box();
  const expanded = new Box();

  it('picks the arm at the node own thresholds', () => {
    const node = new AdaptiveNode(compact, medium, expanded, { mediumFrom: 720, expandedFrom: 1100 });
    expect(node.resolveWidth(650)).toBe(compact);
    expect(node.resolveWidth(720)).toBe(medium);
    expect(node.resolveWidth(1099)).toBe(medium);
    expect(node.resolveWidth(1100)).toBe(expanded);
  });

  it('falls back toward compact where an arm is missing', () => {
    const node = new AdaptiveNode(compact, null, expanded, { expandedFrom: 1024 });
    expect(node.resolveWidth(900)).toBe(compact);
    expect(node.resolveWidth(1024)).toBe(expanded);
  });
});
