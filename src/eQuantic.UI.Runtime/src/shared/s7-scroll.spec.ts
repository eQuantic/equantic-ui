import { describe, it, expect } from 'vitest';
import { lowerVisualNode } from './lowering';
import { effectiveStyle } from './style-atomizer';
import { photonTheme } from './design-system.generated';
import type { LoweringContext } from './lowering';
import type { VisualNodeValue } from './nodes';

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };
const box = (): VisualNodeValue =>
  ({
    nodeKind: 'box',
    style: { width: { kind: 'fixed', value: 10 }, height: { kind: 'fixed', value: 10 } },
  }) as unknown as VisualNodeValue;

/** Spec S7 client lowering — the LITERAL strings the C# S7ScrollRealizerTests pin. */
describe('S7 scroll semantics (C# cross-pin)', () => {
  it('pinned lowers to position: sticky at the offset', () => {
    const style = effectiveStyle(
      lowerVisualNode(
        { nodeKind: 'pinned', child: box(), offset: 8 } as unknown as VisualNodeValue,
        ctx,
      ),
    );
    expect(style).toContain('position: sticky');
    // One stretched to its parent's height has nowhere to travel (#2590).
    expect(style).toContain('height: fit-content');
    expect(style).toContain('top: 8px');
    // Chrome sits on its own plane, above anything the CONTENT can reach (the C# twin pins
    // the same literal). It was 1, which a merely raised card now out-stacks.
    expect(style).toContain('z-index: 100');
  });

  it('floating chrome outranks pinned chrome, so two of them do not tie', () => {
    // The C# twin pins the same rule. Reported by the site: a rail pinned on one page painted over
    // the header's open mega menu, because both are chrome and both were 100 — so document order
    // decided. The header's panel could not climb out either: its z-index lives inside the
    // header's own stacking context.
    const layer = (node: VisualNodeValue) =>
      Number(/z-index: (\d+)/.exec(effectiveStyle(lowerVisualNode(node, ctx)))?.[1]);

    const floating = layer({
      nodeKind: 'pinned',
      child: box(),
      offset: 0,
      float: true,
    } as unknown as VisualNodeValue);
    const pinned = layer({
      nodeKind: 'pinned',
      child: box(),
      offset: 96,
    } as unknown as VisualNodeValue);

    expect(floating).toBe(110);
    expect(pinned).toBe(100);
    expect(floating).toBeGreaterThan(pinned);
  });

  it('positioned layer rides the anchor', () => {
    const stack = {
      nodeKind: 'stack',
      align: 'topStart',
      children: [box(), { nodeKind: 'positioned', child: box(), top: 0, layer: 3 }],
    } as unknown as VisualNodeValue;
    const node = lowerVisualNode(stack, ctx);
    expect(effectiveStyle(node.children[1])).toContain('z-index: 3');
  });

  it('both-axis scroll is auto on both', () => {
    const style = effectiveStyle(
      lowerVisualNode(
        { nodeKind: 'scrollView', axis: 'both', child: box() } as unknown as VisualNodeValue,
        ctx,
      ),
    );
    expect(style).toContain('overflow-x: auto');
    expect(style).toContain('overflow-y: auto');
  });
});

/**
 * A scroll view anchors nothing (C# twin: ScrollAnchoringTests): its offset changes only because
 * someone changed it, as on Photon. Scroll anchoring moved it whenever a windowed list swapped the
 * rows above what was on screen, and a match the code editor's find had brought into view slid back
 * out of it.
 */
describe('scroll anchoring', () => {
  it('is off on every scroll view, whatever its axis', () => {
    for (const axis of ['vertical', 'horizontal', 'both']) {
      const style = effectiveStyle(
        lowerVisualNode({ nodeKind: 'scrollView', child: box(), axis } as unknown as VisualNodeValue, ctx),
      );
      expect(style).toContain('overflow-anchor: none');
    }
  });

  // A size fixed on the line's axis is not squeezed (#1186). The SAME cases S7ScrollRealizerTests pins.
  it('a scroller fixed on the line\'s axis is not squeezed', () => {
    const size = (value: number | null) =>
      value === null ? { kind: 'hug', value: 0 } : { kind: 'fixed', value };
    const style = (nodeKind: 'row' | 'column', width: number | null, height: number | null) =>
      effectiveStyle(
        lowerVisualNode(
          {
            nodeKind,
            gap: 0,
            main: 'start',
            cross: 'start',
            children: [
              {
                nodeKind: 'scrollView',
                axis: 'both',
                child: { nodeKind: 'box', style: {} },
                width: size(width),
                height: size(height),
              },
            ],
          } as unknown as VisualNodeValue,
          ctx,
        ).children[0],
      );

    expect(style('row', 540, null)).toContain('flex-shrink: 0');
    expect(style('column', null, 540)).toContain('flex-shrink: 0');
    expect(style('row', null, 540)).not.toContain('flex-shrink');
    expect(style('column', 540, null)).not.toContain('flex-shrink');
    expect(style('row', null, null)).not.toContain('flex-shrink');
  });
});
