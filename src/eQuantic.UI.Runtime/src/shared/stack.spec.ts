import { effectiveStyle } from './style-atomizer';
import { describe, expect, it } from 'vitest';
import {
  Box,
  BoxStyle,
  Column,
  Hoverable,
  LinearOpacityGradient,
  Drawing,
  OpacityMask,
  Positioned,
  RadialExtent,
  RadialOpacityGradient,
  OpacityStop,
  Text,
  Pressable,
  ScrollView,
  Stack,
  VectorDrawing,
  VectorPaint,
  VectorShape,
  VisualNode,
} from './vocabulary';
import { Border, CornerRadii, EdgeInsets, NO_COLOR, Point, SizeValue } from './value-types';
import { StatelessComponent } from '../core/component';
import type { HtmlNode } from '../core/types';

describe('Stack (spec A3) client lowering', () => {
  it('lowers to a single-cell grid with the cross-pinned positioned anchor', () => {
    const stack = new Stack('center');
    stack.add(new Box(new BoxStyle({ width: 40, height: 40 })));
    stack.add(new Positioned(new Box(new BoxStyle({ width: 16, height: 16 })), -4, -4));

    const node = stack.render();
    expect(effectiveStyle(node)).toContain('display: grid');
    expect(effectiveStyle(node)).toContain('position: relative');
    expect(effectiveStyle(node.children[0])).toContain(
      'align-items: center; display: flex; grid-area: 1 / 1; height: 100%; justify-content: center; ' +
        'width: 100%',
    );
    // Spec A3: paint order IS child order — each cell carries its DEPTH, so a child with a filter
    // (which creates a stacking context) can't jump above the siblings drawn after it.
    expect(effectiveStyle(node.children[0])).toContain('z-index: 1');
    // The SAME literal StackRealizerTests pins on the C# side (hydration parity).
    expect(effectiveStyle(node.children[1])).toBe(
      'inset-inline-end: -4px; position: absolute; top: -4px; z-index: 2',
    );
  });

  // C# twin: TheElementsAroundALayer_AreNoTarget_AndWhatItHoldsStillIs (#2865).
  it('puts no target around a layer, and what the layer holds still is one', () => {
    const empty = () => new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill }));
    const painted = () => new Box(new BoxStyle({ width: 40, height: 40, border: new Border(1, NO_COLOR) }));
    const mask = new LinearOpacityGradient(90, [new OpacityStop(0, 1), new OpacityStop(1, 0)]);
    const stack = new Stack();
    stack.add(painted());
    stack.add(new Positioned(painted(), 0, 0, null, 0));
    stack.add(new Pressable(empty(), () => {}));
    stack.add(new Text('words'));
    stack.add(new OpacityMask(mask, new Hoverable(empty(), () => {})));

    const cells = stack.render().children;
    const classes = (node: HtmlNode) => (node.attributes['class'] ?? '').split(' ');
    const walk = (node: HtmlNode): HtmlNode[] => [node, ...node.children.flatMap(walk)];

    expect(cells).toHaveLength(5);
    for (const cell of cells) {
      expect(classes(cell)[0]).toBe('eq-layer');
      expect(effectiveStyle(cell)).not.toContain('pointer-events');
    }
    for (const layer of cells.slice(0, 2)) {
      expect(classes(layer.children[0])).toContain('eq-box');
      expect(effectiveStyle(layer.children[0])).not.toContain('pointer-events');
    }
    expect(classes(cells[2].children[0])).toContain('eq-press');
    expect(classes(cells[3].children[0])).toContain('eq-type-bodyl');
    const boxes = walk(cells[4]).filter((node) => classes(node).includes('eq-box'));
    expect(boxes.map(effectiveStyle)).toEqual([expect.stringContaining('pointer-events: none')]);
  });

  it('places by fractions of the stack and shifts by fractions of the child', () => {
    const stack = new Stack();
    stack.add(
      new Positioned(
        new Box(new BoxStyle({ width: 100, height: 30 })),
        -16,
        null,
        null,
        null,
        0.25,
        null,
        null,
        0.5,
        -0.5,
        -1,
      ),
    );

    const anchor = effectiveStyle(stack.render().children[0]);
    // The SAME literals PositionedSpanTests pins on the C# side (hydration parity).
    expect(anchor).toContain('inset-inline-start: 50%');
    expect(anchor).toContain('top: calc(25% - 16px)');
    // Toward the end, through the token sheet's --eq-inline, which effectiveStyle reads as its fallback (#1568).
    expect(anchor).toContain('transform: translate(calc(1 * -50%), -100%)');
  });

  it('pins the opposite edge for a drawing at its parent width (the C# Fills twin)', () => {
    const art = new VectorDrawing(0, 0, 10, 10, [new VectorShape('M0 0L10 0L10 10Z', VectorPaint.solid({ r: 0, g: 0, b: 0, a: 255 } as never))]);
    const stack = new Stack();
    stack.add(new Positioned(new Drawing(art, SizeValue.fill), null, null, null, null, null, null, null, 0.5));

    const anchor = effectiveStyle(stack.render().children[0]);
    expect(anchor).toContain('inset-inline-start: 50%');
    expect(anchor).toContain('inset-inline-end: 0');
  });

  it('shifts by the child on a wrapper when both edges stretch the anchor (C# twin)', () => {
    const stack = new Stack();
    stack.add(new Positioned(
      new Box(new BoxStyle({ width: 100, height: 30 })),
      null,
      10,
      null,
      10,
      null,
      null,
      null,
      null,
      -0.5,
    ));

    const anchor = stack.render().children[0];
    expect(effectiveStyle(anchor)).not.toContain('transform');
    const wrapper = effectiveStyle(anchor.children[0]);
    expect(wrapper).toContain('width: fit-content');
    expect(wrapper).toContain('transform: translate(calc(1 * -50%), 0)');
  });

  it('lowers an end fraction alone to a percentage, and no shift to no transform', () => {
    const stack = new Stack();
    stack.add(new Positioned(new Box(new BoxStyle({ width: 40, height: 20 })), null, null, null, null, null, 0.1));

    const anchor = effectiveStyle(stack.render().children[0]);
    expect(anchor).toContain('inset-inline-end: 10%');
    expect(anchor).not.toContain('translate(');
  });

  it("carries a Positioned's key, bookmark and origin on its anchor (#940, the C# Decorate twin)", () => {
    const positioned = new Positioned(new Box(new BoxStyle({ width: 16, height: 16 })), 0, -28);
    positioned.bookmark = 'request';
    positioned.key = 'request-card';
    (positioned as unknown as { origin: string }).origin = 'Landing.cs:42';
    const stack = new Stack();
    stack.add(positioned);

    const anchor = stack.render().children[0];
    expect(anchor.attributes['id']).toBe('request');
    expect(anchor.key).toBe('request-card');
    expect(anchor.attributes['data-eq-origin']).toBe('Landing.cs:42');
    // The SAME declarations StackRealizerTests pins on the C# side (hydration parity).
    expect(effectiveStyle(anchor)).toContain('inset-inline-end: -28px; position: absolute; scroll-margin-top');
    expect(effectiveStyle(anchor)).toContain('top: 0; z-index: 1');
  });

  // A grid item's automatic minimum size is its min-content size, so a layer holding a horizontal
  // scroller would size the track to the widest line in the file and the stack would swell past
  // the box that contains it. The SAME axes StackRealizerTests pins on the C# side.
  it('caps a layer only on an axis it fills, or a scroller hugs (#698)', () => {
    const cell = (layer: VisualNode): string => {
      const stack = new Stack();
      stack.add(layer);
      return effectiveStyle(stack.render().children[0]);
    };
    const wide = (): Box => new Box(new BoxStyle({ width: 4000 }));

    const fillsAcross = cell(new ScrollView(wide(), 'horizontal', SizeValue.fill));
    expect(fillsAcross).toContain('min-width: 0');
    expect(fillsAcross).toContain('min-height: 0');

    const hugging = cell(new ScrollView(wide(), 'horizontal'));
    expect(hugging).toContain('min-width: 0');
    expect(hugging).toContain('min-height: 0');

    const fillingBox = cell(new Box(new BoxStyle({ width: SizeValue.fill, height: 20 })));
    expect(fillingBox).toContain('min-width: 0');
    expect(fillingBox).not.toContain('min-height');

    const fixedBox = cell(new Box(new BoxStyle({ width: 44, height: 24 })));
    expect(fixedBox).not.toContain('min-width');
    expect(fixedBox).not.toContain('min-height');

    const fixedScroller = cell(new ScrollView(wide(), 'horizontal', 300, 20));
    expect(fixedScroller).not.toContain('min-width');
    expect(fixedScroller).not.toContain('min-height');

    // A scroller further down sizes the track as one at the top does, and Photon caps it the same.
    const column = new Column(0);
    column.add(new ScrollView(wide(), 'horizontal'));
    const holding = cell(new Pressable(new Box(new BoxStyle({}), column), () => {}));
    expect(holding).toContain('min-width: 0');
    expect(holding).toContain('min-height: 0');

    // …and a size the layer fixed bounds the track already, so it keeps counting.
    const fixedHolder = cell(new Box(new BoxStyle({ width: 44 }), column));
    expect(fixedHolder).not.toContain('min-width');
    expect(fixedHolder).toContain('min-height: 0');
  });

  it('keeps the bookmark of a component it expands itself (#940, the C# twin)', () => {
    // A component, as transpiled code makes one, carrying a bookmark as any node does.
    class Builds extends StatelessComponent {
      constructor(private readonly built: VisualNode) {
        super();
      }
      build(): VisualNode {
        return this.built;
      }
    }
    const builds = (built: VisualNode, bookmark: string): VisualNode => {
      const component = new Builds(built);
      component.bookmark = bookmark;
      return component as unknown as VisualNode;
    };
    const stack = new Stack();
    stack.add(builds(new Positioned(new Box(new BoxStyle({ width: 16, height: 16 })), 0, 0), 'corner'));
    stack.add(builds(new Box(new BoxStyle({ width: 16, height: 16 })), 'layer'));

    const node = stack.render();
    expect(node.children[0].attributes['id']).toBe('corner');
    expect(node.children[1].children[0].attributes['id']).toBe('layer');
  });

  describe('a decoration past its surface (#1938)', () => {
    const field = (size: number) =>
      new OpacityMask(
        new RadialOpacityGradient(new Point(0.5, 0.5), RadialExtent.closestSide, [new OpacityStop(0, 1), new OpacityStop(1, 0)]),
        new Box(new BoxStyle({ width: size, height: size })),
      );

    it("paints a first child behind the content, inside a surface that clips (the C# StackRealizerTests twin)", () => {
      const stack = new Stack();
      stack.add(new Positioned(field(240), -60, -60));
      stack.add(new Box(new BoxStyle({ padding: EdgeInsets.all(16) }), new Text('slab')));
      const surface = new Box(new BoxStyle({ cornerRadius: new CornerRadii(20), clip: true }), stack);

      const rendered = surface.render();

      expect(effectiveStyle(rendered)).toContain('overflow: hidden');
      expect(effectiveStyle(rendered)).toContain('border-radius: 20px');
      const cells = rendered.children[0].children;
      expect(cells).toHaveLength(2);
      // The SAME literal StackRealizerTests pins on the C# side (hydration parity).
      expect(effectiveStyle(cells[0])).toBe('inset-inline-end: -60px; position: absolute; top: -60px; z-index: 1');
      expect(effectiveStyle(cells[1])).toContain('z-index: 2');
    });

    it('writes no overflow for a surface that does not clip', () => {
      const stack = new Stack();
      stack.add(new Positioned(field(240), -60, -60));
      const surface = new Box(new BoxStyle({ cornerRadius: new CornerRadii(20) }), stack);

      expect(effectiveStyle(surface.render())).not.toContain('overflow');
    });

    it("writes the edges that give the hero's field 92% by 96% of its stack", () => {
      const stack = new Stack('topStart', SizeValue.fill);
      stack.add(
        new Positioned(
          new OpacityMask(
            new RadialOpacityGradient(new Point(0.7, 0.35), RadialExtent.fraction(0.7, 0.7), [new OpacityStop(0.35, 1), new OpacityStop(0.76, 0)]),
            new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill })),
          ),
          -64,
          -80,
          64,
          80,
          null,
          null,
          0.04,
          0.08,
        ),
      );
      stack.add(new Text('profile'));

      const cells = stack.render().children;

      // 100% - (8% + 80px) + 80px = 92% across, and 100% + 64px - (4% + 64px) = 96% down. The SAME literal the C#
      // StackRealizerTests pins (hydration parity).
      expect(effectiveStyle(cells[0])).toBe(
        'bottom: calc(4% + 64px); inset-inline-end: -80px; inset-inline-start: calc(8% + 80px); position: absolute; top: -64px; z-index: 1',
      );
      expect(effectiveStyle(cells[0].children[0])).toContain('width: 100%');
      expect(effectiveStyle(cells[0].children[0])).toContain('height: 100%');
      expect(effectiveStyle(cells[1])).toContain('z-index: 2');
    });
  });
});
