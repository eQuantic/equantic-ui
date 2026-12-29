import { describe, expect, it } from 'vitest';
import { withPatch } from '../eq';
import type { HtmlNode } from '../core/types';
import { effectiveStyle, HEADER_COLLAPSED, stateSelector, stateStyle } from './style-atomizer';
import { Border, Color, ColorToken, StyleChannels, Transform2D } from './value-types';
import {
  Box,
  BoxStyle,
  Brush,
  Control,
  GridPattern,
  Pinned,
  Pressable,
  ShadowSpec,
  Simulated,
  SolidBrush,
  StyleDiff,
} from './vocabulary';
import { TransitionSpec } from './transition-spec';

/**
 * A box's `collapsed` diff on the client lowering (C# `BoxStyle.Collapsed`, #1558): each member it names is written
 * as a declaration that interpolates, from the box's RESTING value, on the one number its collapsing header
 * publishes (`--eq-collapse`, 0 to 1), so the box follows the scroll with nothing built again. They are ordinary
 * rules in a family of their own at weight (0,1,2), and the members they name leave the box's `transition`. The C#
 * `ACollapsedLookRealizerTests` pin the same literals on the realizer, and the parity fixture compares the two
 * lowerings' class hashes.
 */
describe('a box blends into its collapsed look as its header collapses', () => {
  const F = 'var(--eq-collapse, 0)';
  const solid = (r: number): ColorToken => new ColorToken(Color.fromRgb(r, 0x40, 0x50));
  const css = (r: number): string => `#${r.toString(16).padStart(2, '0')}4050`;
  const mix = (to: number, from: string): string => `color-mix(in srgb, ${css(to)} calc(${F} * 100%), ${from})`;

  /** The collapsing header around a box of `style`, lowered; the box's own element. */
  const lowered = (style: BoxStyle): HtmlNode =>
    new Pinned(new Box(style), 0, { collapseExtent: 144 }).render().children[0] as HtmlNode;
  const collapsed = (style: BoxStyle): string => stateStyle(lowered(style), HEADER_COLLAPSED);

  it('interpolates a number from its resting value', () => {
    expect(collapsed(new BoxStyle({ collapsed: new StyleDiff({ opacity: 0 }) }))).toBe(`opacity: calc(1 + -1 * ${F})`);
    expect(collapsed(new BoxStyle({ opacity: 0.8, collapsed: new StyleDiff({ opacity: 0 }) }))).toBe(
      `opacity: calc(0.8 + -0.8 * ${F})`,
    );
  });

  // The wrong base, a scrolled value the web cannot know applies: the blend starts at the RESTING one.
  it('starts at the resting value, never the scrolled one', () => {
    const style = new BoxStyle({
      opacity: 0.8,
      scrolled: new StyleDiff({ opacity: 0.3 }),
      collapsed: new StyleDiff({ opacity: 0 }),
    });

    expect(collapsed(style)).toBe(`opacity: calc(0.8 + -0.8 * ${F})`);
  });

  it('blends a colour in sRGB from its resting colour', () => {
    expect(
      collapsed(new BoxStyle({ background: solid(1), collapsed: new StyleDiff({ background: solid(2) }) })),
    ).toBe(`background-color: ${mix(2, css(1))}`);
    // No fill of its own is transparent, which blends premultiplied: the fill fades in.
    expect(collapsed(new BoxStyle({ collapsed: new StyleDiff({ background: solid(2) }) }))).toBe(
      `background-color: ${mix(2, 'transparent')}`,
    );
    // No foreground of its own is the one it inherits, which only `currentcolor` can name.
    // It hands that colour to a section below through the cascade, as every state's foreground does (#2310).
    expect(collapsed(new BoxStyle({ collapsed: new StyleDiff({ foreground: solid(3) }) }))).toBe(
      `--eq-ink: currentcolor; color: ${mix(3, 'currentcolor')}`,
    );
    expect(
      collapsed(
        new BoxStyle({ border: new Border(1, solid(1)), collapsed: new StyleDiff({ border: new Border(1, solid(2)) }) }),
      ),
    ).toBe(`border-color: ${mix(2, css(1))}`);
  });

  // A colour clipped otherwise than the layer above it is written as an image of its own, so the blend is painted by
  // that image, under the layers; the C# `AColourWrittenAsTheBottomImage_BlendsInThatImage` pins the same literal.
  it('blends a colour written as the bottom image in that image', () => {
    const style = new BoxStyle({
      background: Brush.layered([withPatch(new SolidBrush(solid(0x10)), { clipTo: 'padding' }), new GridPattern(8, solid(0x30))]),
      collapsed: new StyleDiff({ background: solid(0x90) }),
    });
    const line = css(0x30);
    const blend = mix(0x90, css(0x10));

    expect(collapsed(style)).toBe(
      `background-image: linear-gradient(to right, ${line} 1px, transparent 1px), ` +
        `linear-gradient(to bottom, ${line} 1px, transparent 1px), linear-gradient(${blend}, ${blend})`,
    );
  });

  it('interpolates a length in its unit', () => {
    const blur = `blur(calc(0px + 12px * ${F}))`;

    expect(collapsed(new BoxStyle({ collapsed: new StyleDiff({ backdropBlur: 12 }) }))).toContain(
      `-webkit-backdrop-filter: ${blur};backdrop-filter:${blur}`,
    );
  });

  it('interpolates a transform component by component, in the order the web lowers them', () => {
    expect(
      collapsed(new BoxStyle({ collapsed: new StyleDiff({ transform: new Transform2D(0, -8, 0, 0.5, 0.5) }) })),
    ).toBe(`transform: translate(0, calc(0px + -8px * ${F})) scale(calc(1 + -0.5 * ${F}), calc(1 + -0.5 * ${F}))`);
    expect(collapsed(new BoxStyle({ collapsed: new StyleDiff({ transform: Transform2D.rotate(90) }) }))).toBe(
      `transform: rotate(calc(0deg + 90deg * ${F}))`,
    );
    // From a transform of its own, and a translation by a fraction of the box's size.
    expect(
      collapsed(
        new BoxStyle({ transform: Transform2D.scale(2), collapsed: new StyleDiff({ transform: Transform2D.scale(1) }) }),
      ),
    ).toBe(`transform: scale(calc(2 + -1 * ${F}), calc(2 + -1 * ${F}))`);
    expect(
      collapsed(new BoxStyle({ collapsed: new StyleDiff({ transform: Transform2D.fractionalTranslate(0, -0.5) }) })),
    ).toBe(`transform: translate(0, calc(0% + -50% * ${F}))`);
  });

  it('writes none for a transform that is identity on both sides', () => {
    expect(
      collapsed(new BoxStyle({ transform: Transform2D.scale(2), collapsed: new StyleDiff({ transform: Transform2D.scale(2) }) })),
    ).toBe('transform: scale(2)');
    expect(collapsed(new BoxStyle({ collapsed: new StyleDiff({ transform: Transform2D.scale(1) }) }))).toBe(
      'transform: none',
    );
  });

  // A shadow list pairs its shadows by position, as CSS pairs two it interpolates, and pads the shorter one with a
  // transparent shadow of no size. The focus ring's slot leads both.
  it('pads a shadow list as CSS pads it', () => {
    const style = new BoxStyle({
      shadows: [new ShadowSpec(0, 2, 4, 0, solid(1))],
      collapsed: new StyleDiff({ shadows: [new ShadowSpec(0, 4, 8, 0, solid(3)), new ShadowSpec(0, 1, 2, 3, solid(4))] }),
    });

    expect(collapsed(style)).toBe(
      `box-shadow: 0 0 #0000, ` +
        `0 calc(2px + 2px * ${F}) calc(4px + 4px * ${F}) 0 ${mix(3, css(1))}, ` +
        `0 calc(0px + 1px * ${F}) calc(0px + 2px * ${F}) calc(0px + 3px * ${F}) ${mix(4, 'transparent')}`,
    );
  });

  it('fades a shadow that goes to nothing', () => {
    const style = new BoxStyle({ shadows: [new ShadowSpec(0, 2, 4, 0, solid(1))], collapsed: new StyleDiff({ shadows: [] }) });

    expect(collapsed(style)).toBe(
      `box-shadow: 0 0 #0000, 0 calc(2px + -2px * ${F}) calc(4px + -4px * ${F}) 0 ` +
        `color-mix(in srgb, transparent calc(${F} * 100%), ${css(1)})`,
    );
  });

  // The collapsed list takes its layers from the same place the resting one does, in the same order.
  it('writes the resting list for a diff that changes no shadow', () => {
    const box = lowered(
      new BoxStyle({
        elevation: 2,
        shadows: [
          new ShadowSpec(0, 1, 6, 0, solid(1)),
          new ShadowSpec(0, 3, 9, 0, solid(2)),
          withPatch(new ShadowSpec(0, 1, 0, 0, solid(9)), { inner: true }),
        ],
        collapsed: new StyleDiff({ elevation: 2 }),
      }),
    );
    const resting = /box-shadow: ([^;]*)/.exec(effectiveStyle(box))![1];

    expect(stateStyle(box, HEADER_COLLAPSED)).toBe(`box-shadow: ${resting}`);
    expect(resting).not.toContain('calc');
  });

  it("weighs (0,1,2): over the scrolled look's (0,1,1), under a hover's (0,2,0), and only under a collapsing header", () => {
    expect(stateSelector(HEADER_COLLAPSED, 'eq-x')).toBe('html body :where([data-eq-collapse]) .eq-x');
  });

  it('is made of ordinary rules, which a hover can beat: no animation scrubs it', () => {
    const box = lowered(
      new BoxStyle({ opacity: 0.8, collapsed: new StyleDiff({ opacity: 0 }), hover: new StyleDiff({ opacity: 0.7 }) }),
    );

    expect(stateStyle(box, HEADER_COLLAPSED)).toContain('calc(');
    expect(stateStyle(box, HEADER_COLLAPSED)).not.toMatch(/animation|keyframes/);
    expect(stateStyle(box, ':hover')).toBe('opacity: 0.7');
  });

  describe('the box transition', () => {
    const transition = new TransitionSpec(StyleChannels.colors | StyleChannels.opacity | StyleChannels.transform);
    const restingTransition = (collapsedDiff: StyleDiff | null): string | undefined =>
      /transition: ([^;]*)/.exec(
        effectiveStyle(
          new Box(new BoxStyle({ background: solid(1), transition, collapsed: collapsedDiff })).render(),
        ),
      )?.[1];

    it('leaves the members the collapse names out of it, so the look follows the scroll', () => {
      const gliding = restingTransition(null)!;
      expect(gliding).toContain('opacity ');
      expect(gliding).toContain('background-color ');
      expect(gliding).toContain('transform ');

      const following = restingTransition(new StyleDiff({ opacity: 0, background: solid(2) }))!;
      expect(following).not.toContain('opacity ');
      expect(following).not.toContain('background-color ');
      expect(following, 'what the collapse does not name still glides').toContain('transform ');
      expect(following).toContain('border-color ');
    });

    it('has none when the collapse names all of it', () => {
      const only = new Box(
        new BoxStyle({
          transition: new TransitionSpec(StyleChannels.opacity),
          collapsed: new StyleDiff({ opacity: 0 }),
        }),
      ).render();

      expect(effectiveStyle(only)).not.toContain('transition');
    });
  });

  // A state a picture shows is written into the box's resting declarations, which the collapse outweighs, and a real
  // hover beats the collapse member by member: so a member the shown state sets is the state's.
  it("leaves a member a simulated state sets to the state's", () => {
    const box = new Pinned(
      new Simulated(
        1,
        new Box(
          new BoxStyle({
            width: 80,
            height: 32,
            collapsed: new StyleDiff({ opacity: 0, background: solid(2) }),
            hover: new StyleDiff({ opacity: 0.75 }),
          }),
        ),
      ),
      0,
      { collapseExtent: 144 },
    ).render();
    const surface = box.children[0] as HtmlNode;

    expect(effectiveStyle(surface)).toContain('opacity: 0.75');
    expect(stateStyle(surface, HEADER_COLLAPSED)).toBe(`background-color: ${mix(2, 'transparent')}`);
  });

  // A disabled control shows no state, so a hover pictured inside one takes no member from the collapse (C# twin).
  it('leaves nothing to a hover pictured in a disabled control', () => {
    const box = new Box(new BoxStyle({ collapsed: new StyleDiff({ opacity: 0 }), hover: new StyleDiff({ opacity: 0.75 }) }));
    const header = new Pinned(new Control(new Simulated(1, box), true), 0, { collapseExtent: 144 }).render();
    const control = header.children[0] as HtmlNode;

    expect(stateStyle(control.children[0] as HtmlNode, HEADER_COLLAPSED)).toBe(`opacity: calc(1 + -1 * ${F})`);
  });

  it("is a control's own box too: the control's states beat it", () => {
    const control = new Pinned(
      new Pressable(
        new Box(new BoxStyle({ collapsed: new StyleDiff({ opacity: 0 }), hover: new StyleDiff({ opacity: 0.7 }) })),
        () => {},
      ),
      0,
      { collapseExtent: 144 },
    ).render();
    const surface = (control.children[0] as HtmlNode).children[0] as HtmlNode;

    expect(stateStyle(surface, HEADER_COLLAPSED)).toBe(`opacity: calc(1 + -1 * ${F})`);
  });
});
