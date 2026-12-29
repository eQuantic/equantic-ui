import { describe, expect, it } from 'vitest';
import { Anchored, Box, Flexible, Group, Image, Pinned, Positioned, Pressable, Row, Spacer, Stack, Text } from '../index';
import { UI$flexible } from './components/UI$flexible';
import { UI$spacer } from './components/UI$spacer';
import { photonTheme } from './design-system.generated';
import { lowerVisualNode } from './lowering';
import type { LoweringContext } from './lowering';
import { effectiveStyle } from './style-atomizer';
import { SizeValue } from './value-types';
import { AdaptiveNode, Theme } from './vocabulary';
import { thrownType } from '../utils/test-thrown-type';

/**
 * The weight an app writes is the weight that renders (#680), on the twin. C# cross-pin:
 * FlexibleWeightTests asserts the same declarations from the server render, so the browser adopts
 * the server's DOM instead of repainting it.
 *
 * The C# constructor raised a zero weight to 1 and this twin never did: `Flexible(child, flex: 0,
 * basis: 540)` was `flex: 1 1 540px` on the server and `flex: 0 1 540px` here. Both now write the
 * zero, and both refuse a negative where it is written.
 */
const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };

/** The style of a Flexible lowered inside a row, as the C# suite reads it. */
function styleOf(flexible: Flexible): string {
  const row = new Row(0);
  row.add(flexible);
  return effectiveStyle(lowerVisualNode(row as never, ctx).children[0]) ?? '';
}

/** The style of the element that stands in a Flexible's slot. */
function slotOf(child: unknown): string {
  const row = new Row(0);
  row.add(new Flexible(child as never));
  return effectiveStyle(lowerVisualNode(row as never, ctx).children[0].children[0]) ?? '';
}

describe('a Flexible of weight zero (C# cross-pin)', () => {
  it('is written as zero and keeps its basis', () => {
    expect(styleOf(UI$flexible(new Text('t'), 0, 540))).toContain('flex: 0 1 540px');
    expect(styleOf(new Flexible(new Text('t'), 0, 540, 0))).toContain('flex: 0 0 540px');
  });

  it('starts from its content without a basis, where a weighted child keeps 0%', () => {
    expect(styleOf(new Flexible(new Text('t'), 0))).toContain('flex: 0 1 auto');
    expect(styleOf(new Flexible(new Text('t'), 2))).toContain('flex: 2 1 0%');
  });

  it('holds a pinned child that fills no height, so an anchor does not span the stack for it (#2590)', () => {
    const stack = new Stack();
    const box = new Box({ width: { kind: 'fixed', value: 30 }, height: { kind: 'fill' } } as never);
    stack.add(Object.assign(new Positioned(new Pinned(box)), { start: 0, bottom: 10 }));
    const style = effectiveStyle(lowerVisualNode(stack as never, ctx).children[0]) ?? '';
    expect(style).toContain('bottom: 10px');
    expect(style).not.toContain('top:');
  });

  it('is a grid of one cell whatever its weight, so its child fills it on both axes (#2590)', () => {
    for (const [flex, basis] of [[1, 0], [0, 0], [0, 540], [2, 540]]) {
      const style = styleOf(new Flexible(new Text('t'), flex, basis));
      expect(style).toContain('display: grid');
      expect(style).toContain('grid-template-columns: 100%');
      expect(style).toContain('grid-template-rows: minmax(0, 1fr)');
    }
  });

  it('makes a cell of what takes its child’s size, at the start of the axes the child keeps (#2590)', () => {
    const fixed = { width: { kind: 'fixed', value: 60 }, height: { kind: 'fixed', value: 24 } };
    const wrappers: Record<string, (box: Box) => unknown> = {
      pressable: (box) => new Pressable(box, () => {}),
      'pressable around a theme': (box) => new Pressable(new Theme({ ...photonTheme }, box) as never, () => {}),
      group: (box) => new Group(box, { label: 'group' }),
      anchor: (box) => new Anchored(box, new Text('panel')),
    };
    for (const [name, wrap] of Object.entries(wrappers)) {
      const filled = slotOf(wrap(new Box()));
      expect(filled, name).toContain('display: grid');
      expect(filled, name).not.toMatch(/(justify|align)-self|(^|; )width/);
      const kept = slotOf(wrap(new Box(fixed as never)));
      expect(kept, name).toContain('justify-self: start');
      expect(kept, name).toContain('align-self: start');
    }
    const pinned = slotOf(new Pinned(new Box()));
    expect(pinned).toContain('align-self: start');
    expect(pinned).not.toContain('justify-self');
  });

  it('makes a cell of a button around an image, at the start of the axis its aspect decides (#2590, #682)', () => {
    const fill = SizeValue.fill;
    const around = (width: unknown, height: unknown) =>
      slotOf(new Pressable(new Image('/a.png', width as never, height as never, 'cover', '', null, undefined, undefined, 1, 2), () => {}));
    for (const [width, height] of [[60, 30], [fill, undefined], [fill, 30], [undefined, fill], [60, fill], [fill, fill]]) {
      const style = around(width, height);
      expect(style.includes('justify-self: start'), JSON.stringify([width, height])).toBe(width !== fill);
      expect(style.includes('align-self: start'), JSON.stringify([width, height])).toBe(height !== fill);
    }
  });

  it('sizes what an arm holds by that arm alone, and what wraps the arms by them all (#2590)', () => {
    const fixed = new Box({ width: { kind: 'fixed', value: 60 }, height: { kind: 'fixed', value: 24 } } as never);
    const button = (box: Box) => new Pressable(box, () => {});
    for (const boxes of [
      [new Box(), fixed],
      [fixed, new Box()],
    ]) {
      const arms = new AdaptiveNode(button(boxes[0]) as never, null, button(boxes[1]) as never);
      const row = new Row(0);
      row.add(new Flexible(new Group(arms as never, { label: 'group' }) as never));
      const group = lowerVisualNode(row as never, ctx).children[0].children[0];
      expect(effectiveStyle(group)).not.toContain('align-self');
      const styles = group.children[0].children.map((gate) => effectiveStyle(gate.children[0]) ?? '');
      expect(styles).toHaveLength(2);
      styles.forEach((style, arm) => {
        if (boxes[arm] === fixed) expect(style).toContain('justify-self: start');
        else expect(style).not.toContain('justify-self');
      });
    }
  });

  it('leaves a wrapper outside a share as it was (#2590)', () => {
    const inside = new Flexible(new Box({} as never, new Group(new Box(), { label: 'inside a box' }) as never) as never);
    const row = new Row(0);
    row.add(new Group(new Box(), { label: 'group' }) as never);
    row.add(inside);
    const lowered = lowerVisualNode(row as never, ctx);
    expect(effectiveStyle(lowered.children[0])).not.toContain('grid');
    expect(effectiveStyle(lowered.children[1].children[0].children[0])).not.toContain('grid');
  });

  it('renders the same when the trailing config, the C# initializer, sets it', () => {
    expect(styleOf(new Flexible(new Text('t'), 1, 0, 1, false, { flex: 0, basis: 540 }))).toContain(
      'flex: 0 1 540px',
    );
  });
});

describe('the Flexible twin refuses what the C# refuses', () => {
  it('a negative weight, basis or shrink, through the parameters and the trailing config', () => {
    // The trailing config is the door a check on the parameters leaves open: it is assigned after
    // them, as C# runs an object initializer after the constructor.
    const doors: (() => Flexible)[] = [
      () => new Flexible(new Text('t'), -1),
      () => new Flexible(new Text('t'), 1, 0, 1, false, { flex: -1 }),
      () => UI$flexible(new Text('t'), -1),
      () => new Flexible(new Text('t'), 1, -20),
      () => new Flexible(new Text('t'), 1, 0, 1, false, { basis: -20 }),
      () => new Flexible(new Text('t'), 1, 0, -2),
      () => new Flexible(new Text('t'), 1, 0, 1, false, { shrink: -2 }),
    ];
    for (const door of doors) expect(thrownType(door)).toBe('System.ArgumentOutOfRangeException');
  });

  it('a basis that is not a finite size, and a weight or shrink C# could not hold', () => {
    expect(thrownType(() => new Flexible(new Text('t'), 1, Number.NaN))).toBe('System.ArgumentOutOfRangeException');
    expect(thrownType(() => new Flexible(new Text('t'), 1, Number.POSITIVE_INFINITY))).toBe('System.ArgumentOutOfRangeException');
    expect(thrownType(() => new Flexible(new Text('t'), 0.5))).toBe('System.ArgumentOutOfRangeException');
    expect(thrownType(() => new Flexible(new Text('t'), 1, 0, 0.5))).toBe('System.ArgumentOutOfRangeException');
  });
});

describe('a basis is written by the rule every other length uses (C# cross-pin, #692)', () => {
  it('rounds to two decimals as TokenCss.Px does, so both sides mint one class', () => {
    // Written raw, the twin wrote `540.125px` where the server wrote `540.13px`, and a float basis
    // the transpiled code produces (`Math.fround(540.12)`) wrote all of its digits.
    expect(styleOf(new Flexible(new Text('t'), 1, 540.125))).toContain('flex: 1 1 540.13px');
    expect(styleOf(new Flexible(new Text('t'), 1, Math.fround(540.12)))).toContain(
      'flex: 1 1 540.12px',
    );
  });
});

describe('the Spacer twin refuses a weight below one (C# cross-pin: SpacerWeightTests, #691)', () => {
  it('through the parameter, the factory and the trailing config', () => {
    const doors: (() => Spacer)[] = [
      () => new Spacer(0),
      () => new Spacer(-3),
      () => new Spacer(0.5),
      () => UI$spacer(0),
      () => new Spacer(1, { flex: 0 }),
    ];
    for (const door of doors) expect(thrownType(door)).toBe('System.ArgumentOutOfRangeException');
  });

  it('keeps the rigid form at weight zero and a weight as written', () => {
    expect(Spacer.fixed(24)).toMatchObject({ flex: 0, fixedLength: 24 });
    expect(new Spacer(3).flex).toBe(3);
  });
});
