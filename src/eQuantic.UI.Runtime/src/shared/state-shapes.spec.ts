import { describe, expect, it } from 'vitest';
import type { HtmlNode } from '../core/types';
import { photonTheme } from './design-system.generated';
import { SIMULATED_PRESSED } from './lowering/styles';
import { CONTROL_HOVER, CONTROL_PRESSED, effectiveStyle, HEADER_COLLAPSED, stateStyle } from './style-atomizer';
import { CornerRadii, StyleChannels } from './value-types';
import { Box, BoxStyle, Brush, GradientLine, GradientStop, Pinned, Pressable, Simulated, StyleDiff } from './vocabulary';
import { TransitionSpec } from './transition-spec';

/**
 * A state changes a box's corners and its own size (#2569), on the client lowering. The C# `StateShapeRealizerTests` pin
 * the same literals on the realizer, and the parity fixture compares the two lowerings' class hashes.
 */
describe('a state changes a box\'s shape and size', () => {
  const classes = (node: HtmlNode): string[] => (node.attributes['class'] ?? '').split(' ');
  const press = (style: BoxStyle): HtmlNode => new Pressable(new Box(style), () => {}).render().children[0] as HtmlNode;
  const squaring = () =>
    new BoxStyle({ height: 40, cornerRadius: new CornerRadii(999), pressed: new StyleDiff({ cornerRadius: new CornerRadii(8) }) });
  const handle = (more: Partial<StyleDiff> = {}) =>
    new BoxStyle({ width: 16, height: 16, pressed: new StyleDiff({ width: 28, height: 28, ...more }) });

  it('writes a full corner as half the side it states, and the pressed corner under the press', () => {
    const box = press(squaring());
    expect(effectiveStyle(box)).toContain('border-radius: 20px');
    expect(stateStyle(box, CONTROL_PRESSED)).toBe('border-radius: 8px');
    expect(classes(box)).not.toContain('eq-slot');
  });

  it('pictures the press with its corners, nothing held', () => {
    const box = new Simulated(SIMULATED_PRESSED, new Pressable(new Box(squaring()), () => {})).render()
      .children[0] as HtmlNode;
    expect(effectiveStyle(box)).toContain('border-radius: 8px');
  });

  // The wrong base: a corner written as the author wrote it, 999, which glides to 8 only at the end of the glide.
  it('writes the corners as they are where no state names a corner', () => {
    const box = press(new BoxStyle({ height: 40, cornerRadius: new CornerRadii(999) }));
    expect(effectiveStyle(box)).toContain('border-radius: 999px');
  });

  it('stands a box a state sizes in a slot of its resting size', () => {
    const slot = press(handle());
    expect(classes(slot)).toContain('eq-slot');
    expect(effectiveStyle(slot)).toBe('flex-shrink: 0; height: 16px; width: 16px');
    const box = slot.children[0] as HtmlNode;
    expect(classes(box)).toContain('eq-box');
    expect(effectiveStyle(box)).toContain('height: 100%');
    expect(effectiveStyle(box)).toContain('width: 100%');
    expect(stateStyle(box, CONTROL_PRESSED)).toBe('height: calc(100% + 12px); width: calc(100% + 12px)');
    expect(stateStyle(slot, CONTROL_PRESSED)).toBe('');
  });

  it('pictures the size on the box and leaves its slot at rest', () => {
    const slot = new Simulated(SIMULATED_PRESSED, new Pressable(new Box(handle()), () => {})).render()
      .children[0] as HtmlNode;
    expect(effectiveStyle(slot)).toContain('width: 16px');
    expect(effectiveStyle(slot.children[0] as HtmlNode)).toContain('width: calc(100% + 12px)');
  });

  // A fill that is a brush (#2528) is the box's, as its states' are: the slot paints nothing (C# twin).
  it('paints a resized box\'s gradient and layers on the box, not on its slot', () => {
    const gradient = Brush.linear(
      new GradientLine({ direction: 'toRight' }),
      new GradientStop(photonTheme.surface),
      new GradientStop(photonTheme.border),
    );
    const slot = press(
      new BoxStyle({
        width: 16,
        height: 16,
        cornerRadius: new CornerRadii(999),
        background: gradient,
        pressed: new StyleDiff({
          width: 28,
          height: 28,
          cornerRadius: new CornerRadii(10),
          background: Brush.layered(Brush.solid(photonTheme.surface), gradient),
        }),
      }),
    );
    const box = slot.children[0] as HtmlNode;

    expect(effectiveStyle(slot)).not.toContain('background');
    expect(effectiveStyle(box)).toContain('background-image: linear-gradient(');
    expect(effectiveStyle(box)).toContain('border-radius: 8px');
    const pressed = stateStyle(box, CONTROL_PRESSED);
    expect(pressed).toContain('background-image: linear-gradient(');
    expect(pressed).toContain('border-radius: 10px');
    expect(pressed).toContain('height: calc(100% + 12px)');
    expect(pressed).toContain('width: calc(100% + 12px)');
  });

  it.each([
    ['a side that hugs', new BoxStyle({ hover: new StyleDiff({ width: 28 }) })],
    ['its width alone', new BoxStyle({ width: 16, hover: new StyleDiff({ width: 28 }) })],
  ])('refuses a state\'s width on a box that states %s', (_, style) => {
    expect(() => new Box(style).render()).toThrow(
      'A state sets Width on a box that does not state both its Width and its Height as numbers',
    );
  });

  it('refuses a size in a collapsed look, naming it', () => {
    expect(() => new BoxStyle({ collapsed: new StyleDiff({ height: 20 }) })).toThrow('A collapsed look cannot set Height');
  });

  it('refuses a size in a header\'s scrolled style, which styles no box', () => {
    expect(() => new Pinned(new Box(), 0, { scrolledStyle: new StyleDiff({ height: 20 }) }).render()).toThrow(
      'A state sets Height',
    );
  });

  // A state that changes only the size draws the box's own full corner at the new size, unless a state under it names
  // corners, which then stand.
  it('holds the box\'s own corners to the size a state states', () => {
    const collapsing = (more: Partial<BoxStyle>) =>
      new BoxStyle({
        width: 16,
        height: 16,
        cornerRadius: new CornerRadii(999),
        collapsed: new StyleDiff({ cornerRadius: new CornerRadii(2) }),
        pressed: new StyleDiff({ width: 28, height: 28 }),
        ...more,
      });
    expect(stateStyle(press(collapsing({})).children[0] as HtmlNode, CONTROL_PRESSED)).toBe(
      'border-radius: 14px; height: calc(100% + 12px); width: calc(100% + 12px)',
    );
    const hovered = collapsing({ hover: new StyleDiff({ cornerRadius: new CornerRadii(4) }) });
    expect(stateStyle(press(hovered).children[0] as HtmlNode, CONTROL_PRESSED)).toBe('height: calc(100% + 12px); width: calc(100% + 12px)');
  });

  // A state's corners are held to the longest the box can be while it is in force, since a state beside it can size the
  // box: held to the resting side alone, a corner under a press drawn 28 wide by the hover was written 8.
  it('holds a state\'s corners to the size another state gives the box while it is in force', () => {
    const sized = new StyleDiff({ width: 28, height: 28 });
    const full = new StyleDiff({ cornerRadius: new CornerRadii(999) });
    const pressedOverAHover = press(new BoxStyle({ width: 16, height: 16, hover: sized, pressed: full }));
    expect(stateStyle(pressedOverAHover.children[0] as HtmlNode, CONTROL_PRESSED)).toBe('border-radius: 14px');

    const hoverUnderAPress = press(new BoxStyle({ width: 16, height: 16, hover: full, pressed: sized }));
    expect(stateStyle(hoverUnderAPress.children[0] as HtmlNode, CONTROL_HOVER)).toBe('border-radius: 14px');

    // A state under it counts only on an axis it names no size on: the press states both, so the hover's 28 is not it.
    const pressedWithItsOwn = press(
      new BoxStyle({
        width: 16,
        height: 16,
        hover: sized,
        pressed: new StyleDiff({ width: 20, height: 20, cornerRadius: new CornerRadii(999) }),
      }),
    );
    expect(stateStyle(pressedWithItsOwn.children[0] as HtmlNode, CONTROL_PRESSED)).toBe(
      'border-radius: 10px; height: calc(100% + 4px); width: calc(100% + 4px)',
    );
    // And the resting corner stays held to the resting side.
    expect(effectiveStyle(pressedWithItsOwn.children[0] as HtmlNode)).toContain('height: 100%');
  });

  // The resting size glides on the slot, and only the size: the box fills it, and a state's size is written over that,
  // so the two glides add up, as Photon's two tracks do (C# twin).
  it('glides the resting size on the slot, and nothing else', () => {
    const slot = press(
      new BoxStyle({
        width: 16,
        height: 16,
        transition: new TransitionSpec(StyleChannels.colors | StyleChannels.size, 100),
        pressed: new StyleDiff({ width: 12, height: 16 }),
      }),
    );
    const glide = effectiveStyle(slot);
    for (const property of ['width', 'height', 'max-width', 'max-height']) {
      expect(glide).toMatch(new RegExp(`(transition: |, )${property} calc\\(100ms \\* 1\\)`));
    }
    expect(glide).not.toContain('border-radius');
    expect(glide).not.toContain('color');
    expect(stateStyle(slot.children[0] as HtmlNode, CONTROL_PRESSED)).toBe('height: 100%; width: calc(100% - 4px)');

    const still = press(
      new BoxStyle({ width: 16, height: 16, transition: TransitionSpec.colors(), pressed: new StyleDiff({ width: 28 }) }),
    );
    expect(effectiveStyle(still)).not.toContain('transition');
  });

  it('glides the corners on the geometry channel and not on the colours', () => {
    const geometry = press(new BoxStyle({ transition: new TransitionSpec(StyleChannels.size, 100) }));
    expect(effectiveStyle(geometry)).toContain('border-radius calc(100ms * 1)') // the helper resolves the less-motion variable to its default;
    const colours = press(new BoxStyle({ transition: TransitionSpec.colors() }));
    expect(effectiveStyle(colours)).not.toContain('border-radius');
  });

  it('blends a collapsed corner from the held resting one', () => {
    const header = new Pinned(
      new Box(new BoxStyle({ height: 40, cornerRadius: new CornerRadii(999), collapsed: new StyleDiff({ cornerRadius: new CornerRadii(8) }) })),
      0,
      { collapseExtent: 144 },
    ).render();
    expect(stateStyle(header.children[0] as HtmlNode, HEADER_COLLAPSED)).toBe(
      'border-radius: calc(20px + -12px * var(--eq-collapse, 0))',
    );
  });
});
