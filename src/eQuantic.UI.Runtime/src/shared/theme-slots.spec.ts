import { describe, it, expect } from 'vitest';
import { withPatch } from '../eq';
import { Sizing, photonTheme } from './design-system.generated';
import type { SizeVariantValue } from './enums.generated';
import { Border, Color, ColorToken, CornerRadii, EdgeInsets, NO_COLOR, TypeScaling } from './value-types';
import {
  AppThemeExtensions,
  ButtonTheme,
  CheckboxParts,
  CheckboxTheme,
  ChipStyles,
  ChipTheme,
  IconButtonStyles,
  IconButtonTheme,
  ColorRoleExtensions,
  ControlsTheme,
  DensityLadder,
  PartDiff,
  PartStyle,
  RadioParts,
  RadioTheme,
  SizeLadder,
  SliderTheme,
  SwitchParts,
  SwitchTheme,
  ThemeColor,
  ThemeShadow,
  VariantStyles,
  SizeStyles,
  mergeSlot,
  SelectionControlsTheme,
  selectionControlsTheme,
  sheetTheme,
  slotBuilders,
  slotCheckboxParts,
  slotCheckboxTheme,
  slotChipStyles,
  slotIconButtonStyles,
  slotPartDiff,
  slotPartStyle,
  slotRadioParts,
  slotRadioTheme,
  slotSizeStyles,
  slotSliderTheme,
  slotSwitchParts,
  slotSwitchTheme,
  slotThemeColor,
  slotVariantStyles,
  ThemeBorder,
  ThemeBrush,
  slotToken,
  wireToken,
} from './theme-slots';
import type { SlotData } from './theme-slots';
import type { SolidBrush } from './vocabulary';
import { BoxStyle, ShadowSpec, StyleDiff } from './vocabulary';
import { hydrate } from '../utils/hydrate';

// The twin of the C# slot records' Merge and of AppThemeExtensions.With: a slot given to With is laid over
// the theme's own, member by member, so overriding one value keeps every other the design system set.
/** A solid border of `width` in the theme's border role. */
const line = (width: number): ThemeBorder => new ThemeBorder(width, ThemeColor.fromColorRole('border'));

describe('theme slots: With lays a slot over the theme, member by member', () => {
  it('keeps every member the given slot leaves null', () => {
    const stated = AppThemeExtensions.with(
      photonTheme,
      null,
      new ButtonTheme({ minWidth: 64, container: new VariantStyles({ outline: new PartStyle({ border: line(2) }) }) }),
    );
    const theme = AppThemeExtensions.with(stated, null, new ButtonTheme({ minWidth: 88 }));

    expect(theme.button?.minWidth).toBe(88);
    expect(theme.button?.container).toEqual(stated.button?.container);
    expect(theme.controls).toBe(photonTheme.controls);
  });

  it('merges a nested ladder rung by rung', () => {
    const taller = AppThemeExtensions.with(
      photonTheme,
      new ControlsTheme({ height: new DensityLadder({ comfortable: new SizeLadder({ medium: 44 }) }) }),
    );

    expect(taller.controls?.height?.comfortable?.medium).toBe(44);
    expect(taller.controls?.height?.comfortable?.small).toBe(photonTheme.controls?.height?.comfortable?.small);
    expect(taller.controls?.height?.compact).toEqual(photonTheme.controls?.height?.compact);
    expect(taller.controls?.container).toEqual(photonTheme.controls?.container);
  });

  // What C# states for each size (#2570), read by the browser's twin from the theme it was handed.
  it("reads each size's look as the theme states it, and refuses a value that is no size", () => {
    const sizes: SizeVariantValue[] = ['xSmall', 'small', 'medium', 'large', 'xLarge'];
    const looks = photonTheme.controls!.container!;
    const compact = photonTheme.controls!.compactContainer!;

    expect(sizes.map((size) => looks.of(size).iconSize)).toEqual([16, 16, 20, 20, 24]);
    expect(sizes.map((size) => looks.of(size).type?.size)).toEqual([12, 13, 15, 16, 17]);
    expect(sizes.map((size) => compact.of(size).type?.size)).toEqual([11, 11.5, 13, 14.5, 15.5]);
    expect(sizes.map((size) => looks.of(size).shape)).toEqual(['small', 'medium', 'medium', 'medium', 'large']);
    expect(sizes.map((size) => photonTheme.controls!.height!.of(size, 'comfortable'))).toEqual([24, 32, 40, 48, 56]);

    const none = 'huge' as SizeVariantValue;
    expect(() => looks.of(none)).toThrow('no member for');
    expect(() => new SizeLadder().of(none)).toThrow('no rung for');
    expect(() => Sizing.height(none)).toThrow('no rung for');
  });

  it('answers the same merged slot on every read, and forwards everything else', () => {
    const theme = AppThemeExtensions.with(photonTheme, null, new ButtonTheme({ minWidth: 88 }));

    expect(theme.button).toBe(theme.button);
    expect(theme.colors('primary')).toEqual(photonTheme.colors('primary'));
  });

  it('is null only when both sides are, and either side alone is itself', () => {
    const ladder = new SizeLadder({ small: 1 });
    expect(mergeSlot<SizeLadder>(null, null)).toBeNull();
    expect(mergeSlot(ladder, null)).toBe(ladder);
    expect(mergeSlot(null, ladder)).toBe(ladder);
    expect(SizeLadder.merge(new SizeLadder({ small: 1, large: 3 }), new SizeLadder({ large: 9 }))).toEqual(
      new SizeLadder({ small: 1, large: 9 }),
    );
  });
});

// ---- a part's look (C# `ThemeColor`, `PartStyle`, `PartDiff`, `VariantStyles`; #2568) ---------------------------------------
// The same cases as C#'s ColorOverTests, ThemeColorTests, PartStyleTests and VariantStylesTests: the browser's twin answers
// what C# answers. The colours the bridge carries are held by `theme-bridge.spec.ts` against the fixture C# writes.

const brand = new ColorToken({ r: 0x12, g: 0xab, b: 0x34, a: 255 }, { r: 0x56, g: 0xcd, b: 0x78, a: 255 });
const light = (token: ColorToken | null) => token?.light;
/** The colour of a box's fill that is one colour. */
const colorOf = (fill: unknown) => (fill as SolidBrush | null | undefined)?.color;

describe('Color.over: source-over of straight alpha, as C# Color.Over', () => {
  it('weighs a translucent layer against an opaque colour, and both alphas against each other', () => {
    expect(Color.over({ r: 255, g: 255, b: 255, a: 20 }, { r: 0x67, g: 0x50, b: 0xa4, a: 255 })).toEqual({ r: 115, g: 94, b: 171, a: 255 });
    expect(Color.over({ r: 255, g: 255, b: 255, a: 128 }, { r: 0, g: 0, b: 0, a: 128 })).toEqual({ r: 170, g: 170, b: 170, a: 192 });
  });

  it('is the layer over nothing, and an opaque layer hides what is under it', () => {
    const layer = { r: 10, g: 20, b: 30, a: 40 };
    expect(Color.over(layer, Color.transparent)).toEqual(layer);
    expect(Color.over(Color.transparent, { r: 1, g: 2, b: 3, a: 77 })).toEqual({ r: 1, g: 2, b: 3, a: 77 });
    expect(Color.over({ r: 9, g: 8, b: 7, a: 255 }, { r: 1, g: 2, b: 3, a: 77 })).toEqual({ r: 9, g: 8, b: 7, a: 255 });
  });

  it('lays a token leg by leg, the More legs from the More legs', () => {
    const layer = new ColorToken({ r: 255, g: 255, b: 255, a: 20 }, { r: 0, g: 0, b: 0, a: 20 }).withMore(
      { r: 255, g: 255, b: 255, a: 60 },
      { r: 0, g: 0, b: 0, a: 60 },
    ).withMedium({ r: 255, g: 255, b: 255, a: 40 }, { r: 0, g: 0, b: 0, a: 40 });
    const under = new ColorToken({ r: 0x67, g: 0x50, b: 0xa4, a: 255 }, { r: 0xd0, g: 0xbc, b: 0xff, a: 255 }).withMore(
      { r: 0x30, g: 0x20, b: 0x70, a: 255 },
      { r: 0xe0, g: 0xd0, b: 0xff, a: 255 },
    ).withMedium({ r: 0x50, g: 0x38, b: 0x90, a: 255 }, { r: 0xd8, g: 0xc8, b: 0xff, a: 255 });
    const over = layer.over(under);
    expect(over.mediumLight).toEqual(Color.over(layer.mediumLight, under.mediumLight));
    expect(over.light).toEqual(Color.over(layer.light, under.light));
    expect(over.moreLight).toEqual(Color.over(layer.moreLight, under.moreLight));
    expect(over.moreDark).toEqual(Color.over(layer.moreDark, under.moreDark));
    expect(over.moreLight).not.toEqual(over.light);
  });
});

describe('ThemeColor: a literal, a role or none, at an opacity and laid over another', () => {
  it('resolves a literal to itself and a role to the theme member, for the variant it is drawn in or names', () => {
    expect(ThemeColor.fromColorToken(brand).resolve(photonTheme, 'destructive')).toBe(brand);
    expect(ThemeColor.fromColorRole('base').resolve(photonTheme)).toEqual(photonTheme.colors('primary').base);
    expect(ThemeColor.fromColorRole('base').resolve(photonTheme, 'success')).toEqual(photonTheme.colors('success').base);
    expect(ThemeColor.of('base', 'info').resolve(photonTheme, 'success')).toEqual(photonTheme.colors('info').base);
    expect(ThemeColor.fromColorRole('borderStrong').resolve(photonTheme, 'success')).toEqual(photonTheme.borderStrong);
    expect(ColorRoleExtensions.resolve('hover', photonTheme, 'primary')).toEqual(photonTheme.colors('primary').hover);
  });

  it('scales every leg by an opacity, and is the same value however it was reached', () => {
    const role = ThemeColor.fromColorRole('onBase').withOpacity(Math.fround(0.08));
    expect(role.resolve(photonTheme)).toEqual(photonTheme.colors('primary').onBase.withOpacity(Math.fround(0.08)));
    expect(ThemeColor.fromColorRole('onBase').withOpacity(0.5).withOpacity(0.5).equals(ThemeColor.fromColorRole('onBase').withOpacity(0.25))).toBe(true);
    expect(ThemeColor.fromColorToken(brand).withOpacity(0.5).equals(ThemeColor.fromColorToken(brand.withOpacity(0.5)))).toBe(true);
  });

  it('composites a layer over a role leg by leg, and scales a composite whole', () => {
    const colours = photonTheme.colors('primary');
    const state = ColorRoleExtensions.withOpacity('onBase', Math.fround(0.08)).over(ThemeColor.fromColorRole('base'));
    expect(state.resolve(photonTheme)).toEqual(colours.onBase.withOpacity(Math.fround(0.08)).over(colours.base));
    const composite = ThemeColor.fromColorRole('onBase').over(ThemeColor.fromColorRole('base')).withOpacity(0.5);
    expect(composite.resolve(photonTheme)).toEqual(colours.onBase.over(colours.base).withOpacity(0.5));
  });

  it('answers null for none, which stays none under every operation, and compares by value', () => {
    const role = ThemeColor.fromColorRole('base');
    expect(ThemeColor.none.resolve(photonTheme)).toBeNull();
    expect(ThemeColor.none.isNone).toBe(true);
    expect(ThemeColor.none.withOpacity(0.5)).toBe(ThemeColor.none);
    expect(ThemeColor.none.over(role)).toBe(role);
    expect(role.over(ThemeColor.none)).toBe(role);
    expect(role.equals(ThemeColor.fromColorRole('base'))).toBe(true);
    expect(role.equals(ThemeColor.fromColorRole('onBase'))).toBe(false);
    expect(ThemeColor.of('base', 'info').equals(role)).toBe(false);
  });

  it('is built by position, as C# constructs one, and refuses what C# does', () => {
    const brand = photonTheme.surface;
    const role = ThemeColor.fromColorRole('base');
    expect(new ThemeColor(brand, null, null, null).equals(ThemeColor.fromColorToken(brand))).toBe(true);
    expect(new ThemeColor(null, 'base', 'info', null).equals(ThemeColor.of('base', 'info'))).toBe(true);
    expect(new ThemeColor(null, 'onBase', null, null, 0.5, role).equals(ThemeColor.fromColorRole('onBase').withOpacity(0.5).over(role))).toBe(true);
    expect(new ThemeColor(null, null, null, ThemeColor.none).isNone).toBe(true);
    expect(() => new ThemeColor(brand, 'base')).toThrow('not several of them');
    expect(() => new ThemeColor(null, null, null, null, 0.5)).toThrow('no token, role or layer');
    expect(() => new ThemeColor(null, null, 'info')).toThrow('no token, role or layer');
    expect(() => new ThemeColor(null, null, null, null, 1, role)).toThrow('no token, role or layer');
  });
});

describe('ThemeColor: a colour that crossed the wire is revived on its twin, however deep it nests', () => {
  const role = (name: string, rest: Record<string, unknown> = {}) => ({ token: null, role: name, roleVariant: null, layer: null, opacity: 1, under: null, isNone: false, ...rest });

  it('rebuilds the colour, the colour beneath it and the token of a literal, and holds the opacity as a single', () => {
    const wire = JSON.parse(
      JSON.stringify(
        role('onBase', {
          opacity: 0.08,
          under: { ...role('base'), role: null, token: { light: { r: 1, g: 2, b: 3, a: 255 }, dark: { r: 4, g: 5, b: 6, a: 255 } }, under: role('surface') },
        }),
      ),
    );

    const colour = hydrate(wire, ThemeColor) as ThemeColor;

    expect(colour).toBeInstanceOf(ThemeColor);
    expect(colour.opacity).toBe(Math.fround(0.08));
    expect(colour.under).toBeInstanceOf(ThemeColor);
    expect(colour.under!.token).toBeInstanceOf(ColorToken);
    expect(colour.under!.under).toBeInstanceOf(ThemeColor);
    expect(colour.under!.under!.role).toBe('surface');
    expect(colour.resolve(photonTheme)).not.toBeNull();
  });

  it('is none for a payload that states nothing, and a role for one that leaves the rest out', () => {
    expect((hydrate({ token: null, role: null }, ThemeColor) as ThemeColor).isNone).toBe(true);
    const bare = hydrate({ role: 'base' }, ThemeColor) as ThemeColor;
    expect(bare.isNone).toBe(false);
    expect(bare.under).toBeNull();
    expect(bare.opacity).toBe(1);
    expect(bare.equals(ThemeColor.fromColorRole('base'))).toBe(true);
  });
});

describe('PartStyle: a look laid over a box, and over another look', () => {
  const anatomy = new BoxStyle({ height: 44, border: new Border(1, NO_COLOR) });
  const lightOf = (token: unknown) => light(token as ColorToken | null);

  it('sets what it states, keeps the rest and reads colours from the theme', () => {
    const box = new PartStyle({
      border: line(2),
      elevation: 1,
      background: ThemeBrush.fromColorRole('surface'),
      hover: new PartDiff({ background: ThemeBrush.fromColorRole('surfaceSubtle') }),
    }).applyTo(anatomy as never, photonTheme) as BoxStyle;

    expect(box.height).toEqual(anatomy.height);
    expect(box.border.start.width).toBe(2);
    expect(box.elevation).toBe(1);
    expect(colorOf(box.background)).toBe(photonTheme.surface);
    expect(box.hover).toBeInstanceOf(StyleDiff);
    expect(colorOf(box.hover?.background)).toBe(photonTheme.surfaceSubtle);
  });

  it('takes the corners of its own over the theme\'s step over the box\'s, and erases a fill with none', () => {
    const box = new BoxStyle({ background: photonTheme.surface });
    expect((new PartStyle({ shape: 'large' }).applyTo(box as never, photonTheme) as BoxStyle).cornerRadius.topLeft).toBe(photonTheme.shape('large'));
    expect(colorOf((new PartStyle().applyTo(box as never, photonTheme) as BoxStyle).background)).toBe(photonTheme.surface);
    expect((new PartStyle({ background: ThemeBrush.none }).applyTo(box as never, photonTheme) as BoxStyle).background).toBeNull();
  });

  it('draws no border whose colour is none, rest and disabled, and keeps the box\'s own where it states none', () => {
    for (const disabled of [false, true]) {
      const applied = (look: PartStyle) => look.applyTo(anatomy as never, photonTheme, 'primary', disabled) as BoxStyle;
      expect(applied(new PartStyle({ border: new ThemeBorder(2, ThemeColor.none) })).border.isNone).toBe(true);
      expect(applied(new PartStyle({ border: line(2) })).border.start.width).toBe(2);
      expect(applied(new PartStyle()).border.start.width).toBe(1);
    }
  });

  it('keeps the gap the box states under every border it draws, and states none of its own', () => {
    const cut = (width: number, cutout = true) => Object.assign(new Border(width, photonTheme.border), { cutout });
    const look = new PartStyle({
      border: line(2),
      hover: new PartDiff({ border: line(3) }),
      focus: new PartDiff({ border: line(4) }),
      pressed: new PartDiff({ background: ThemeBrush.fromColorRole('surfaceSubtle') }),
      populated: new PartDiff({ border: line(5) }),
      disabled: new PartDiff({ border: line(6) }),
    });
    const gaps = (box: BoxStyle) => [box.border, box.hover?.border, box.focus?.border, box.pressed?.border, box.populated?.border]
      .map((border) => (border ? [border.start.width, border.cutout] : null));

    expect(gaps(look.applyTo(new BoxStyle({ border: cut(1) }), photonTheme)), 'a gap at rest is there in each state')
      .toEqual([[2, true], [3, true], [4, true], null, [5, true]]);
    const opening = new BoxStyle({
      border: cut(1, false),
      focus: new StyleDiff({ border: cut(1) }),
      populated: new StyleDiff({ border: cut(1) }),
    });
    expect(gaps(look.applyTo(opening, photonTheme)), 'one that opens with a state opens with it')
      .toEqual([[2, false], [3, false], [4, true], null, [5, true]]);
    const closing = new BoxStyle({ border: cut(1), hover: new StyleDiff({ border: cut(1, false) }) });
    expect(gaps(look.applyTo(closing, photonTheme))[1], 'and one a state closes is closed').toEqual([3, false]);
    expect(gaps(look.applyTo(new BoxStyle({ border: cut(1) }), photonTheme, 'primary', true))[0]).toEqual([6, true]);
    expect(gaps(new PartStyle({ border: line(2) }).applyTo(new BoxStyle({ border: cut(1, false) }), photonTheme))[0]).toEqual([2, false]);
    expect(() => ThemeBorder.fromBorder(cut(1))).toThrow('states no gap');
  });

  it('merges a diff member by member, and a type rides the role it was written for', () => {
    const recipe = new PartStyle({
      background: ThemeBrush.fromColorRole('base'),
      role: 'label',
      type: { size: 13, lineHeight: 16.5, weight: 'semiBold', tracking: 0.1, scaling: TypeScaling.linear(1, 1.3) } as never,
      hover: new PartDiff({ background: ThemeBrush.fromColorRole('hover'), elevation: 1 }),
    });
    const merged = PartStyle.merge(recipe, new PartStyle({ hover: new PartDiff({ elevation: 3 }) }))!;
    expect(merged.hover?.elevation).toBe(3);
    expect(merged.hover?.background?.equals(ThemeBrush.fromColorRole('hover'))).toBe(true);
    expect(merged.type).toBe(recipe.type);
    expect(PartStyle.merge(recipe, new PartStyle({ role: 'caption' }))!.type).toBeNull();
  });

  it('drops the corners under a state\'s diff that names a step of the shape scale', () => {
    const under = new PartDiff({ cornerRadius: new CornerRadii(999), elevation: 1 });
    const merged = PartDiff.merge(under, new PartDiff({ shape: 'small' }))!;
    expect(merged.cornerRadius).toBeNull();
    expect(merged.shape).toBe('small');
    expect(merged.elevation).toBe(1);
    expect(PartDiff.merge(under, new PartDiff({ elevation: 2 }))!.cornerRadius).toEqual(new CornerRadii(999));
  });

  it('lets a nearer step of the scale win over corners stated beneath it', () => {
    const cornered = new PartStyle({ cornerRadius: new CornerRadii(4), shape: 'small' });
    const stepped = PartStyle.merge(cornered, new PartStyle({ shape: 'full' }))!;
    expect(stepped.cornerRadius).toBeNull();
    expect(stepped.applyTo({} as never, photonTheme).cornerRadius).toEqual(new CornerRadii(photonTheme.shape('full')));
    const kept = PartStyle.merge(cornered, new PartStyle({ border: line(1) }))!;
    expect(kept.cornerRadius).toBe(cornered.cornerRadius);
    const both = PartStyle.merge(cornered, new PartStyle({ shape: 'full', cornerRadius: new CornerRadii(7) }))!;
    expect(both.cornerRadius).toEqual(new CornerRadii(7));
  });

  it('dims a disabled look that states none by the theme\'s opacity, and has no state either way', () => {
    const look = new PartStyle({
      background: ThemeBrush.fromColorRole('base'),
      foreground: ThemeColor.fromColorRole('onBase'),
      hover: new PartDiff({ background: ThemeBrush.fromColorRole('hover') }),
      pressed: new PartDiff({ background: ThemeBrush.fromColorRole('pressed') }),
    });
    const box = look.applyTo(anatomy as never, photonTheme, 'primary', true) as BoxStyle;
    expect(colorOf(box.background)).toEqual(photonTheme.colors('primary').base.withOpacity(photonTheme.disabledOpacity));
    expect(box.foreground).toEqual(photonTheme.colors('primary').onBase.withOpacity(photonTheme.disabledOpacity));
    expect(box.hover ?? null).toBeNull();
    expect(box.pressed ?? null).toBeNull();
    expect((look.applyTo(anatomy as never, photonTheme) as BoxStyle).hover).toBeInstanceOf(StyleDiff);
  });

  it('lays a stated disabled diff over the look at rest, and a recipe with no fill stays without one', () => {
    const look = new PartStyle({
      background: ThemeBrush.fromColorRole('base'),
      foreground: ThemeColor.fromColorRole('onBase'),
      elevation: 1,
      disabled: new PartDiff({ background: ThemeBrush.fromColorRole('textPrimary').withOpacity(0.1), elevation: 0 }),
    });
    const box = look.applyTo(anatomy as never, photonTheme, 'primary', true) as BoxStyle;
    expect(lightOf(colorOf(box.background))).toEqual(light(photonTheme.textPrimary.withOpacity(0.1)));
    expect(box.elevation).toBe(0);
    expect(box.foreground).toEqual(photonTheme.colors('primary').onBase);

    // Every member the condition can state is drawn, over the look at rest and over a populated one (C# twin).
    const stated = { cornerRadius: new CornerRadii(5), width: 10, height: 12, role: 'caption' as const };
    const populated = { cornerRadius: new CornerRadii(9), width: 20, height: 24, role: 'bodyL' as const };
    const both = new PartStyle({ role: 'label', disabled: new PartDiff(stated), populated: new PartDiff(populated) });
    const drawn = both.applyTo(anatomy as never, photonTheme, 'primary', true) as BoxStyle;
    expect((drawn.content as { role?: unknown }).role).toBe('caption');
    expect(drawn.populated).toEqual(new PartDiff(stated).resolve(photonTheme));
    expect((both.applyTo(anatomy as never, photonTheme) as BoxStyle).populated).toEqual(new PartDiff(populated).resolve(photonTheme));

    const quiet = new PartStyle({ foreground: ThemeColor.fromColorRole('onBase'), disabled: new PartDiff({ foreground: ThemeColor.fromColorRole('textMuted') }) });
    const quietBox = quiet.applyTo(anatomy as never, photonTheme, 'primary', true) as BoxStyle;
    expect(quietBox.background ?? null).toBeNull();
    expect(quietBox.foreground).toBe(photonTheme.textMuted);
  });
});

describe('VariantStyles: a look per variant under one for all', () => {
  it('reads a variant\'s own member over `all`, never null, and puts a look in every variant with `every`', () => {
    const table = new VariantStyles({ all: new PartStyle({ role: 'label', border: line(1) }), outline: new PartStyle({ border: line(2) }) });
    expect(table.of('outline').border?.start.width).toBe(2);
    expect(table.of('outline').role).toBe('label');
    expect(table.of('ghost').border?.start.width).toBe(1);
    expect(new VariantStyles().of('ghost')).toEqual(new PartStyle());
    const look = new PartStyle({ elevation: 4 });
    for (const variant of ['primary', 'tertiary', 'link'] as const) expect(VariantStyles.every(look).of(variant)).toBe(look);
  });

  it('merges each part look over the one beneath, member by member', () => {
    const under = new VariantStyles({
      all: new PartStyle({ role: 'label' }),
      outline: new PartStyle({ border: line(1), hover: new PartDiff({ elevation: 1 }) }),
    });
    const over = new VariantStyles({
      outline: new PartStyle({ hover: new PartDiff({ elevation: 2, opacity: 0.5 }) }),
      ghost: new PartStyle({ elevation: 3 }),
    });
    const merged = VariantStyles.merge(under, over)!;
    expect(merged.all).toEqual(under.all);
    expect(merged.outline?.border?.start.width).toBe(1);
    expect(merged.outline?.hover).toEqual(new PartDiff({ elevation: 2, opacity: 0.5 }));
    expect(merged.ghost?.elevation).toBe(3);
  });
});

describe('VariantStyles.merge: the nearest layer wins whole (C# VariantStylesTests)', () => {
  const beneath = new VariantStyles({
    all: new PartStyle({ background: ThemeBrush.fromColorRole('border'), border: line(9) }),
    primary: new PartStyle({ background: ThemeBrush.fromColorRole('base') }),
    link: new PartStyle({ padding: EdgeInsets.symmetric(6, 0) }),
    outline: new PartStyle({ border: line(1) }),
  });

  it('lets a member stated for every variant beat what the layer beneath states for one', () => {
    const over = new VariantStyles({
      all: new PartStyle({ background: ThemeBrush.fromColorRole('surface'), padding: EdgeInsets.symmetric(12, 0), border: line(3) }),
    });
    const merged = VariantStyles.merge(beneath, over)!;
    expect(merged.of('primary').background?.equals(ThemeBrush.fromColorRole('surface'))).toBe(true);
    expect(merged.of('link').padding).toEqual(EdgeInsets.symmetric(12, 0));
    expect(merged.of('outline').border?.start.width).toBe(3);
  });

  it('keeps a layer\'s own variant ahead of its all, and the layer beneath\'s own ahead of its all', () => {
    const over = new VariantStyles({
      all: new PartStyle({ background: ThemeBrush.fromColorRole('surface') }),
      primary: new PartStyle({ background: ThemeBrush.fromColorRole('textMuted') }),
    });
    const merged = VariantStyles.merge(beneath, over)!;
    expect(merged.of('primary').background?.equals(ThemeBrush.fromColorRole('textMuted'))).toBe(true);
    expect(merged.of('ghost').background?.equals(ThemeBrush.fromColorRole('surface'))).toBe(true);
    expect(VariantStyles.merge(beneath, null)!.of('primary').background?.equals(ThemeBrush.fromColorRole('base'))).toBe(true);
  });

  it('reads three layers one over the other, however they are grouped', () => {
    const middle = new VariantStyles({
      all: new PartStyle({ background: ThemeBrush.fromColorRole('surface'), elevation: 2 }),
      link: new PartStyle({ elevation: 4 }),
    });
    const near = new VariantStyles({ primary: new PartStyle({ padding: EdgeInsets.all(5) }), all: new PartStyle({ border: line(2) }) });
    const merged = VariantStyles.merge(VariantStyles.merge(beneath, middle), near)!;
    const other = VariantStyles.merge(beneath, VariantStyles.merge(middle, near))!;
    for (const variant of ['primary', 'secondary', 'destructive', 'outline', 'ghost', 'link', 'success', 'warning', 'info', 'tertiary'] as const) {
      const reference = PartStyle.merge(PartStyle.merge(beneath.of(variant), middle.of(variant)), near.of(variant));
      expect(merged.of(variant), variant).toEqual(reference);
      expect(other.of(variant), variant).toEqual(reference);
    }
    expect(merged.of('link').elevation).toBe(4);
  });

  it('reads one variant through two tables as the two merged read it', () => {
    const near = new VariantStyles({
      all: new PartStyle({ background: ThemeBrush.fromColorRole('surface'), hover: new PartDiff({ elevation: 2 }) }),
      primary: new PartStyle({ border: line(3) }),
      link: new PartStyle({ role: 'caption' }),
    });
    const tables = [null, beneath, near, new VariantStyles()];
    for (const under of tables)
      for (const over of tables)
        for (const variant of ['primary', 'secondary', 'outline', 'ghost', 'link'] as const)
          expect(VariantStyles.lookOf(under, over, variant), `${variant}, ${tables.indexOf(over)} over ${tables.indexOf(under)}`)
            .toEqual(VariantStyles.merge(under, over)?.of(variant) ?? new PartStyle());
  });
});

describe('ButtonTheme.default: the SDK\'s own button, from the C# value', () => {
  it('states the ten kinds in roles of the theme, and Photon\'s numbers', () => {
    const container = ButtonTheme.default.container!;
    expect(ButtonTheme.default.minWidth).toBe(64);
    expect(container.of('primary').background?.equals(ThemeBrush.fromColorRole('base'))).toBe(true);
    expect(container.of('outline').border?.start.width).toBe(1);
    expect(container.of('link').padding).toEqual(EdgeInsets.symmetric(6, 0));
    // The label's type is the size's, stated on the button's own ladder (#2570), not the kind's.
    expect(ButtonTheme.default.controls?.container?.of('medium').type?.weight).toBe('semiBold');
  });
});

// The bridge writes a colour with two, four or six legs (C# `ThemeBridge.Token`), and every slot reads it through one
// reader: a slot that kept the first two drew its Standard colour at more contrast once the browser rendered it (#2703).
describe("a colour on the wire keeps every pair it was written with, in whatever slot", () => {
  const legs = [1, 2, 3, 4, 5, 6].map((grey) => [grey, grey, grey, 255] as const);
  const written = (token: ColorToken | null) => [
    token!.light.r, token!.dark.r, token!.moreLight.r, token!.moreDark.r, token!.mediumLight.r, token!.mediumDark.r,
  ];

  it.each([
    [2, [1, 2, 1, 2, 1, 2]],
    [4, [1, 2, 3, 4, 3, 4]],
    [6, [1, 2, 3, 4, 5, 6]],
  ])('with %i legs', (count, expected) => {
    const wire = legs.slice(0, count) as unknown as Parameters<typeof wireToken>[0];

    expect(written(slotToken(wire))).toEqual(expected);
    expect(written(slotThemeColor(wire)!.token as ColorToken)).toEqual(expected);
    const sheet = sheetTheme({ headerBackground: wire, references: [wire] }) as unknown as Record<string, unknown>;
    expect(written(sheet.headerBackground as ColorToken)).toEqual(expected);
    expect(written((sheet.references as ColorToken[])[0])).toEqual(expected);
  });
});

// The twin of a part's shadows (#2482): each read from the theme in every state, one whose colour is none left out,
// and a list laid over another replacing it whole.
describe('theme slots: a shadow that names a role is read from the theme', () => {
  const ringed = new PartStyle({
    shadows: [new ThemeShadow(0, 1, 2, 0, ThemeColor.fromColorRole('border'))],
    hover: new PartDiff({ shadows: [withPatch(new ThemeShadow(0, 0, 0, 2, ThemeColor.fromColorRole('focusRing')), { inner: true })] }),
  });

  it('resolves each state from the theme in hand', () => {
    const box = ringed.applyTo(new BoxStyle(), photonTheme);

    expect(box.shadows).toEqual([new ShadowSpec(0, 1, 2, 0, photonTheme.border)]);
    expect(box.hover?.shadows).toEqual([withPatch(new ShadowSpec(0, 0, 0, 2, photonTheme.focusRing), { inner: true })]);
  });

  it('leaves out one whose colour is none', () => {
    const none = new PartStyle({ shadows: [new ThemeShadow(0, 1, 2, 0, ThemeColor.none), ...ringed.shadows!] });

    expect(none.applyTo(new BoxStyle(), photonTheme).shadows).toEqual([new ShadowSpec(0, 1, 2, 0, photonTheme.border)]);
  });

  it('keeps the box\'s list when the look states none, and replaces it whole when it does', () => {
    const own = [new ShadowSpec(0, 2, 4, 0, photonTheme.textPrimary)];
    const boxed = new BoxStyle({ shadows: own });

    expect(new PartStyle().applyTo(boxed, photonTheme).shadows).toBe(own);
    expect(new PartStyle({ shadows: [] }).applyTo(boxed, photonTheme).shadows).toEqual([]);
    expect(ringed.applyTo(boxed, photonTheme).shadows).toHaveLength(1);
  });

  it('refuses a blur below zero where a box or a diff is written', () => {
    const negative = [new ShadowSpec(0, 2, -1, 0, photonTheme.textPrimary)];

    expect(() => new BoxStyle({ shadows: negative })).toThrow("A shadow's blur is zero or more. (Parameter 'Shadows')");
    expect(() => new StyleDiff({ shadows: negative })).toThrow("A shadow's blur is zero or more. (Parameter 'Shadows')");
  });
});

// #2997: the icon button's and the chip's tables of kinds, their generated defaults, and the midpoint Photon's tonal hover
// is, which the bridge writes as `mid`.
describe('the icon button and the chip slots', () => {
  it('a midpoint resolves as the tokens’ own, and crosses as `mid`', () => {
    const colors = photonTheme.colors('primary');
    // The bridge's form: a midpoint is a layer under what it is taken half way to, never a role beside it.
    const written = slotThemeColor({ color: { role: 'subtle' }, mid: { role: 'base' } })!;

    expect(written.equals(ColorRoleExtensions.midpointWith('subtle', ThemeColor.fromColorRole('base')))).toBe(true);
    expect(written.resolve(photonTheme, 'primary')).toEqual(colors.subtle.midpointWith(colors.base));
    expect(written.withOpacity(0.5).resolve(photonTheme, 'primary')).toEqual(
      colors.subtle.midpointWith(colors.base).withOpacity(0.5),
    );
    expect(ThemeColor.fromColorRole('base').midpointWith(written).equals(written)).toBe(false);
  });

  it('a table gives a kind its own look over all, and the nearest layer wins whole', () => {
    const under = new ChipStyles({ all: new PartStyle({ elevation: 1 }), filter: new PartStyle({ elevation: 2, opacity: 0.5 }) });
    const merged = ChipStyles.merge(under, new ChipStyles({ all: new PartStyle({ elevation: 3 }) }))!;

    expect(merged.of('filter').elevation).toBe(3);
    expect(merged.of('filter').opacity).toBe(0.5);
    expect(IconButtonStyles.every(new PartStyle({ elevation: 4 })).of('outline').elevation).toBe(4);
    expect(() => new IconButtonStyles().of('nothing' as never)).toThrow();
  });

  it('the generated design system hands each record its default, which Photon’s slots are', () => {
    expect(photonTheme.iconButton).toBe(IconButtonTheme.default);
    expect(photonTheme.chip).toBe(ChipTheme.default);
    expect(IconButtonTheme.default.container!.of('tonal').hover!.background).toBeDefined();
  });
});

describe('the selection controls\' slot (#2998)', () => {
  it('reads each control\'s parts by set, and Photon\'s slot is its default', () => {
    const read = selectionControlsTheme({
      checkbox: { selectedError: { box: { width: 18 } }, gap: 5 },
      slider: { handle: { pressed: { width: 2 } }, handleGap: 6 },
    });

    expect(read.checkbox!.selectedError!.box).toBeInstanceOf(PartStyle);
    expect(read.checkbox!.gap).toBe(5);
    expect(read.slider!.handle!.pressed).toBeInstanceOf(PartDiff);
    expect(read.slider!.handleGap).toBe(6);
    expect(photonTheme.selectionControls).toBe(SelectionControlsTheme.default);
  });

  it('reads an empty disabled diff back as one, not as none: the part is drawn as at rest (2.5)', () => {
    const read = selectionControlsTheme({ switch: { rest: { handle: { disabled: {} }, track: {} } } });
    const handle = read.switch!.rest!.handle!;

    expect(handle.disabled).toBeInstanceOf(PartDiff);
    expect(read.switch!.rest!.track!.disabled).toBeNull();
    const fill = photonTheme.surface;
    const drawn = new PartStyle({ background: ThemeBrush.fromColorToken(fill), disabled: handle.disabled })
      .applyTo(new BoxStyle(), photonTheme, 'primary', true);
    expect((drawn.background as SolidBrush).color).toEqual(fill);
    expect(drawn.opacity ?? 1).toBe(1);
  });
});

// A member a record declares and its reader leaves out reads as null in the browser, so the look the server drew goes when
// the page's code takes over, and only under a theme that states that member. The readers
// of the slots are listed here, and those of the records a slot nests.
describe('a slot is read whole', () => {
  const nested: Record<string, [object, (data: SlotData) => unknown]> = {
    PartStyle: [new PartStyle(), slotPartStyle],
    PartDiff: [new PartDiff(), slotPartDiff],
    VariantStyles: [new VariantStyles(), slotVariantStyles],
    SizeStyles: [new SizeStyles(), slotSizeStyles],
    IconButtonStyles: [new IconButtonStyles(), slotIconButtonStyles],
    ChipStyles: [new ChipStyles(), slotChipStyles],
    CheckboxParts: [new CheckboxParts(), slotCheckboxParts],
    CheckboxTheme: [new CheckboxTheme(), slotCheckboxTheme],
    RadioParts: [new RadioParts(), slotRadioParts],
    RadioTheme: [new RadioTheme(), slotRadioTheme],
    SwitchParts: [new SwitchParts(), slotSwitchParts],
    SwitchTheme: [new SwitchTheme(), slotSwitchTheme],
    SliderTheme: [new SliderTheme(), slotSliderTheme],
  };
  const slots = Object.entries(slotBuilders).map(
    ([name, read]) => [name, Object.keys(read({}) as object), read] as const,
  );
  const records = Object.entries(nested).map(([name, [record, read]]) => [name, Object.keys(record), read] as const);

  it.each([...slots, ...records])('%s: its reader asks the wire for every member it declares', (_, members, read) => {
    const asked = new Set<PropertyKey>();
    read(
      new Proxy({} as SlotData, {
        get: (_target, name) => void asked.add(name),
        ownKeys: () => [...members],
        getOwnPropertyDescriptor: () => ({ enumerable: true, configurable: true }),
      }),
    );

    expect(members.length).toBeGreaterThan(0);
    expect(members.filter((member) => !asked.has(member))).toEqual([]);
  });
});

describe('a part that states a minimum width', () => {
  it('writes it on its box, over the box a component built, and keeps it through a merge', () => {
    const merged = PartStyle.merge(new PartStyle({ minWidth: 280 }), new PartStyle({ height: 40 }))!;
    expect((merged.applyTo({ minWidth: 64 }, photonTheme) as BoxStyle).minWidth).toBe(280);
    expect((new PartStyle().applyTo({ minWidth: 64 }, photonTheme) as BoxStyle).minWidth).toBe(64);
  });
});
