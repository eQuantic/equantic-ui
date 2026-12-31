/**
 * Mirrors of the C# theme slots of `docs/ELEMENT-TREE-PLAN.md` §3.10: the control ladder (`SizeLadder`,
 * `DensityLadder`, `ControlsTheme`), the Button's, the form controls' (the IconButton's,
 * the fields', the selection controls', the segmented controls' and the Chip's), the surfaces' (modal,
 * menu, notice, card and progress) and the families' (navigation, list, table, badge, calendar and the
 * rendered document's), every member optional. A member left null is the next step of the slot order.
 * Built from a config object, as eqc writes a record whose members are all `init`
 * (`new ButtonTheme({ minWidth })`), and from the bridge's JSON (`theme-bridge.ts`).
 */

import { hashesByValue } from '../utils/hash';
import {
  Border,
  BorderSide,
  Color,
  ColorToken,
  CornerRadii,
  EdgeInsets,
  FluidSize,
  FontFamily,
  FontFile,
  ShadowSpec,
  SizeValue,
  SpaceScale,
  ThemeValues,
  TypeScaling,
  TypeStop,
  TypeStyle,
  type AppTheme,
} from './value-types';
import { hydrate, type HydratableConstructor, type HydrationSpec } from '../utils/hydrate';
import { equals } from '../utils/equals';
import { exception } from '../utils/exceptions';
import { invalidArgument, refusedValue, throwIfNull } from '../utils/guards';
import { initialize, type Settled } from '../utils/initializer';
import { FourSides, sameSide } from './border-sides';
import type { BorderAlignValue, BorderLineValue } from './enums.generated';
import type { ColorValue, ContentStyleValue, TransitionSpecValue, TypeStyleValue } from './nodes';
import { TransitionSpec } from './transition-spec';
import { ContentStyle } from './content-style';
import { MotionSpec } from './primitive-values';
// The TYPE alone: the generated theme builds its slots with this module's builders, so a value import would be a cycle.
import type { MotionRoles } from './design-system.generated';
import { SheetTheme } from './sheet-theme';
import type { BoxStyle, Brush, SolidBrush } from './vocabulary';
import { IconGlyph } from './icon-glyph';
import type {
  ChipKindValue,
  ColorRoleValue,
  CrossAlignValue,
  DensityValue,
  FontWeightValue,
  IconButtonKindValue,
  IconGlyphStyleValue,
  SegmentedOverflowValue,
  LabelPlacementValue,
  ProgressTrackValue,
  ShapeScaleValue,
  SizeVariantValue,
  TypeRoleValue,
  VariantValue,
} from './enums.generated';

/** A value per size, each optional (`small` · `medium` · `large` · `xLarge` · `xSmall`). */
export class SizeLadder {
  small: number | null = null;
  medium: number | null = null;
  large: number | null = null;
  xLarge: number | null = null;
  xSmall: number | null = null;

  constructor(config?: Partial<SizeLadder>) {
    if (config) Object.assign(this, config);
  }

  /** C# `SizeLadder.Of(size)`: the rung, or null where the ladder states none; a value that is no size is refused. */
  of(size: SizeVariantValue): number | null {
    switch (size) {
      case 'small':
        return this.small;
      case 'medium':
        return this.medium;
      case 'large':
        return this.large;
      case 'xLarge':
        return this.xLarge;
      case 'xSmall':
        return this.xSmall;
      default:
        throw noSize(size, 'A size this ladder has no rung for.');
    }
  }

  /** C# `SizeLadder.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: SizeLadder | null, over: SizeLadder | null): SizeLadder | null {
    return mergeSlot(under, over);
  }
}

/** A `SizeLadder` per density: both ride, since the density is the browser's to report. */
export class DensityLadder {
  comfortable: SizeLadder | null = null;
  compact: SizeLadder | null = null;

  constructor(config?: Partial<DensityLadder>) {
    if (config) Object.assign(this, config);
  }

  /** C# `DensityLadder.Of(size, density)`: the rung on the density's side. */
  of(size: SizeVariantValue, density: DensityValue): number | null {
    return ((density === 'compact' ? this.compact : this.comfortable) ?? unstatedLadder).of(size);
  }

  /** C# `DensityLadder.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: DensityLadder | null, over: DensityLadder | null): DensityLadder | null {
    return mergeSlot(under, over);
  }
}

/** What a `DensityLadder` side left null reads, so a value that is no size is refused there too. */
const unstatedLadder = new SizeLadder();

const noSize = (size: SizeVariantValue, message: string): Error => refusedValue('size', size, message, String);

/** The theme's control ladder: what a control of each size measures and looks like (C# `ControlsTheme`). */
export class ControlsTheme {
  defaultSize: SizeVariantValue | null = null;
  height: DensityLadder | null = null;
  paddingX: DensityLadder | null = null;
  gap: SizeLadder | null = null;
  outlineWidth: SizeLadder | null = null;
  container: SizeStyles | null = null;
  compactContainer: SizeStyles | null = null;
  selected: SizeStyles | null = null;

  constructor(config?: Partial<ControlsTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `ControlsTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(
    under: ControlsTheme | null | undefined,
    over: ControlsTheme | null | undefined,
  ): ControlsTheme | null {
    return mergeSlot(under, over);
  }
}

/**
 * The Button's slot: its own ladder ahead of the theme's, the width it never shrinks below, and the look of its container
 * in each variant (C# `ButtonTheme`, #2568).
 */
export class ButtonTheme {
  controls: ControlsTheme | null = null;
  minWidth: number | null = null;
  container: VariantStyles | null = null;
  icon: VariantStyles | null = null;

  constructor(config?: Partial<ButtonTheme>) {
    if (config) Object.assign(this, config);
  }

  /**
   * C# `ButtonTheme.Default`: the SDK's own button, what a theme that states no recipe draws, from that theme's roles.
   * Written once, from the C# value (`DesignSystemTsGenerator`), and handed here by the generated design system, which
   * the runtime loads with the vocabulary; a slot laid over it restates only what it changes.
   */
  static get default(): ButtonTheme {
    if (defaultButtonTheme === null) {
      throw new Error(
        "ButtonTheme.default was read before the generated design system defined it: import './design-system.generated'.",
      );
    }
    return defaultButtonTheme;
  }

  /** The generated design system hands the twin of C# `ButtonTheme.Default` over, once. */
  static defineDefault(theme: ButtonTheme): void {
    defaultButtonTheme = theme;
  }

  /** C# `ButtonTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: ButtonTheme | null | undefined, over: ButtonTheme | null | undefined): ButtonTheme | null {
    return mergeSlot(under, over);
  }
}

let defaultButtonTheme: ButtonTheme | null = null;

/** The slot records a merge recurses into: a member holding one is merged member by member, as the C#
 * `Merge` of the record that holds it does. A family adds its records here. */
export const slotClasses = new Set<unknown>([SizeLadder, DensityLadder, ControlsTheme, ButtonTheme]);

/** A table's own member for a size, which C# reads in its `Of`; a value that is no size is refused. */
function sized<T>(table: { small: T; medium: T; large: T; xLarge: T; xSmall: T }, size: SizeVariantValue): T {
  switch (size) {
    case 'small':
    case 'medium':
    case 'large':
    case 'xLarge':
    case 'xSmall':
      return table[size];
    default:
      throw noSize(size, 'A size this table has no member for.');
  }
}

/** C# `SizeStyles`: a part look per size and one laid under them all (#2570). */
export class SizeStyles {
  all: PartStyle | null = null;
  small: PartStyle | null = null;
  medium: PartStyle | null = null;
  large: PartStyle | null = null;
  xLarge: PartStyle | null = null;
  xSmall: PartStyle | null = null;

  constructor(config?: Partial<SizeStyles>) {
    if (config) Object.assign(this, config);
  }

  /** C# `Of(size)`: the size's own member laid over `all`, never null; a value that is no size is refused. */
  of(size: SizeVariantValue): PartStyle {
    return PartStyle.merge(this.all, sized(this, size)) ?? new PartStyle();
  }

  /** C# `SizeStyles.LookOf`: one size read through two tables, `over` the nearer. */
  static lookOf(
    under: SizeStyles | null | undefined,
    over: SizeStyles | null | undefined,
    size: SizeVariantValue,
  ): PartStyle {
    const near = over?.of(size) ?? null;
    return !under || under === over ? (near ?? new PartStyle()) : PartStyle.merge(under.of(size), near)!;
  }

  /** C# `SizeStyles.Merge` (`mergeSlot`, then `afterMerge`): the nearest layer wins whole. */
  static merge(under: SizeStyles | null | undefined, over: SizeStyles | null | undefined): SizeStyles | null {
    return mergeSlot(under, over);
  }

  /** What `mergeSlot` adds to a member-by-member merge, as `VariantStyles.afterMerge` does for a table of kinds. */
  static readonly afterMerge = nearestWins;
}


/**
 * The twin of every slot record's C# `Merge`: `over`'s members laid over `under`'s. A member `over`
 * names wins, one it leaves null is `under`'s, and a member holding a slot record merges the same way.
 * Null when both are. A colour, insets or a type style is a value and is taken whole.
 */
export function mergeSlot<T extends object>(under: T | null | undefined, over: T | null | undefined): T | null {
  if (over == null) return under ?? null;
  if (under == null) return over;
  const merged = new (over.constructor as new () => T)() as unknown as Record<string, unknown>;
  const below = under as unknown as Record<string, unknown>;
  const above = over as unknown as Record<string, unknown>;
  for (const key of new Set([...Object.keys(below), ...Object.keys(above)])) {
    const a = below[key];
    const b = above[key];
    merged[key] =
      a != null && b != null && typeof b === 'object' && slotClasses.has((b as object).constructor)
        ? mergeSlot(a as object, b as object)
        : (b ?? a ?? null);
  }
  // A record whose merge is more than member by member says what, once its members are laid.
  (over.constructor as { afterMerge?: (merged: object, under: object, over: object) => void }).afterMerge?.(
    merged,
    below,
    above,
  );
  return merged as unknown as T;
}

// ---- a part's look (C# `ThemeColor`, `PartDiff`, `PartStyle`, `VariantStyles`; #2568) ----------------------------------------

/**
 * The constructors a part look needs of the vocabulary and cannot import: `vocabulary.ts` is the heavy module of the
 * runtime, and it imports the design system, which imports this file. It binds its own once it is evaluated
 * (`bindStyleClasses`), and a part look reads them when it is applied, long after.
 */
interface StyleClasses {
  BoxStyle: new (config: object) => BoxStyle;
  StyleDiff: new (config: object) => object;
  /** The abstract base a payload's brush is revived through, and the solid a part look resolves a colour into. */
  Brush: HydratableConstructor;
  SolidBrush: new (color: ColorToken) => SolidBrush;
}
let styleClasses: StyleClasses | null = null;

/** `vocabulary.ts` hands over the twins of `BoxStyle`, `StyleDiff` and the brushes, which a part look builds. */
export function bindStyleClasses(classes: StyleClasses): void {
  styleClasses = classes;
}

function styled(): StyleClasses {
  if (styleClasses === null) {
    throw new Error("A part look was applied before the vocabulary bound its style classes: import './vocabulary'.");
  }
  return styleClasses;
}

/** The roles of a variant, which are read from `theme.colors(variant)`: the rest are members of the theme itself. */
const variantRoles: ReadonlySet<string> = new Set(['base', 'onBase', 'pressed', 'subtle', 'onSubtle', 'hover']);

/** C# `ColorRoleExtensions.Resolve`: the colour the role names under the theme, for the variant a role of a variant is read for. */
function resolveRole(role: ColorRoleValue, theme: AppTheme, variant: VariantValue): ColorToken {
  const named = variantRoles.has(role)
    ? (theme.colors(variant) as unknown as Record<string, ColorToken>)[role]
    : (theme as unknown as Record<string, ColorToken>)[role];
  if (named === undefined) throw new RangeError(`A colour role the theme does not name: ${role}.`);
  return named;
}

/** Members a colour is made of (C# `ThemeColorNode`), each of which may be null. */
interface ThemeColorParts {
  token?: ColorToken | null;
  role?: ColorRoleValue | null;
  roleVariant?: VariantValue | null;
  layer?: ThemeColor | null;
  opacity?: number;
  under?: ThemeColor | null;
  midpoint?: ThemeColor | null;
}

/**
 * C# `ThemeColor` (#2568): a token of its own, a role of the theme or none, taken at an opacity and laid over another,
 * resolved where a component builds, from the theme in hand. Exactly one of `token`, `role` and `layer` is set on a colour
 * that is not none.
 */
export class ThemeColor {
  readonly token: ColorToken | null;
  readonly role: ColorRoleValue | null;
  readonly roleVariant: VariantValue | null;
  readonly layer: ThemeColor | null;
  readonly opacity: number;
  readonly under: ThemeColor | null;
  readonly midpoint: ThemeColor | null;

  /**
   * The C# constructor, by position, as a page's own `new ThemeColor(…)` is written: a token, a role or a layer, and
   * what is laid over it. It refuses what C# does: more than one of the three, or none of them with something said of it.
   */
  constructor(
    token: ColorToken | null = null,
    role: ColorRoleValue | null = null,
    roleVariant: VariantValue | null = null,
    layer: ThemeColor | null = null,
    opacity = 1,
    under: ThemeColor | null = null,
    midpoint: ThemeColor | null = null,
  ) {
    // A layer or a colour beneath that is none is not stated.
    const layered = layer === null || layer.isNone ? null : layer;
    const beneath = under === null || under.isNone ? null : under;
    const halfway = midpoint === null || midpoint.isNone ? null : midpoint;
    const stated = [token, role, layered].filter(part => part !== null).length;
    if (stated > 1) {
      throw exception(
        'System.ArgumentException',
        "A colour is a token, a role or a layer, not several of them. (Parameter 'token')",
      );
    }
    if (stated === 0 && (opacity !== 1 || beneath !== null || halfway !== null || roleVariant !== null)) {
      throw exception(
        'System.ArgumentException',
        "A colour with no token, role or layer has no opacity, variant or colour beneath it. (Parameter 'token')",
      );
    }
    this.token = token;
    this.role = role;
    this.roleVariant = roleVariant;
    this.layer = layered;
    this.opacity = opacity;
    this.under = beneath;
    this.midpoint = halfway;
  }

  /** A colour from the members it is made of, by name: what the operations and the bridge's reader build one with. */
  static from(parts: ThemeColorParts): ThemeColor {
    return new ThemeColor(parts.token, parts.role, parts.roleVariant, parts.layer, parts.opacity, parts.under, parts.midpoint);
  }

  /** C# `ThemeColor.None`: no colour. */
  static readonly none = new ThemeColor();

  /**
   * What a colour that crossed the wire (a part look in a page's state, a Server Action's result or a theme's own record) is
   * revived by, as an in-source record's own `$hydration` is: the members EqJson writes (the C# constructor's own, `Token`,
   * `Role`, `RoleVariant`, `Layer`, `Opacity`, `Under`, `Midpoint`), the token and the colours it holds on this twin again, however
   * deep they nest, and the opacity as the single it is. The compiler names this twin for a type that holds itself.
   */
  static readonly $hydration: Readonly<Record<string, HydrationSpec>> = {
    token: ColorToken,
    layer: ThemeColor,
    under: ThemeColor,
    midpoint: ThemeColor,
    opacity: 'single',
  };

  /** The colour no member of a payload states: a payload that leaves out a null member is still none. */
  static readonly $zero = (): ThemeColor => new ThemeColor();

  /** C# `ThemeColor.Of(role, variant)`: the role of the variant it names, whichever variant the part is drawn in. */
  static of(role: ColorRoleValue, variant: VariantValue): ThemeColor {
    return ThemeColor.from({ role, roleVariant: variant });
  }

  /** C# `implicit operator ThemeColor(ColorToken)`: a literal. */
  static fromColorToken(token: ColorToken): ThemeColor {
    return ThemeColor.from({ token });
  }

  /** C# `implicit operator ThemeColor(ColorRole)`: a role of the theme, or of the variant the part is drawn in. */
  static fromColorRole(role: ColorRoleValue): ThemeColor {
    return ThemeColor.from({ role });
  }

  /** C# `IsNone`. */
  get isNone(): boolean {
    return this.token === null && this.role === null && this.layer === null;
  }

  /** C# `WithOpacity`: every leg's alpha scaled. None stays none, and a literal takes the opacity into its legs. */
  withOpacity(opacity: number): ThemeColor {
    if (this.isNone || opacity === 1) return this;
    if (this.token !== null && this.under === null) return ThemeColor.from({ token: this.token.withOpacity(opacity) });
    if (this.under === null) return this.with({ opacity: Math.fround(this.opacity * opacity) });
    return ThemeColor.from({ layer: this, opacity });
  }

  /** C# `Over`: source-over of straight alpha in sRGB, leg by leg. Over no colour it is itself. */
  over(under: ThemeColor): ThemeColor {
    if (under.isNone) return this;
    if (this.isNone) return under;
    if (this.token !== null && this.under === null && under.token !== null && under.under === null) {
      return ThemeColor.from({ token: this.token.over(under.token) });
    }
    if (this.under === null) return this.with({ under });
    return ThemeColor.from({ layer: this, under });
  }

  /** C# `MidpointWith`: half way between the two, leg by leg. A midpoint with no colour is the other one. */
  midpointWith(other: ThemeColor): ThemeColor {
    if (other.isNone) return this;
    if (this.isNone) return other;
    if (this.token !== null && this.under === null && other.token !== null && other.under === null) {
      return ThemeColor.from({ token: this.token.midpointWith(other.token) });
    }
    return ThemeColor.from({ layer: this, midpoint: other });
  }

  /** C# `Resolve(theme, variant)`: the token this colour is under the theme, null for none. */
  resolve(theme: AppTheme, variant: VariantValue = 'primary'): ColorToken | null {
    if (this.isNone) return null;
    let colour =
      this.token ??
      (this.role !== null ? resolveRole(this.role, theme, this.roleVariant ?? variant) : this.layer!.resolve(theme, variant)!);
    if (this.midpoint !== null) colour = colour.midpointWith(this.midpoint.resolve(theme, variant)!);
    if (this.opacity !== 1) colour = colour.withOpacity(this.opacity);
    return this.under !== null ? colour.over(this.under.resolve(theme, variant)!) : colour;
  }

  /** Value equality, as the record struct's in C#. */
  equals(other: ThemeColor | null | undefined): boolean {
    return (
      other != null &&
      sameToken(this.token, other.token) &&
      this.role === other.role &&
      this.roleVariant === other.roleVariant &&
      this.opacity === other.opacity &&
      (this.layer?.equals(other.layer) ?? other.layer === null) &&
      (this.under?.equals(other.under) ?? other.under === null) &&
      (this.midpoint?.equals(other.midpoint) ?? other.midpoint === null)
    );
  }

  private with(parts: ThemeColorParts): ThemeColor {
    return ThemeColor.from({
      token: this.token,
      role: this.role,
      roleVariant: this.roleVariant,
      layer: this.layer,
      opacity: this.opacity,
      under: this.under,
      midpoint: this.midpoint,
      ...parts,
    });
  }
}

const sameToken = (a: ColorToken | null, b: ColorToken | null): boolean =>
  a === b || (a !== null && b !== null && JSON.stringify(a.toJSON()) === JSON.stringify(b.toJSON()));

/**
 * The twin of C# `ColorRoleExtensions`, as the static home its extensions lower to (`role.WithOpacity(0.1f)` is
 * `ColorRoleExtensions.withOpacity(role, 0.1)`, the receiver first): what a role names under a theme, and the two
 * operations a recipe states on a colour.
 */
export class ColorRoleExtensions {
  static resolve(role: ColorRoleValue, theme: AppTheme, variant: VariantValue = 'primary'): ColorToken {
    return resolveRole(role, theme, variant);
  }

  static withOpacity(role: ColorRoleValue, opacity: number): ThemeColor {
    return ThemeColor.fromColorRole(role).withOpacity(opacity);
  }

  static over(role: ColorRoleValue, under: ThemeColor): ThemeColor {
    return ThemeColor.fromColorRole(role).over(under);
  }

  /** C# `role.MidpointWith(other)`. */
  static midpointWith(role: ColorRoleValue, other: ThemeColor): ThemeColor {
    return ThemeColor.fromColorRole(role).midpointWith(other);
  }
}

/**
 * C# `PartDiff.NearerCorners`, the corners of two layers merged, a look's and a diff's: corners win over a step of the
 * shape scale within one layer, so a nearer layer that names a step and no corners drops the corners beneath it.
 */
const nearerCorners = (
  under: { cornerRadius: CornerRadii | null },
  over: { cornerRadius: CornerRadii | null; shape: ShapeScaleValue | null },
): CornerRadii | null => over.cornerRadius ?? (over.shape == null ? (under.cornerRadius ?? null) : null);

/**
 * C# `ThemeBrush` (#2528): the fill a part look states, a brush whose colours are `ThemeColor`s, resolved where a
 * component builds. No `shape` and one colour is a solid; no `shape` and no colour is no fill.
 */
export class ThemeBrush {
  readonly shape: Brush | null;
  readonly colors: readonly ThemeColor[];
  readonly opacity: number;

  constructor(shape: Brush | null = null, colors: readonly ThemeColor[] | null = null, opacity = 1) {
    const count = colors?.length ?? 0;
    if (shape === null ? count > 1 : count !== shape.colors.length) {
      const why =
        shape === null
          ? `A fill with no shape is a solid of one colour, and ${count} were given.`
          : `This brush paints with ${shape.colors.length} colour(s), and ${count} were given.`;
      throw invalidArgument(why, 'colors');
    }
    // A solid of no colour is no fill.
    const stated = count > 0 && !(shape === null && colors![0].isNone);
    this.shape = shape;
    this.colors = stated ? [...colors!] : [];
    this.opacity = shape === null && !stated ? 1 : opacity;
  }

  /** C# `ThemeBrush.None`: no fill. */
  static readonly none = new ThemeBrush();

  static readonly $zero = (): ThemeBrush => new ThemeBrush();

  /** C# `ThemeBrush.Of(shape, colors)`: the shape, painted with these colours. */
  static of(shape: Brush, colors: readonly ThemeColor[]): ThemeBrush {
    throwIfNull(shape, 'shape');
    throwIfNull(colors, 'colors');
    if (colors.length !== shape.colors.length) {
      throw invalidArgument(`This brush paints with ${shape.colors.length} colour(s), and ${colors.length} were given.`, 'colors');
    }
    return isPlainSolid(shape) ? new ThemeBrush(null, colors) : new ThemeBrush(shape, colors);
  }

  /** C# `implicit operator ThemeBrush(ThemeColor)`. */
  static fromThemeColor(color: ThemeColor): ThemeBrush {
    return new ThemeBrush(null, [color]);
  }

  /** C# `implicit operator ThemeBrush(ColorRole)`. */
  static fromColorRole(role: ColorRoleValue): ThemeBrush {
    return new ThemeBrush(null, [ThemeColor.fromColorRole(role)]);
  }

  /** C# `implicit operator ThemeBrush(ColorToken)`. */
  static fromColorToken(token: ColorToken): ThemeBrush {
    return new ThemeBrush(null, [ThemeColor.fromColorToken(token)]);
  }

  /** C# `implicit operator ThemeBrush(Brush)`: a brush of the theme's own tokens. */
  static fromBrush(brush: Brush): ThemeBrush {
    const colors = brush.colors.map((color) => ThemeColor.fromColorToken(color));
    return isPlainSolid(brush) ? new ThemeBrush(null, colors) : new ThemeBrush(brush, colors);
  }

  /** C# `IsNone`. */
  get isNone(): boolean {
    return this.shape === null && this.colors.length === 0;
  }

  /** C# `WithOpacity`: every colour's alpha scaled. No fill stays none. */
  withOpacity(opacity: number): ThemeBrush {
    if (this.isNone || opacity === 1) return this;
    if (this.shape === null) return new ThemeBrush(null, [this.colors[0].withOpacity(opacity)]);
    return new ThemeBrush(this.shape, this.colors, Math.fround(this.opacity * opacity));
  }

  /** C# `Resolve(theme, variant)`: the brush a box takes under the theme, null for no fill. */
  resolve(theme: AppTheme, variant: VariantValue = 'primary'): Brush | null {
    if (this.isNone) return null;
    if (this.shape === null) {
      const solid = this.colors[0].withOpacity(this.opacity).resolve(theme, variant);
      return solid === null ? null : new (styled().SolidBrush)(solid);
    }
    const painted = this.shape.withColors(
      this.colors.map((color) => color.resolve(theme, variant) ?? new ColorToken(Color.transparent)),
    );
    return this.opacity === 1 ? painted : painted.withOpacity(this.opacity);
  }

  /** Value equality, as the record struct's in C#. */
  equals(other: ThemeBrush | null | undefined): boolean {
    return (
      other != null &&
      this.opacity === other.opacity &&
      this.colors.length === other.colors.length &&
      this.colors.every((color, i) => color.equals(other.colors[i])) &&
      equals(this.shape, other.shape)
    );
  }
}

/** A colour laid and clipped where every solid is, which needs no shape (C# `IsPlainSolid`). */
const isPlainSolid = (brush: Brush): boolean =>
  brush.brushKind === 'solid' && brush.area === 'border' && brush.clipTo === 'border';

/**
 * C# `ThemeShadow` (#2482): a shadow a part of a component states, its colour a `ThemeColor` resolved where a component
 * builds.
 */
export class ThemeShadow {
  readonly offsetX: number;
  readonly offsetY: number;
  readonly blur: number;
  readonly spread: number;
  readonly color: ThemeColor;
  /** C# `Inner`, set by an initializer or a `with`. */
  readonly inner: boolean = false;

  constructor(offsetX = 0, offsetY = 0, blur = 0, spread = 0, color: ThemeColor = new ThemeColor()) {
    this.offsetX = offsetX;
    this.offsetY = offsetY;
    this.blur = blur;
    this.spread = spread;
    this.color = color;
  }

  static readonly $hydration: Readonly<Record<string, HydrationSpec>> = { color: ThemeColor };

  static readonly $zero = (): ThemeShadow => new ThemeShadow();

  /** C# `implicit operator ThemeShadow(ShadowSpec)`: a literal. */
  static fromShadowSpec(shadow: ShadowSpec): ThemeShadow {
    const { offsetX, offsetY, blur, spread, color, inner } = shadow;
    return Object.assign(new ThemeShadow(offsetX, offsetY, blur, spread, ThemeColor.fromColorToken(color)), { inner });
  }

  /** C# `Resolve(theme, variant)`: the shadow under the theme, null when its colour resolves to none. */
  resolve(theme: AppTheme, variant: VariantValue = 'primary'): ShadowSpec | null {
    const color = this.color.resolve(theme, variant);
    return color === null
      ? null
      : Object.assign(new ShadowSpec(this.offsetX, this.offsetY, this.blur, this.spread, color), { inner: this.inner });
  }

  /** Value equality, as the record struct's in C#. */
  equals(other: ThemeShadow | null | undefined): boolean {
    return (
      other != null &&
      this.offsetX === other.offsetX &&
      this.offsetY === other.offsetY &&
      this.blur === other.blur &&
      this.spread === other.spread &&
      this.inner === other.inner &&
      this.color.equals(other.color)
    );
  }
}

/** C# `ThemeBorderSide` (#712): a side a part of a component states, its colour a `ThemeColor`. */
export class ThemeBorderSide implements Settled {
  constructor(
    readonly width = 0,
    readonly color: ThemeColor = new ThemeColor(),
    readonly line: BorderLineValue = 'solid',
  ) {
    this.$settle();
  }

  static readonly $hydration: Readonly<Record<string, HydrationSpec>> = { color: ThemeColor };

  static readonly $zero = (): ThemeBorderSide => new ThemeBorderSide();

  /** The side's width is a `BorderSide`'s, refused as it refuses one. */
  $settle(): void {
    new BorderSide(this.width);
  }

  /** Whether it has no width. */
  get isNone(): boolean {
    return this.width === 0;
  }

  /** C# `implicit operator ThemeBorderSide(BorderSide)`: a literal. */
  static fromBorderSide(side: BorderSide): ThemeBorderSide {
    return new ThemeBorderSide(side.width, ThemeColor.fromColorToken(side.color), side.line);
  }

  /** C# `Resolve(theme, variant)`: none where the width is 0 or the colour resolves to none. */
  resolve(theme: AppTheme, variant: VariantValue = 'primary'): BorderSide {
    const color = this.isNone ? null : this.color.resolve(theme, variant);
    return color === null ? new BorderSide() : new BorderSide(this.width, color, this.line);
  }

  /** C# `WithWidth`, internal: a side with no width stays none, and a width no side can have is refused either way. */
  withWidth(width: number): ThemeBorderSide {
    const wide = new ThemeBorderSide(width, this.color, this.line);
    return this.isNone ? this : wide;
  }

  /** C# `WithOpacity`, internal. */
  withOpacity(opacity: number): ThemeBorderSide {
    return new ThemeBorderSide(this.width, this.color.withOpacity(opacity), this.line);
  }

  /** Value equality, as the record struct's in C#. */
  equals(other: unknown): boolean {
    return sameSide(this, other);
  }
}

/** C# `ThemeBorder` (#712): a border a part of a component states, resolved where a component builds. */
export class ThemeBorder extends FourSides<ThemeBorderSide, ThemeColor> {
  static readonly $side = ThemeBorderSide;

  static readonly $zero = (): ThemeBorder => new ThemeBorder();

  /** C# `implicit operator ThemeBorder(Border)`: a literal. */
  static fromBorder(border: Border): ThemeBorder {
    if (border.cutout) {
      throw invalidArgument(
        "A look's border states no gap: the box it is laid over states Border.Cutout, and keeps it under any border a look gives it.",
        'border',
      );
    }
    const side = (from: BorderSide) => ThemeBorderSide.fromBorderSide(from);
    return Object.assign(
      new ThemeBorder(side(border.start), side(border.top), side(border.end), side(border.bottom)),
      { align: border.align, overlay: border.overlay },
    );
  }

  /** C# `Resolve(theme, variant)`: each side resolved, where it sits as stated. */
  resolve(theme: AppTheme, variant: VariantValue = 'primary'): Border {
    return this.mapped(Border, (side) => side.resolve(theme, variant));
  }

  /** C# `WithWidth(width)`: every side that has a width at this one. */
  withWidth(width: number): ThemeBorder {
    return this.mapped(ThemeBorder, (side) => side.withWidth(width));
  }

  /** C# `WithOpacity`, internal: how a disabled part with no look of its own is dimmed. */
  withOpacity(opacity: number): ThemeBorder {
    return this.mapped(ThemeBorder, (side) => side.withOpacity(opacity));
  }
}

/** A list of part shadows resolved (C# `ThemeShadow.Resolve`): a shadow whose colour is none left out, the order kept,
 * undefined for no list. */
const resolvedShadows = (
  shadows: readonly ThemeShadow[] | null,
  theme: AppTheme,
  variant: VariantValue,
): ShadowSpec[] | undefined =>
  shadows?.flatMap((shadow) => shadow.resolve(theme, variant) ?? []);

/** C# `PartDiff`: what a state, or the disabled condition, lays over a part's look. */
export class PartDiff {
  background: ThemeBrush | null = null;
  foreground: ThemeColor | null = null;
  border: ThemeBorder | null = null;
  elevation: number | null = null;
  opacity: number | null = null;
  shadows: readonly ThemeShadow[] | null = null;
  cornerRadius: CornerRadii | null = null;
  shape: ShapeScaleValue | null = null;
  width: number | null = null;
  height: number | null = null;
  role: TypeRoleValue | null = null;
  type: TypeStyleValue | null = null;
  transition: TransitionSpec | null = null;

  constructor(config?: Partial<PartDiff>) {
    if (config) Object.assign(this, config);
  }

  /** C# `PartDiff.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: PartDiff | null | undefined, over: PartDiff | null | undefined): PartDiff | null {
    return mergeSlot(under, over);
  }

  /** What `mergeSlot` adds to a member-by-member merge: corners the step (`nearerCorners`). */
  static afterMerge(merged: object, under: object, over: object): void {
    const above = over as PartDiff;
    (merged as PartDiff).type = above.type ?? (above.role == null ? ((under as PartDiff).type ?? null) : null);
    (merged as PartDiff).cornerRadius = nearerCorners(under as PartDiff, over as PartDiff);
    (merged as PartDiff).transition = mergedMotion((under as PartDiff).transition, above.transition);
  }

  /** C# `Resolve(theme, variant)`: the diff the realizers draw, each colour read from the theme. */
  resolve(theme: AppTheme, variant: VariantValue = 'primary'): object {
    return new (styled().StyleDiff)({
      background: this.background?.resolve(theme, variant) ?? undefined,
      foreground: this.foreground?.resolve(theme, variant) ?? undefined,
      border: this.border?.resolve(theme, variant) ?? undefined,
      elevation: this.elevation ?? undefined,
      opacity: this.opacity ?? undefined,
      shadows: resolvedShadows(this.shadows, theme, variant),
      cornerRadius: this.cornerRadius ?? (this.shape !== null ? new CornerRadii(theme.shape(this.shape)) : undefined),
      width: this.width ?? undefined,
      height: this.height ?? undefined,
      type: this.type ?? (this.role !== null ? theme.type(this.role) : undefined),
      transition: this.transition ?? undefined,
    });
  }
}

/** The members of a style diff that make it say something: C# `StyleDiff.IsEmpty` negated. */
const sayingSomething = (diff: Record<string, unknown>): boolean =>
  [
    'background',
    'foreground',
    'border',
    'elevation',
    'opacity',
    'backdropBlur',
    'transform',
    'shadows',
    'cornerRadius',
    'width',
    'height',
    'type',
    'transition',
  ].some(key => diff[key] != null);

/** Whether a box's border makes way for the child that sits on it, which is the box's to state (#3011). */
const gapOf = (border: Border | undefined): boolean => border?.cutout ?? false;

/** `border`, one just resolved, with the gap its box states. */
const withGap = (border: Border, cutout: boolean): Border => Object.assign(border, { cutout });

const mergedMotion = (under: unknown, over: unknown): TransitionSpec | null =>
  TransitionSpec.merge(under as TransitionSpec | null, over as TransitionSpec | null);

/**
 * C# `PartStyle.Applied`: the state's diff resolved, or the box's own where the look states none or states nothing. A border
 * it draws keeps the gap the box states in that state, or else the one it states at rest (#3011). The motion into the state
 * is laid over the box's own by channel, and a look that states nothing but a motion keeps what the box's state changes.
 */
function stateOver(diff: PartDiff | null, own: unknown, atRest: Border | undefined, theme: AppTheme, variant: VariantValue): unknown {
  if (diff === null) return own;
  const resolved = diff.resolve(theme, variant) as Record<string, unknown>;
  if (!sayingSomething(resolved)) return own;
  const line = resolved.border as Border | undefined;
  if (line !== undefined && gapOf((own as { border?: Border | null } | null | undefined)?.border ?? atRest)) resolved.border = withGap(line, true);
  if (own == null) return resolved;
  const mine = own as Record<string, unknown>;
  const transition = mergedMotion(mine.transition, resolved.transition) ?? undefined;
  const changes = sayingSomething({ ...resolved, transition: null });
  return new (styled().StyleDiff)({ ...(changes ? resolved : mine), transition });
}

/** C# `PartStyle`: the whole look of one part of a component, at rest and in each state. */
export class PartStyle implements Settled {
  padding: EdgeInsets | null = null;
  background: ThemeBrush | null = null;
  foreground: ThemeColor | null = null;
  border: ThemeBorder | null = null;
  cornerRadius: CornerRadii | null = null;
  shape: ShapeScaleValue | null = null;
  width: SizeValue | null = null;
  height: SizeValue | null = null;
  elevation: number | null = null;
  opacity: number | null = null;
  shadows: readonly ThemeShadow[] | null = null;
  role: TypeRoleValue | null = null;
  type: TypeStyleValue | null = null;
  iconSize: number | null = null;
  transition: TransitionSpec | null = null;
  hover: PartDiff | null = null;
  focus: PartDiff | null = null;
  pressed: PartDiff | null = null;
  disabled: PartDiff | null = null;
  /** What a populated control changes (C# `PartStyle.Populated`, #3010). */
  populated: PartDiff | null = null;
  /** The colour of the caret of an entry inside the part (C# `PartStyle.Caret`). */
  caret: ThemeColor | null = null;

  constructor(
    config?: Partial<Omit<PartStyle, 'width' | 'height'>> & {
      width?: SizeValue | number | null;
      height?: SizeValue | number | null;
    },
  ) {
    initialize(this, config);
  }

  /** A size arrives as a number where C# converted one (`[ConversionPassesThrough]`), and the twin makes it the size C#
   * made (#2418); a side the look does not state stays null, where a box's is the hug. */
  $settle(): void {
    if (this.width != null) this.width = SizeValue.from(this.width);
    if (this.height != null) this.height = SizeValue.from(this.height);
  }

  /** C# `StatesNothing`: whether the look states no member at all. */
  statesNothing(): boolean {
    return Object.values(this).every(value => value === null || value === undefined);
  }

  /** C# `PartStyle.Merge`: `over`'s members laid over `under`'s, each diff merged in turn, a type riding its role. */
  static merge(under: PartStyle | null | undefined, over: PartStyle | null | undefined): PartStyle | null {
    return mergeSlot(under, over);
  }

  /** What `mergeSlot` adds to a member-by-member merge: a style rides the role it was written for, and corners the step. */
  static afterMerge(merged: object, under: object, over: object): void {
    const above = over as PartStyle;
    (merged as PartStyle).type = above.type ?? (above.role == null ? ((under as PartStyle).type ?? null) : null);
    (merged as PartStyle).cornerRadius = nearerCorners(under as PartStyle, above);
    (merged as PartStyle).transition = mergedMotion((under as PartStyle).transition, above.transition);
  }

  /** C# `Dimmed`: what a disabled control shows of its populated look. */
  private dimmed(populated: PartDiff | null, theme: AppTheme): PartDiff | null {
    if (populated === null) return null;
    const stated = this.disabled;
    if (stated !== null) {
      const cornersOf = (diff: PartDiff) => diff.cornerRadius !== null || diff.shape !== null;
      const typeOf = (diff: PartDiff) => diff.role !== null || diff.type !== null;
      const { cornerRadius, shape } = cornersOf(populated) && cornersOf(stated) ? stated : populated;
      const { role, type } = typeOf(populated) && typeOf(stated) ? stated : populated;
      return new PartDiff({
        ...populated,
        background: populated.background === null ? null : (stated.background ?? populated.background),
        foreground: populated.foreground === null ? null : (stated.foreground ?? populated.foreground),
        border: populated.border === null ? null : (stated.border ?? populated.border),
        elevation: populated.elevation === null ? null : (stated.elevation ?? populated.elevation),
        opacity: populated.opacity === null ? null : (stated.opacity ?? populated.opacity),
        shadows: populated.shadows === null ? null : (stated.shadows ?? populated.shadows),
        cornerRadius,
        shape,
        width: populated.width === null ? null : (stated.width ?? populated.width),
        height: populated.height === null ? null : (stated.height ?? populated.height),
        role,
        type,
        transition: populated.transition === null ? null : mergedMotion(populated.transition, stated.transition),
      });
    }
    const dim = theme.disabledOpacity;
    return new PartDiff({
      ...populated,
      background: populated.background?.withOpacity(dim) ?? null,
      foreground: populated.foreground?.withOpacity(dim) ?? null,
      border: populated.border?.withOpacity(dim) ?? null,
    });
  }

  /** C# `WithOutlineWidth(width)`: the look with its border, and each state's, drawn that wide. */
  withOutlineWidth(width: number): PartStyle {
    new BorderSide(width);
    return Object.assign(new PartStyle(), this, {
      border: this.border?.withWidth(width) ?? null,
      hover: widened(this.hover, width),
      focus: widened(this.focus, width),
      pressed: widened(this.pressed, width),
      populated: widened(this.populated, width),
      disabled: widened(this.disabled, width),
    });
  }

  /** C# `ApplyTo`: the box with the look laid over it; a member the look leaves null keeps the box's. */
  applyTo(box: Partial<BoxStyle>, theme: AppTheme, variant: VariantValue = 'primary', disabled = false): BoxStyle {
    let { background, foreground, border, elevation, opacity, shadows, cornerRadius, shape, width, height, role, type } = this;
    let transition = this.transition as TransitionSpec | null;
    if (disabled) {
      const dimmed = this.disabled;
      if (dimmed !== null) {
        background = dimmed.background ?? background;
        foreground = dimmed.foreground ?? foreground;
        border = dimmed.border ?? border;
        elevation = dimmed.elevation ?? elevation;
        opacity = dimmed.opacity ?? opacity;
        shadows = dimmed.shadows ?? shadows;
        // The condition's corners, of its own or a step, replace the look's, whichever way the look states them.
        if (dimmed.cornerRadius !== null || dimmed.shape !== null) ({ cornerRadius, shape } = dimmed);
        if (dimmed.width !== null) width = SizeValue.fixed(dimmed.width);
        if (dimmed.height !== null) height = SizeValue.fixed(dimmed.height);
        // A style rides the role it was written for, as `merge` has it.
        if (dimmed.role !== null || dimmed.type !== null) [role, type] = [dimmed.role ?? role, dimmed.type];
        transition = mergedMotion(transition, dimmed.transition);
      } else {
        const dim = theme.disabledOpacity;
        background = background?.withOpacity(dim) ?? null;
        foreground = foreground?.withOpacity(dim) ?? null;
        border = border?.withOpacity(dim) ?? null;
      }
    }

    const corners = cornerRadius ?? (shape !== null ? new CornerRadii(theme.shape(shape)) : (box.cornerRadius as CornerRadii));
    const content =
      role === null && type === null && this.iconSize === null && this.caret === null
        ? (box.content as ContentStyleValue | null | undefined)
        : ContentStyle.merge(box.content as ContentStyleValue | null | undefined, new ContentStyle({
            role,
            type,
            iconSize: this.iconSize,
            caret: this.caret?.resolve(theme, variant),
          }));
    const state = (diff: PartDiff | null, own: unknown): unknown => stateOver(diff, own, box.border, theme, variant);
    return new (styled().BoxStyle)({
      ...box,
      padding: this.padding ?? box.padding,
      background: background !== null ? background.resolve(theme, variant) : box.background,
      foreground: foreground !== null ? foreground.resolve(theme, variant) : box.foreground,
      // The gap for a child that sits on the border is the box's anatomy (#3011), and a look only draws the line.
      border: border !== null ? withGap(border.resolve(theme, variant), gapOf(box.border)) : (box.border ?? new Border()),
      cornerRadius: corners,
      width: width ?? box.width,
      height: height ?? box.height,
      elevation: elevation ?? box.elevation,
      opacity: opacity ?? box.opacity,
      shadows: resolvedShadows(shadows, theme, variant) ?? box.shadows,
      content,
      transition: mergedMotion(box.transition, transition),
      hover: state(disabled ? null : this.hover, box.hover),
      focus: state(disabled ? null : this.focus, box.focus),
      pressed: state(disabled ? null : this.pressed, box.pressed),
      // A disabled control keeps what being populated changes, drawn in the disabled colours (C# `Dimmed`, #3010).
      populated: state(disabled ? this.dimmed(this.populated, theme) : this.populated, box.populated),
    });
  }
}

const widened = (diff: PartDiff | null, width: number): PartDiff | null =>
  diff?.border ? Object.assign(new PartDiff(), diff, { border: diff.border.withWidth(width) }) : diff;

/** C# `VariantStyles`: a part look per variant and one laid under them all. */
export class VariantStyles {
  all: PartStyle | null = null;
  primary: PartStyle | null = null;
  secondary: PartStyle | null = null;
  destructive: PartStyle | null = null;
  outline: PartStyle | null = null;
  ghost: PartStyle | null = null;
  link: PartStyle | null = null;
  success: PartStyle | null = null;
  warning: PartStyle | null = null;
  info: PartStyle | null = null;
  tertiary: PartStyle | null = null;

  constructor(config?: Partial<VariantStyles>) {
    if (config) Object.assign(this, config);
  }

  /** C# `Of(variant)`: the variant's own member laid over `all`, never null. */
  of(variant: VariantValue): PartStyle {
    return PartStyle.merge(this.all, (this as unknown as Record<string, PartStyle | null>)[variant]) ?? new PartStyle();
  }

  /**
   * C# `VariantStyles.LookOf`: one variant read through two tables, `over` the nearer, as `merge(under, over).of(variant)`
   * reads it and with no other variant's member merged on the way.
   */
  static lookOf(
    under: VariantStyles | null | undefined,
    over: VariantStyles | null | undefined,
    variant: VariantValue,
  ): PartStyle {
    const near = over?.of(variant) ?? null;
    return !under || under === over ? (near ?? new PartStyle()) : PartStyle.merge(under.of(variant), near)!;
  }

  /** C# `Every(look)`: a table with the look in every variant's member. */
  static every(look: PartStyle): VariantStyles {
    return new VariantStyles({
      primary: look,
      secondary: look,
      destructive: look,
      outline: look,
      ghost: look,
      link: look,
      success: look,
      warning: look,
      info: look,
      tertiary: look,
    });
  }

  /** C# `VariantStyles.Merge` (`mergeSlot`, then `afterMerge`): the nearest layer wins whole. */
  static merge(under: VariantStyles | null | undefined, over: VariantStyles | null | undefined): VariantStyles | null {
    return mergeSlot(under, over);
  }

  /**
   * What `mergeSlot` adds to a member-by-member merge, as C# `VariantStyles.Merge` has it: a variant is read from the layer
   * over's own member, then its `all`, then the layer under's own member, then its `all`. Each variant's merged member is the
   * layer under's, laid under by the layer over's `all`, then the layer over's own; `all` stays `all` over `all`.
   */
  static readonly afterMerge = nearestWins;
}

/** C# `IconButtonStyles`: a part look per kind of icon button and one laid under them all (#2997). */
export class IconButtonStyles {
  all: PartStyle | null = null;
  standard: PartStyle | null = null;
  tonal: PartStyle | null = null;
  filled: PartStyle | null = null;
  outline: PartStyle | null = null;

  constructor(config?: Partial<IconButtonStyles>) {
    if (config) Object.assign(this, config);
  }

  /** C# `Of(kind)`: the kind's own member laid over `all`, never null; a value that is no kind is refused. */
  of(kind: IconButtonKindValue): PartStyle {
    switch (kind) {
      case 'standard':
      case 'tonal':
      case 'filled':
      case 'outline':
        return PartStyle.merge(this.all, this[kind]) ?? new PartStyle();
      default:
        throw noKind(kind);
    }
  }

  /** C# `Every(look)`: a table with the look in every kind's member. */
  static every(look: PartStyle): IconButtonStyles {
    return new IconButtonStyles({ standard: look, tonal: look, filled: look, outline: look });
  }

  /** C# `IconButtonStyles.Merge` (`mergeSlot`, then `afterMerge`): the nearest layer wins whole. */
  static merge(
    under: IconButtonStyles | null | undefined,
    over: IconButtonStyles | null | undefined,
  ): IconButtonStyles | null {
    return mergeSlot(under, over);
  }

  static readonly afterMerge = nearestWins;
}

/** C# `ChipStyles`: a part look per kind of chip and one laid under them all (#2997). */
export class ChipStyles {
  all: PartStyle | null = null;
  filter: PartStyle | null = null;
  input: PartStyle | null = null;
  tag: PartStyle | null = null;

  constructor(config?: Partial<ChipStyles>) {
    if (config) Object.assign(this, config);
  }

  /** C# `Of(kind)`: the kind's own member laid over `all`, never null; a value that is no kind is refused. */
  of(kind: ChipKindValue): PartStyle {
    switch (kind) {
      case 'filter':
      case 'input':
      case 'tag':
        return PartStyle.merge(this.all, this[kind]) ?? new PartStyle();
      default:
        throw noKind(kind);
    }
  }

  /** C# `Every(look)`: a table with the look in every kind's member. */
  static every(look: PartStyle): ChipStyles {
    return new ChipStyles({ filter: look, input: look, tag: look });
  }

  /** C# `ChipStyles.Merge` (`mergeSlot`, then `afterMerge`): the nearest layer wins whole. */
  static merge(under: ChipStyles | null | undefined, over: ChipStyles | null | undefined): ChipStyles | null {
    return mergeSlot(under, over);
  }

  static readonly afterMerge = nearestWins;
}

const noKind = (kind: string): Error => refusedValue('kind', kind, 'A kind this table has no member for.', String);

/** A table's members after a merge, as C# `VariantStyles.Merge` and `SizeStyles.Merge` lay them: each is the layer
 * under's, laid under by the layer over's `all`, then the layer over's own. */
function nearestWins(merged: object, under: object, over: object): void {
  const table = merged as unknown as Record<string, PartStyle | null>;
  const beneath = under as unknown as Record<string, PartStyle | null>;
  const above = over as unknown as Record<string, PartStyle | null>;
  for (const member of Object.keys(table).filter(key => key !== 'all')) {
    const lower = beneath[member] ?? null;
    table[member] = PartStyle.merge(lower === null ? null : PartStyle.merge(lower, above.all), above[member] ?? null);
  }
}
slotClasses.add(PartDiff);
slotClasses.add(PartStyle);
slotClasses.add(VariantStyles);
slotClasses.add(SizeStyles);
slotClasses.add(IconButtonStyles);
slotClasses.add(ChipStyles);

/** The IconButton's slot (C# `IconButtonTheme`): its ladder and the look of each kind, at rest, off and on (#2997). */
export class IconButtonTheme {
  controls: ControlsTheme | null = null;
  container: IconButtonStyles | null = null;
  unselected: IconButtonStyles | null = null;
  selected: IconButtonStyles | null = null;

  constructor(config?: Partial<IconButtonTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `IconButtonTheme.Default`, the generated design system's copy of the C# value. */
  static get default(): IconButtonTheme {
    if (defaultIconButtonTheme === null) {
      throw new Error("IconButtonTheme.default was read before the design system defined it: import './design-system.generated'.");
    }
    return defaultIconButtonTheme;
  }

  /** The generated design system hands the twin of C# `IconButtonTheme.Default` over, once. */
  static defineDefault(theme: IconButtonTheme): void {
    defaultIconButtonTheme = theme;
  }

  /** C# `IconButtonTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: IconButtonTheme | null | undefined, over: IconButtonTheme | null | undefined): IconButtonTheme | null {
    return mergeSlot(under, over);
  }
}

let defaultIconButtonTheme: IconButtonTheme | null = null;

/** C# `FieldParts`: a field's parts, each a look (#815). */
export class FieldParts {
  container: PartStyle | null = null;
  indicator: PartStyle | null = null;
  label: PartStyle | null = null;
  input: PartStyle | null = null;
  placeholder: PartStyle | null = null;
  prefix: PartStyle | null = null;
  suffix: PartStyle | null = null;
  leading: PartStyle | null = null;
  trailing: PartStyle | null = null;
  supporting: PartStyle | null = null;
  counter: PartStyle | null = null;

  constructor(config?: Partial<FieldParts>) {
    if (config) Object.assign(this, config);
  }

  /** C# `FieldParts.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: FieldParts | null | undefined, over: FieldParts | null | undefined): FieldParts | null {
    return mergeSlot(under, over);
  }
}
slotClasses.add(FieldParts);

/** The fields' slot (C# `InputTheme`): what every `Field` draws, around a text input, a search field or a picker (#815). */
export class InputTheme {
  controls: ControlsTheme | null = null;
  labelPlacement: LabelPlacementValue | null = null;
  labelAlwaysRaised: boolean | null = null;
  rest: FieldParts | null = null;
  error: FieldParts | null = null;
  readOnly: FieldParts | null = null;
  search: InputTheme | null = null;
  picker: InputTheme | null = null;
  upload: InputTheme | null = null;
  gap: number | null = null;
  iconInset: number | null = null;
  labelGap: number | null = null;
  supportingGap: number | null = null;
  cutoutPadding: number | null = null;
  unlabelledPadding: EdgeInsets | null = null;
  multilinePadding: EdgeInsets | null = null;
  multilineAlign: CrossAlignValue | null = null;
  panelElevation: number | null = null;
  panelBorderColor: ColorToken | null = null;
  panelRowHeight: number | null = null;

  constructor(config?: Partial<InputTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `InputTheme.Default`, the generated design system's copy of the C# value. */
  static get default(): InputTheme {
    if (defaultInputTheme === null) {
      throw new Error("InputTheme.default was read before the design system defined it: import './design-system.generated'.");
    }
    return defaultInputTheme;
  }

  /** The generated design system hands the twin of C# `InputTheme.Default` over, once. */
  static defineDefault(theme: InputTheme): void {
    defaultInputTheme = theme;
  }

  /** C# `InputTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: InputTheme | null | undefined, over: InputTheme | null | undefined): InputTheme | null {
    return mergeSlot(under, over);
  }
}
slotClasses.add(InputTheme);

let defaultInputTheme: InputTheme | null = null;

/** C# `CheckboxParts`: the parts of a checkbox (#2998). */
export class CheckboxParts {
  box: PartStyle | null = null;
  mark: PartStyle | null = null;
  label: PartStyle | null = null;
  stateLayer: PartStyle | null = null;

  constructor(config?: Partial<CheckboxParts>) {
    if (config) Object.assign(this, config);
  }

  /** C# `CheckboxParts.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: CheckboxParts | null | undefined, over: CheckboxParts | null | undefined): CheckboxParts | null {
    return mergeSlot(under, over);
  }
}
slotClasses.add(CheckboxParts);

/** C# `CheckboxTheme`: a set of parts at rest and one per condition. */
export class CheckboxTheme {
  rest: CheckboxParts | null = null;
  compact: CheckboxParts | null = null;
  selected: CheckboxParts | null = null;
  mixed: CheckboxParts | null = null;
  error: CheckboxParts | null = null;
  selectedError: CheckboxParts | null = null;
  gap: number | null = null;

  constructor(config?: Partial<CheckboxTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `CheckboxTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: CheckboxTheme | null | undefined, over: CheckboxTheme | null | undefined): CheckboxTheme | null {
    return mergeSlot(under, over);
  }
}
slotClasses.add(CheckboxTheme);

/** C# `RadioParts`: the parts of a radio group. */
export class RadioParts {
  ring: PartStyle | null = null;
  dot: PartStyle | null = null;
  label: PartStyle | null = null;
  stateLayer: PartStyle | null = null;
  title: PartStyle | null = null;

  constructor(config?: Partial<RadioParts>) {
    if (config) Object.assign(this, config);
  }

  /** C# `RadioParts.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: RadioParts | null | undefined, over: RadioParts | null | undefined): RadioParts | null {
    return mergeSlot(under, over);
  }
}
slotClasses.add(RadioParts);

/** C# `RadioTheme`: a set of parts at rest and one per condition. */
export class RadioTheme {
  rest: RadioParts | null = null;
  compact: RadioParts | null = null;
  selected: RadioParts | null = null;
  gap: number | null = null;
  rowHeight: number | null = null;
  optionGap: number | null = null;

  constructor(config?: Partial<RadioTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `RadioTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: RadioTheme | null | undefined, over: RadioTheme | null | undefined): RadioTheme | null {
    return mergeSlot(under, over);
  }
}
slotClasses.add(RadioTheme);

/** C# `SwitchParts`: the parts of a switch. */
export class SwitchParts {
  track: PartStyle | null = null;
  handle: PartStyle | null = null;
  stateLayer: PartStyle | null = null;

  constructor(config?: Partial<SwitchParts>) {
    if (config) Object.assign(this, config);
  }

  /** C# `SwitchParts.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: SwitchParts | null | undefined, over: SwitchParts | null | undefined): SwitchParts | null {
    return mergeSlot(under, over);
  }
}
slotClasses.add(SwitchParts);

/** C# `SwitchTheme`: a set of parts at rest and one per condition. */
export class SwitchTheme {
  rest: SwitchParts | null = null;
  compact: SwitchParts | null = null;
  selected: SwitchParts | null = null;

  constructor(config?: Partial<SwitchTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `SwitchTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: SwitchTheme | null | undefined, over: SwitchTheme | null | undefined): SwitchTheme | null {
    return mergeSlot(under, over);
  }
}
slotClasses.add(SwitchTheme);

/** C# `SliderTheme`: the parts of a slider. */
export class SliderTheme {
  container: PartStyle | null = null;
  activeTrack: PartStyle | null = null;
  inactiveTrack: PartStyle | null = null;
  handle: PartStyle | null = null;
  stop: PartStyle | null = null;
  handleGap: number | null = null;
  minWidth: number | null = null;

  constructor(config?: Partial<SliderTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `SliderTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: SliderTheme | null | undefined, over: SliderTheme | null | undefined): SliderTheme | null {
    return mergeSlot(under, over);
  }
}
slotClasses.add(SliderTheme);

/** The selection controls' slot (C# `SelectionControlsTheme`): each control's parts (#2998). */
export class SelectionControlsTheme {
  checkbox: CheckboxTheme | null = null;
  radio: RadioTheme | null = null;
  switch: SwitchTheme | null = null;
  slider: SliderTheme | null = null;

  constructor(config?: Partial<SelectionControlsTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `SelectionControlsTheme.Default`, the generated design system's copy of the C# value. */
  static get default(): SelectionControlsTheme {
    if (defaultSelectionControlsTheme === null) {
      throw new Error("SelectionControlsTheme.default was read before the design system defined it: import './design-system.generated'.");
    }
    return defaultSelectionControlsTheme;
  }

  /** The generated design system hands the twin of C# `SelectionControlsTheme.Default` over, once. */
  static defineDefault(theme: SelectionControlsTheme): void {
    defaultSelectionControlsTheme = theme;
  }

  /** C# `SelectionControlsTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: SelectionControlsTheme | null | undefined, over: SelectionControlsTheme | null | undefined): SelectionControlsTheme | null {
    return mergeSlot(under, over);
  }
}
slotClasses.add(SelectionControlsTheme);

let defaultSelectionControlsTheme: SelectionControlsTheme | null = null;

/** C# `StepperParts`: the parts of a stepper, each a part look. */
export class StepperParts {
  container: PartStyle | null = null;
  button: PartStyle | null = null;
  value: PartStyle | null = null;

  constructor(config?: Partial<StepperParts>) {
    if (config) Object.assign(this, config);
  }

  /** C# `StepperParts.Merge`: `over`'s parts laid over `under`'s (`mergeSlot`). */
  static merge(under: StepperParts | null | undefined, over: StepperParts | null | undefined): StepperParts | null {
    return mergeSlot(under, over);
  }
}
slotClasses.add(StepperParts);

/** The segmented controls' slot: SegmentedControl and Stepper (E6b, #1242; #814). */
export class SegmentedTheme {
  controls: ControlsTheme | null = null;
  overflow: SegmentedOverflowValue | null = null;
  track: PartStyle | null = null;
  segment: PartStyle | null = null;
  selected: PartStyle | null = null;
  first: PartStyle | null = null;
  last: PartStyle | null = null;
  only: PartStyle | null = null;
  gap: number | null = null;
  runGap: number | null = null;
  selectedGlyph: IconGlyph | null = null;
  selectedMark: PartStyle | null = null;
  stepper: StepperParts | null = null;

  constructor(config?: Partial<SegmentedTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `SegmentedTheme.Default`, the generated design system's copy of the C# value. */
  static get default(): SegmentedTheme {
    if (defaultSegmentedTheme === null) {
      throw new Error("SegmentedTheme.default was read before the design system defined it: import './design-system.generated'.");
    }
    return defaultSegmentedTheme;
  }

  /** The generated design system hands the twin of C# `SegmentedTheme.Default` over, once. */
  static defineDefault(theme: SegmentedTheme): void {
    defaultSegmentedTheme = theme;
  }

  /** C# `SegmentedTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: SegmentedTheme | null | undefined, over: SegmentedTheme | null | undefined): SegmentedTheme | null {
    return mergeSlot(under, over);
  }
}
let defaultSegmentedTheme: SegmentedTheme | null = null;

/** The Chip's slot (C# `ChipTheme`): the look of each kind, at rest and selected, and of what it holds (#2997). */
export class ChipTheme {
  gap: number | null = null;
  container: ChipStyles | null = null;
  compactContainer: ChipStyles | null = null;
  selected: ChipStyles | null = null;
  withLeading: ChipStyles | null = null;
  withRemove: ChipStyles | null = null;
  icon: ChipStyles | null = null;
  selectedIcon: ChipStyles | null = null;
  remove: PartStyle | null = null;

  constructor(config?: Partial<ChipTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `ChipTheme.Default`, the generated design system's copy of the C# value. */
  static get default(): ChipTheme {
    if (defaultChipTheme === null) {
      throw new Error("ChipTheme.default was read before the design system defined it: import './design-system.generated'.");
    }
    return defaultChipTheme;
  }

  /** The generated design system hands the twin of C# `ChipTheme.Default` over, once. */
  static defineDefault(theme: ChipTheme): void {
    defaultChipTheme = theme;
  }

  /** C# `ChipTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: ChipTheme | null | undefined, over: ChipTheme | null | undefined): ChipTheme | null {
    return mergeSlot(under, over);
  }
}

let defaultChipTheme: ChipTheme | null = null;

/** The modal surfaces' slot: Dialog, BottomSheet and Drawer (E6c, #1243). */
export class ModalTheme {
  dialogMaxWidth: number | null = null;
  dialogShape: ShapeScaleValue | null = null;
  dialogElevation: number | null = null;
  dialogPadding: EdgeInsets | null = null;
  dialogGap: number | null = null;
  dialogTextGap: number | null = null;
  dialogActionGap: number | null = null;
  dialogGutter: number | null = null;
  bottomSheetShape: ShapeScaleValue | null = null;
  bottomSheetElevation: number | null = null;
  bottomSheetPadding: EdgeInsets | null = null;
  bottomSheetGap: number | null = null;
  handleWidth: number | null = null;
  handleHeight: number | null = null;
  handleColor: ColorToken | null = null;
  drawerElevation: number | null = null;
  drawerPadding: EdgeInsets | null = null;

  constructor(config?: Partial<ModalTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `ModalTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: ModalTheme | null | undefined, over: ModalTheme | null | undefined): ModalTheme | null {
    return mergeSlot(under, over);
  }
}

/** The menus' slot: Popover, Menu and Tooltip (E6c, #1243). */
export class MenuTheme {
  panelShape: ShapeScaleValue | null = null;
  panelBorderWidth: number | null = null;
  panelElevation: number | null = null;
  popoverPadding: EdgeInsets | null = null;
  menuMinWidth: number | null = null;
  menuPadding: EdgeInsets | null = null;
  itemPadding: EdgeInsets | null = null;
  itemGap: number | null = null;
  tooltipShape: ShapeScaleValue | null = null;
  tooltipPadding: EdgeInsets | null = null;
  tooltipFill: ColorToken | null = null;
  tooltipText: ColorToken | null = null;

  constructor(config?: Partial<MenuTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `MenuTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: MenuTheme | null | undefined, over: MenuTheme | null | undefined): MenuTheme | null {
    return mergeSlot(under, over);
  }
}

/** The notices' slot: Toast, Banner and CookieConsent (E6c, #1243). */
export class NoticeTheme {
  toastFill: ColorToken | null = null;
  toastText: ColorToken | null = null;
  toastShape: ShapeScaleValue | null = null;
  toastElevation: number | null = null;
  toastPadding: EdgeInsets | null = null;
  toastMaxWidth: number | null = null;
  toastDot: number | null = null;
  toastGap: number | null = null;
  toastMargin: EdgeInsets | null = null;
  bannerShape: ShapeScaleValue | null = null;
  bannerPadding: EdgeInsets | null = null;
  bannerIconGap: number | null = null;
  bannerGap: number | null = null;
  bannerTextSize: number | null = null;
  bannerLineHeight: number | null = null;
  bannerTitleWeight: FontWeightValue | null = null;
  bannerBodyWeight: FontWeightValue | null = null;
  consentShape: ShapeScaleValue | null = null;
  consentElevation: number | null = null;
  consentBorderWidth: number | null = null;
  consentPadding: EdgeInsets | null = null;

  constructor(config?: Partial<NoticeTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `NoticeTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: NoticeTheme | null | undefined, over: NoticeTheme | null | undefined): NoticeTheme | null {
    return mergeSlot(under, over);
  }
}

/** The Card's slot (E6c, #1243). */
export class CardTheme {
  shape: ShapeScaleValue | null = null;
  borderWidth: number | null = null;
  elevation: number | null = null;
  filledColor: ColorToken | null = null;
  elevatedBorderColor: ColorToken | null = null;

  constructor(config?: Partial<CardTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `CardTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: CardTheme | null | undefined, over: CardTheme | null | undefined): CardTheme | null {
    return mergeSlot(under, over);
  }
}

/** C# `ProgressParts`: the parts of a progress bar at one size (#2999). */
export class ProgressParts {
  track: PartStyle | null = null;
  indicator: PartStyle | null = null;
  stop: PartStyle | null = null;

  constructor(config?: Partial<ProgressParts>) {
    if (config) Object.assign(this, config);
  }

  /** C# `ProgressParts.Merge`: `over`'s parts laid over `under`'s (`mergeSlot`). */
  static merge(under: ProgressParts | null | undefined, over: ProgressParts | null | undefined): ProgressParts | null {
    return mergeSlot(under, over);
  }

  /** C# `ProgressParts.Layered`: what lies beneath, then what is said of every size, then what is said of this one. */
  static layered(beneath: ProgressParts | null, overEvery: ProgressParts, overOwn: ProgressParts | null): ProgressParts | null {
    return mergeSlot(beneath === null ? null : mergeSlot(beneath, overEvery), overOwn);
  }
}
slotClasses.add(ProgressParts);

/** C# `ProgressSizes`: a progress bar's parts by size (#2999). */
export class ProgressSizes {
  defaultSize: SizeVariantValue | null = null;
  small: ProgressParts | null = null;
  medium: ProgressParts | null = null;
  large: ProgressParts | null = null;
  xLarge: ProgressParts | null = null;
  xSmall: ProgressParts | null = null;

  constructor(config?: Partial<ProgressSizes>) {
    if (config) Object.assign(this, config);
  }

  /** C# `Of(size)`: what the table states for it, or null; a value that is no size is refused. */
  of(size: SizeVariantValue): ProgressParts | null {
    return sized(this, size);
  }

  /** C# `ProgressSizes.Merge`: size by size (`mergeSlot`). */
  static merge(under: ProgressSizes | null | undefined, over: ProgressSizes | null | undefined): ProgressSizes | null {
    return mergeSlot(under, over);
  }

  /** C# `ProgressSizes.Layered`: what is said of every size, under each size said over and over each size beneath. */
  static layered(
    beneath: ProgressSizes | null,
    overEvery: ProgressParts,
    over: ProgressSizes | null,
  ): ProgressSizes | null {
    if (beneath === null) return over;
    return new ProgressSizes({
      defaultSize: over?.defaultSize ?? beneath.defaultSize,
      small: ProgressParts.layered(beneath.small, overEvery, over?.small ?? null),
      medium: ProgressParts.layered(beneath.medium, overEvery, over?.medium ?? null),
      large: ProgressParts.layered(beneath.large, overEvery, over?.large ?? null),
      xLarge: ProgressParts.layered(beneath.xLarge, overEvery, over?.xLarge ?? null),
      xSmall: ProgressParts.layered(beneath.xSmall, overEvery, over?.xSmall ?? null),
    });
  }
}
slotClasses.add(ProgressSizes);

/** The progress slot: ProgressBar, PullToRefresh and Skeleton (#2999). */
export class ProgressTheme {
  track: PartStyle | null = null;
  indicator: PartStyle | null = null;
  stop: PartStyle | null = null;
  barSizes: ProgressSizes | null = null;
  trackExtent: ProgressTrackValue | null = null;
  trackGap: number | null = null;
  sweep: MotionSpec | null = null;
  refreshThreshold: number | null = null;
  refreshSurface: PartStyle | null = null;
  refreshSpinner: PartStyle | null = null;
  skeleton: PartStyle | null = null;
  skeletonLine: PartStyle | null = null;
  skeletonCircle: PartStyle | null = null;
  skeletonGlint: ThemeColor | null = null;
  shimmer: MotionSpec | null = null;

  constructor(config?: Partial<ProgressTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `ProgressTheme.Default`, the generated design system's copy of the C# value. */
  static get default(): ProgressTheme {
    if (defaultProgressTheme === null) {
      throw new Error("ProgressTheme.default was read before the design system defined it: import './design-system.generated'.");
    }
    return defaultProgressTheme;
  }

  /** The generated design system hands the twin of C# `ProgressTheme.Default` over, once. */
  static defineDefault(theme: ProgressTheme): void {
    defaultProgressTheme = theme;
  }

  /** C# `ProgressTheme.Merge` (`mergeSlot`, then `afterMerge`). */
  static merge(under: ProgressTheme | null | undefined, over: ProgressTheme | null | undefined): ProgressTheme | null {
    return mergeSlot(under, over);
  }

  /** What `over` states of a bar for every size is laid over each size `under` states (C# `ProgressTheme.Merge`). */
  static afterMerge(merged: object, under: object, over: object): void {
    const above = over as ProgressTheme;
    (merged as ProgressTheme).barSizes = ProgressSizes.layered(
      (under as ProgressTheme).barSizes,
      new ProgressParts({ track: above.track, indicator: above.indicator, stop: above.stop }),
      above.barSizes,
    );
  }
}
slotClasses.add(ProgressTheme);

let defaultProgressTheme: ProgressTheme | null = null;

/** The navigation family's slot: Tabs, BottomNavigation, NavigationRail, AppBar, Breadcrumb, Pagination and PageIndicator. */
export class NavigationTheme {
  inactiveColor: ColorToken | null = null;
  quietFill: ColorToken | null = null;
  background: ColorToken | null = null;
  tabHeight: number | null = null;
  tabLabelSize: number | null = null;
  tabLabelLineHeight: number | null = null;
  tabLabelWeight: string | null = null;
  tabSelectedLabelWeight: string | null = null;
  tabLabelTracking: number | null = null;
  indicatorThickness: number | null = null;
  indicatorInset: number | null = null;
  indicatorRadius: number | null = null;
  pillRadius: number | null = null;
  pillPressOpacity: number | null = null;
  pillLabelGap: number | null = null;
  barHeight: number | null = null;
  barIconSize: number | null = null;
  barPillWidth: number | null = null;
  barPillHeight: number | null = null;
  barLabelSize: number | null = null;
  barLabelLineHeight: number | null = null;
  barLabelWeight: string | null = null;
  barLabelTracking: number | null = null;
  railWidth: number | null = null;
  railPaddingY: number | null = null;
  railGap: number | null = null;
  railItemHeight: number | null = null;
  railIconSize: number | null = null;
  railPillWidth: number | null = null;
  railPillHeight: number | null = null;
  railSelectedLabelSize: number | null = null;
  railSelectedLabelLineHeight: number | null = null;
  railSelectedLabelWeight: string | null = null;
  railBorderWidth: number | null = null;
  railBorderColor: ColorToken | null = null;
  appBarHeight: number | null = null;
  appBarPaddingX: number | null = null;
  titleSize: number | null = null;
  titleLineHeight: number | null = null;
  titleWeight: string | null = null;
  titleColor: ColorToken | null = null;
  titleInset: number | null = null;
  titleGap: number | null = null;
  scrolledElevation: number | null = null;
  crumbGap: number | null = null;
  crumbColor: ColorToken | null = null;
  currentCrumbColor: ColorToken | null = null;
  separatorSize: number | null = null;
  separatorColor: ColorToken | null = null;
  pageCellSize: number | null = null;
  pageGap: number | null = null;
  paginationGap: number | null = null;
  pageRadius: number | null = null;
  pageColor: ColorToken | null = null;
  ellipsisColor: ColorToken | null = null;
  dotSize: number | null = null;
  currentDotWidth: number | null = null;
  dotGap: number | null = null;
  dotRadius: number | null = null;
  dotColor: ColorToken | null = null;

  constructor(config?: Partial<NavigationTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `NavigationTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: NavigationTheme | null | undefined, over: NavigationTheme | null | undefined): NavigationTheme | null {
    return mergeSlot(under, over);
  }
}

/** The list family's slot: ListItem, List, Divider, Accordion, SwipeableRow and TreeView. */
export class ListTheme {
  quietFill: ColorToken | null = null;
  itemHeight: number | null = null;
  twoLineItemHeight: number | null = null;
  threeLineItemHeight: number | null = null;
  itemPaddingX: number | null = null;
  itemPaddingY: number | null = null;
  itemGap: number | null = null;
  textGap: number | null = null;
  titleSize: number | null = null;
  titleLineHeight: number | null = null;
  titleWeight: string | null = null;
  titleColor: ColorToken | null = null;
  subtitleColor: ColorToken | null = null;
  dividerThickness: number | null = null;
  dividerColor: ColorToken | null = null;
  dividerInset: number | null = null;
  headerHeight: number | null = null;
  sectionPaddingX: number | null = null;
  sectionPaddingBottom: number | null = null;
  headerGap: number | null = null;
  chevronSize: number | null = null;
  chevronColor: ColorToken | null = null;
  swipeActionWidth: number | null = null;
  swipeActionGap: number | null = null;
  swipeIconSize: number | null = null;
  swipeSurface: ColorToken | null = null;
  treeRowHeight: number | null = null;
  treeIndent: number | null = null;
  treePaddingX: number | null = null;
  treeGap: number | null = null;
  treeRowShape: ShapeScaleValue | null = null;
  treeIconColor: ColorToken | null = null;
  treeDropColor: ColorToken | null = null;

  constructor(config?: Partial<ListTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `ListTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: ListTheme | null | undefined, over: ListTheme | null | undefined): ListTheme | null {
    return mergeSlot(under, over);
  }
}

/** The table family's slot: Table and DataTable. */
export class TableTheme {
  cellPaddingX: number | null = null;
  cellPaddingY: number | null = null;
  hoverFill: ColorToken | null = null;
  columnGap: number | null = null;
  rowMinHeight: number | null = null;
  tableHeaderColor: ColorToken | null = null;
  dataRowHeight: number | null = null;
  selectionColumnWidth: number | null = null;
  headerFill: ColorToken | null = null;
  dataHeaderColor: ColorToken | null = null;
  sortedHeaderColor: ColorToken | null = null;
  headerUppercase: boolean | null = null;
  headerIconGap: number | null = null;
  sortIconSize: number | null = null;
  borderWidth: number | null = null;
  borderColor: ColorToken | null = null;
  columnDropColor: ColorToken | null = null;
  resizeHandleColor: ColorToken | null = null;

  constructor(config?: Partial<TableTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `TableTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: TableTheme | null | undefined, over: TableTheme | null | undefined): TableTheme | null {
    return mergeSlot(under, over);
  }
}

/** The badge family's slot: Badge, Avatar and EmptyState. */
export class BadgeTheme {
  ringColor: ColorToken | null = null;
  ringWidth: number | null = null;
  dotSize: number | null = null;
  countHeight: number | null = null;
  countPaddingX: number | null = null;
  countLabelSize: number | null = null;
  countLabelLineHeight: number | null = null;
  countLabelWeight: string | null = null;
  neutralFill: ColorToken | null = null;
  neutralColor: ColorToken | null = null;
  avatarSize: SizeLadder | null = null;
  avatarLabelSize: SizeLadder | null = null;
  avatarLabelWeight: string | null = null;
  avatarGlyphSize: SizeLadder | null = null;
  avatarFill: ColorToken | null = null;
  avatarGlyphColor: ColorToken | null = null;
  offlineColor: ColorToken | null = null;
  wellSize: number | null = null;
  wellFill: ColorToken | null = null;
  wellIconSize: number | null = null;
  wellIconColor: ColorToken | null = null;
  emptyPaddingX: number | null = null;
  emptyPaddingY: number | null = null;
  wellGap: number | null = null;
  bodyGap: number | null = null;
  actionsGap: number | null = null;
  actionSpacing: number | null = null;
  emptyTitleSize: number | null = null;
  emptyTitleLineHeight: number | null = null;
  emptyTitleWeight: string | null = null;
  emptyTitleColor: ColorToken | null = null;
  emptyBodyColor: ColorToken | null = null;

  constructor(config?: Partial<BadgeTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `BadgeTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: BadgeTheme | null | undefined, over: BadgeTheme | null | undefined): BadgeTheme | null {
    return mergeSlot(under, over);
  }
}

/** The calendar family's slot: Calendar and DatePicker. */
export class CalendarTheme {
  cellSize: number | null = null;
  weekdayHeight: number | null = null;
  headerGap: number | null = null;
  gap: number | null = null;
  titleRole: TypeRoleValue | null = null;
  titleColor: ColorToken | null = null;
  weekdayRole: TypeRoleValue | null = null;
  weekdayColor: ColorToken | null = null;
  dayRole: TypeRoleValue | null = null;
  dayColor: ColorToken | null = null;
  dayHoverFill: ColorToken | null = null;
  todayRingWidth: number | null = null;
  panelFill: ColorToken | null = null;
  panelRadius: number | null = null;
  panelBorderWidth: number | null = null;
  panelBorderColor: ColorToken | null = null;
  panelElevation: number | null = null;
  panelPadding: number | null = null;
  openerIconSize: number | null = null;
  openerColor: ColorToken | null = null;

  constructor(config?: Partial<CalendarTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `CalendarTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: CalendarTheme | null | undefined, over: CalendarTheme | null | undefined): CalendarTheme | null {
    return mergeSlot(under, over);
  }
}

/** The rendered document's slot, which a Markdown's own `style` comes ahead of. */
export class MarkdownTheme {
  heading1: TypeRoleValue | null = null;
  heading2: TypeRoleValue | null = null;
  heading3: TypeRoleValue | null = null;
  heading4: TypeRoleValue | null = null;
  body: TypeRoleValue | null = null;
  blockGap: number | null = null;
  codeLineNumbers: boolean | null = null;
  codeInverse: boolean | null = null;
  headingSpace: number | null = null;
  subheadingSpace: number | null = null;
  headingColor: ColorToken | null = null;
  bodyColor: ColorToken | null = null;
  inlineCodeMaxSize: number | null = null;
  inlineCodeColor: ColorToken | null = null;
  quoteIndent: number | null = null;
  quotePaddingY: number | null = null;
  quoteRuleWidth: number | null = null;
  quoteRuleColor: ColorToken | null = null;
  listGap: number | null = null;
  markerGap: number | null = null;
  listIndent: number | null = null;
  markerColor: ColorToken | null = null;
  tableRadius: number | null = null;
  tableBorderWidth: number | null = null;
  tableBorderColor: ColorToken | null = null;
  tableHeaderFill: ColorToken | null = null;
  tableCellPaddingX: number | null = null;
  tableHeaderPaddingY: number | null = null;
  tableCellPaddingY: number | null = null;

  constructor(config?: Partial<MarkdownTheme>) {
    if (config) Object.assign(this, config);
  }

  /** C# `MarkdownTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: MarkdownTheme | null | undefined, over: MarkdownTheme | null | undefined): MarkdownTheme | null {
    return mergeSlot(under, over);
  }
}

/** A float member as the C# record holds it: a single, or null. */
const single = (value: number | null | undefined): number | null => (value == null ? null : Math.fround(value));

/** The look of an item carried in a sortable list (#1602), which a list's own `style` comes ahead of: the
 * defaults where neither sets a member are `SortPlacement`'s (`SortPlacement.look`). */
export class SortableTheme {
  liftedOpacity: number | null = null;
  copyOpacity: number | null = null;
  copyElevation: number | null = null;
  maxLean: number | null = null;

  constructor(config?: Partial<SortableTheme>) {
    if (config) Object.assign(this, config);
    // The C# record holds singles, and the controller builds one from what a list's element says
    // (FloatSeamsTests): each float member is one here too.
    this.liftedOpacity = single(this.liftedOpacity);
    this.copyOpacity = single(this.copyOpacity);
    this.maxLean = single(this.maxLean);
  }

  /** C# `SortableTheme.Merge`: `over`'s members laid over `under`'s (`mergeSlot`). */
  static merge(under: SortableTheme | null | undefined, over: SortableTheme | null | undefined): SortableTheme | null {
    return mergeSlot(under, over);
  }
}

// Records: each hashes by its members, as `equals` compares it (`ValueTwinHashTests` holds this to the C#).
hashesByValue(SizeLadder);
hashesByValue(DensityLadder);
hashesByValue(ControlsTheme);
hashesByValue(ButtonTheme);
hashesByValue(ThemeColor);
hashesByValue(ThemeBrush);
hashesByValue(ThemeShadow);
hashesByValue(ThemeBorder);
hashesByValue(ThemeBorderSide);
hashesByValue(PartDiff);
hashesByValue(PartStyle);
hashesByValue(VariantStyles);
hashesByValue(SizeStyles);
hashesByValue(IconButtonStyles);
hashesByValue(ChipStyles);
hashesByValue(IconButtonTheme);
hashesByValue(InputTheme);
hashesByValue(CheckboxParts);
hashesByValue(CheckboxTheme);
hashesByValue(RadioParts);
hashesByValue(RadioTheme);
hashesByValue(SwitchParts);
hashesByValue(SwitchTheme);
hashesByValue(SliderTheme);
hashesByValue(SelectionControlsTheme);
hashesByValue(StepperParts);
hashesByValue(SegmentedTheme);
hashesByValue(ChipTheme);
hashesByValue(ModalTheme);
hashesByValue(MenuTheme);
hashesByValue(NoticeTheme);
hashesByValue(CardTheme);
hashesByValue(ProgressTheme);
hashesByValue(NavigationTheme);
hashesByValue(ListTheme);
hashesByValue(TableTheme);
hashesByValue(BadgeTheme);
hashesByValue(CalendarTheme);
hashesByValue(MarkdownTheme);
hashesByValue(SortableTheme);

// ---- from the bridge's JSON (C# `ThemeBridge.SlotJson`) ------------------------------------------
// The bridge writes every slot by one rule: a member under its camel-cased name, a number as itself, an
// enum by its camel-cased name, a colour as a light/dark tuple, insets as `[start, top, end, bottom]`, a
// type style as the type scale writes one, a nested record as an object. A family's builder below turns
// its slot's object into its mirror with these converters, and registers itself in `slotBuilders`.

type RgbaTuple = readonly [number, number, number, number];
/** A colour on the wire (C# `ThemeBridge.Token`): its light and dark legs, its More pair after them where it differs from
 * Standard at More or at Medium (#1937), and its Medium pair last where that is not its More pair. */
export type TokenTuple =
  | readonly [RgbaTuple, RgbaTuple]
  | readonly [RgbaTuple, RgbaTuple, RgbaTuple, RgbaTuple]
  | readonly [RgbaTuple, RgbaTuple, RgbaTuple, RgbaTuple, RgbaTuple, RgbaTuple];
/** Insets on the wire: `[start, top, end, bottom]`. */
export type InsetsTuple = readonly [number, number, number, number];
/** A face file on the wire: `[assembly, resource, minWeight, maxWeight, italic]`. */
type FontFileData = readonly [string, string, number, number, boolean];
/** A family on the wire: its name where it ships no file, else its name and each of its files. */
export type FontFamilyData = string | readonly [string, ...FontFileData[]];
/**
 * A type style on the wire, a role of the scale and a slot's member alike (C# `ThemeBridge.TypeStyleJson`):
 * `[size, lineHeight, weight, tracking, scaling]`, then `mono, italic, family, fluid` when it carries any of them —
 * the tail rides only when it says something.
 */
export type TypeTuple = readonly [
  number,
  number,
  string,
  number,
  ScalingData,
  boolean?,
  boolean?,
  (FontFamilyData | null)?,
  (readonly [number, number, number])?,
];

/**
 * A type style's scaling on the wire (C# `ThemeBridge.Scaling`): `0` for the platform's own curve,
 * `[growth, ceiling]` for a linear one (`null` for no ceiling), and the list of its stops, each
 * `[scale, size, lineHeight]`, for a table.
 */
export type ScalingData = 0 | readonly [number, number | null] | readonly (readonly [number, number, number])[];

/** The scaling `data` names. */
export function typeScaling(data: ScalingData): TypeScaling {
  if (data === 0) return TypeScaling.platform;
  if (Array.isArray(data[0]))
    return TypeScaling.stops(
      (data as readonly (readonly [number, number, number])[]).map(([scale, size, lineHeight]) => new TypeStop(scale, size, lineHeight)),
    );
  const [growth, ceiling] = data as readonly [number, number | null];
  return TypeScaling.linear(growth, ceiling);
}

/**
 * The family `data` names, with its files when it ships them (C# `ThemeBridge.Family`): the family a
 * component reads after hydration is the one it read on the server, its files and its equality too.
 */
export function fontFamily(data: FontFamilyData): FontFamily {
  if (typeof data === 'string') return new FontFamily(data, []);
  const [name, ...files] = data;
  return new FontFamily(
    name,
    files.map(([assembly, resource, minWeight, maxWeight, italic]) => new FontFile(assembly, resource, minWeight, maxWeight, italic)),
  );
}

/**
 * The type style a tuple writes, its face, slant, mono flag and fluid size included. The tail is OPTIONAL on the
 * wire — a style that is proportional, upright and unnamed sends five values, which is every role of every theme
 * shipped with the SDK. Reading it is what lets a branded theme keep its face through hydration, a role's and a
 * slot's alike; without it the server rendered the brand and the client re-rendered the system font.
 */
export function typeStyle(tuple: TypeTuple): TypeStyle {
  const [size, lineHeight, weight, tracking, scaling, mono, italic, family, fluid] = tuple;
  const style = new TypeStyle(
    size,
    lineHeight,
    weight,
    tracking,
    typeScaling(scaling),
    mono ?? false,
    italic ?? false,
    family ? fontFamily(family) : undefined,
  );
  // A size that follows the window (C# ThemeBridge): the clamp rides last.
  return fluid ? Object.assign(style, { fluid: new FluidSize(fluid[0], fluid[1], fluid[2]) }) : style;
}
/** A slot record on the wire: its members by name. */
export type SlotData = Record<string, unknown>;

const color = (t: RgbaTuple): ColorValue => ({ r: t[0], g: t[1], b: t[2], a: t[3] });

/** The one reader of a colour on the wire: the theme's own colours, a slot's, a part's and the sheet's come through it. */
export function wireToken(t: TokenTuple): ColorToken {
  const [light, dark, moreLight, moreDark, mediumLight, mediumDark] = (t as readonly RgbaTuple[]).map(color);
  return new ColorToken(light, dark, moreLight, moreDark, mediumLight, mediumDark);
}

export const slotToken = (t: unknown): ColorToken | null => (t ? wireToken(t as TokenTuple) : null);

export const slotInsets = (t: unknown): EdgeInsets | null => {
  if (!t) return null;
  const [start, top, end, bottom] = t as InsetsTuple;
  return new EdgeInsets(start, top, end, bottom);
};

/** A slot's type style, read as a role of the scale is, its face, slant, mono flag and fluid size included. */
export const slotType = (t: unknown): TypeStyle | null => (t ? typeStyle(t as TypeTuple) : null);

/** A number, a flag or an enum's name crosses as itself; absent is null, as a C# member left unset. */
export const slotValue = <T>(v: unknown): T | null => (v === undefined || v === null ? null : (v as T));

export const slotSizeLadder = (data: unknown): SizeLadder | null => (data ? new SizeLadder(data as Partial<SizeLadder>) : null);

export const slotDensityLadder = (data: unknown): DensityLadder | null => {
  if (!data) return null;
  const d = data as SlotData;
  return new DensityLadder({ comfortable: slotSizeLadder(d.comfortable), compact: slotSizeLadder(d.compact) });
};

/** The control ladder the bridge wrote. */
export function controlsTheme(data: SlotData): ControlsTheme {
  return new ControlsTheme({
    defaultSize: slotValue<SizeVariantValue>(data.defaultSize),
    height: slotDensityLadder(data.height),
    paddingX: slotDensityLadder(data.paddingX),
    gap: slotSizeLadder(data.gap),
    outlineWidth: slotSizeLadder(data.outlineWidth),
    container: slotSizeStyles(data.container),
    compactContainer: slotSizeStyles(data.compactContainer),
    selected: slotSizeStyles(data.selected),
  });
}

/** The Button slot the bridge wrote. */
export function buttonTheme(data: SlotData): ButtonTheme {
  return new ButtonTheme({
    controls: data.controls ? controlsTheme(data.controls as SlotData) : null,
    minWidth: slotValue<number>(data.minWidth),
    container: slotVariantStyles(data.container),
    icon: slotVariantStyles(data.icon),
  });
}

/**
 * A colour of a part look as the bridge wrote it: a token as its legs (the More legs after them where it steps up), none
 * as `"none"`, anything else as an object, a role (`role`, and `of` for the variant it names) or a colour (`color`) at an
 * `opacity` and laid `over` another.
 */
export function slotThemeColor(data: unknown): ThemeColor | null {
  if (data === undefined || data === null) return null;
  if (data === 'none') return ThemeColor.none;
  if (Array.isArray(data)) return ThemeColor.fromColorToken(wireToken(data as unknown as TokenTuple));
  const parts = data as SlotData;
  return ThemeColor.from({
    role: slotValue<ColorRoleValue>(parts.role),
    roleVariant: slotValue<VariantValue>(parts.of),
    layer: slotThemeColor(parts.color),
    // A float the server wrote in decimals, read as the single it was (C# holds the opacity as a float).
    opacity: typeof parts.opacity === 'number' ? Math.fround(parts.opacity) : 1,
    under: slotThemeColor(parts.over),
    midpoint: slotThemeColor(parts.mid),
  });
}

const slotCorners = (t: unknown): CornerRadii | null => {
  if (!t) return null;
  const [topStart, topEnd, bottomEnd, bottomStart] = t as [number, number, number, number];
  return new CornerRadii(topStart, topEnd, bottomEnd, bottomStart);
};

/** A size as the bridge wrote it: a number of dp, `"hug"`, `"fill"` or `{ windowMinus }`. */
const slotSize = (data: unknown): SizeValue | null => {
  if (data === undefined || data === null) return null;
  if (typeof data === 'number') return SizeValue.fixed(data);
  if (data === 'hug') return SizeValue.hug;
  if (data === 'fill') return SizeValue.fill;
  return SizeValue.windowMinus((data as { windowMinus: number }).windowMinus);
};

/**
 * A part look's fill as the bridge wrote it: a solid or none as the colour it is (`slotThemeColor`), any other brush as
 * its `shape`, revived as its kind's twin, with its `colors` and its `opacity`.
 */
export function slotThemeBrush(data: unknown): ThemeBrush | null {
  if (data === undefined || data === null) return null;
  if (typeof data === 'object' && !Array.isArray(data) && 'shape' in data) {
    const parts = data as SlotData;
    return new ThemeBrush(
      hydrate(parts.shape, styled().Brush) as Brush,
      (parts.colors as unknown[]).map((color) => slotThemeColor(color)!),
      typeof parts.opacity === 'number' ? Math.fround(parts.opacity) : 1,
    );
  }
  return ThemeBrush.fromThemeColor(slotThemeColor(data)!);
}

/** A part look's shadows as the bridge wrote them, each `[x, y, blur, spread, colour, inner]`. */
export function slotThemeShadows(data: unknown): ThemeShadow[] | null {
  if (!Array.isArray(data)) return null;
  return data.map((entry) => {
    const [offsetX, offsetY, blur, spread, color, inner] = entry as [number, number, number, number, unknown, boolean];
    return Object.assign(new ThemeShadow(offsetX, offsetY, blur, spread, slotThemeColor(color)!), { inner });
  });
}

/** A part look's border as the bridge wrote it: its four sides, each `[width, colour, line]`, where it sits and
 * whether it is drawn over the box (C# `ThemeBorderJson`). */
export function slotThemeBorder(data: unknown): ThemeBorder | null {
  if (!data) return null;
  const d = data as SlotData;
  const [start, top, end, bottom] = (d.sides as [number, unknown, BorderLineValue][]).map(
    ([width, color, line]) => new ThemeBorderSide(width, slotThemeColor(color)!, line),
  );
  return Object.assign(new ThemeBorder(start, top, end, bottom), {
    align: d.align as BorderAlignValue,
    overlay: d.overlay as boolean,
  });
}

/** A transition as the bridge wrote it: its first entry, and the ones after it in `others`. */
function slotTransition(data: unknown): TransitionSpec | null {
  if (!data) return null;
  const { others, easing, channels, durationMs, delayMs } = data as TransitionSpecValue;
  const entry = Object.assign(new TransitionSpec(channels, durationMs, delayMs), { easing });
  return (others ?? []).reduce<TransitionSpec>((all, next) => all.and(slotTransition(next)!), entry);
}

/** A state's diff as the bridge wrote it. */
export function slotPartDiff(data: unknown): PartDiff | null {
  if (!data) return null;
  const d = data as SlotData;
  return new PartDiff({
    background: slotThemeBrush(d.background),
    foreground: slotThemeColor(d.foreground),
    border: slotThemeBorder(d.border),
    elevation: slotValue<number>(d.elevation),
    opacity: slotValue<number>(d.opacity),
    shadows: slotThemeShadows(d.shadows),
    cornerRadius: slotCorners(d.cornerRadius),
    shape: slotValue<ShapeScaleValue>(d.shape),
    width: slotValue<number>(d.width),
    height: slotValue<number>(d.height),
    role: slotValue<TypeRoleValue>(d.role),
    type: slotType(d.type),
    transition: slotTransition(d.transition),
  });
}

/** A part's look as the bridge wrote it. */
export function slotPartStyle(data: unknown): PartStyle | null {
  if (!data) return null;
  const d = data as SlotData;
  return new PartStyle({
    padding: slotInsets(d.padding),
    background: slotThemeBrush(d.background),
    foreground: slotThemeColor(d.foreground),
    border: slotThemeBorder(d.border),
    cornerRadius: slotCorners(d.cornerRadius),
    shape: slotValue<ShapeScaleValue>(d.shape),
    width: slotSize(d.width),
    height: slotSize(d.height),
    elevation: slotValue<number>(d.elevation),
    opacity: slotValue<number>(d.opacity),
    shadows: slotThemeShadows(d.shadows),
    role: slotValue<TypeRoleValue>(d.role),
    type: slotType(d.type),
    iconSize: slotValue<number>(d.iconSize),
    transition: slotTransition(d.transition),
    hover: slotPartDiff(d.hover),
    focus: slotPartDiff(d.focus),
    pressed: slotPartDiff(d.pressed),
    disabled: slotPartDiff(d.disabled),
    populated: slotPartDiff(d.populated),
    caret: slotThemeColor(d.caret),
  });
}

/** A table of part looks, one per size, as the bridge wrote it. */
export function slotSizeStyles(data: unknown): SizeStyles | null {
  if (!data) return null;
  const d = data as SlotData;
  return new SizeStyles({
    all: slotPartStyle(d.all),
    small: slotPartStyle(d.small),
    medium: slotPartStyle(d.medium),
    large: slotPartStyle(d.large),
    xLarge: slotPartStyle(d.xLarge),
    xSmall: slotPartStyle(d.xSmall),
  });
}

/** A table of part looks, one per variant, as the bridge wrote it. */
export function slotVariantStyles(data: unknown): VariantStyles | null {
  if (!data) return null;
  const d = data as SlotData;
  return new VariantStyles({
    all: slotPartStyle(d.all),
    primary: slotPartStyle(d.primary),
    secondary: slotPartStyle(d.secondary),
    destructive: slotPartStyle(d.destructive),
    outline: slotPartStyle(d.outline),
    ghost: slotPartStyle(d.ghost),
    link: slotPartStyle(d.link),
    success: slotPartStyle(d.success),
    warning: slotPartStyle(d.warning),
    info: slotPartStyle(d.info),
    tertiary: slotPartStyle(d.tertiary),
  });
}

/** The spreadsheet's slot the bridge wrote: every member a colour, each with the More legs the wire carries, and the
 * reference tones a list of them. The cell's background keeps its More legs because the tones are derived against them. */
export function sheetTheme(data: SlotData): SheetTheme {
  const sheet = new SheetTheme();
  for (const [name, value] of Object.entries(data)) {
    if (!value) continue;
    if (name === 'references') sheet.references = (value as readonly TokenTuple[]).map(wireToken);
    else (sheet as unknown as Record<string, ColorToken | null>)[name] = wireToken(value as TokenTuple);
  }
  return sheet;
}

const slotControls = (data: unknown): ControlsTheme | null => (data ? controlsTheme(data as SlotData) : null);

/** The IconButton slot the bridge wrote. */
export function iconButtonTheme(data: SlotData): IconButtonTheme {
  return new IconButtonTheme({
    controls: slotControls(data.controls),
    container: slotIconButtonStyles(data.container),
    unselected: slotIconButtonStyles(data.unselected),
    selected: slotIconButtonStyles(data.selected),
  });
}

/** A table of part looks, one per kind of icon button, as the bridge wrote it. */
export function slotIconButtonStyles(data: unknown): IconButtonStyles | null {
  if (!data) return null;
  const d = data as SlotData;
  return new IconButtonStyles({
    all: slotPartStyle(d.all),
    standard: slotPartStyle(d.standard),
    tonal: slotPartStyle(d.tonal),
    filled: slotPartStyle(d.filled),
    outline: slotPartStyle(d.outline),
  });
}

/** A table of part looks, one per kind of chip, as the bridge wrote it. */
export function slotChipStyles(data: unknown): ChipStyles | null {
  if (!data) return null;
  const d = data as SlotData;
  return new ChipStyles({
    all: slotPartStyle(d.all),
    filter: slotPartStyle(d.filter),
    input: slotPartStyle(d.input),
    tag: slotPartStyle(d.tag),
  });
}

/** `FieldParts` as the bridge wrote it. */
export function slotFieldParts(data: unknown): FieldParts | null {
  if (!data) return null;
  const d = data as SlotData;
  return new FieldParts({
    container: slotPartStyle(d.container),
    indicator: slotPartStyle(d.indicator),
    label: slotPartStyle(d.label),
    input: slotPartStyle(d.input),
    placeholder: slotPartStyle(d.placeholder),
    prefix: slotPartStyle(d.prefix),
    suffix: slotPartStyle(d.suffix),
    leading: slotPartStyle(d.leading),
    trailing: slotPartStyle(d.trailing),
    supporting: slotPartStyle(d.supporting),
    counter: slotPartStyle(d.counter),
  });
}

const slotInput = (data: unknown): InputTheme | null => (data ? inputTheme(data as SlotData) : null);

/** The fields' slot the bridge wrote. */
export function inputTheme(data: SlotData): InputTheme {
  return new InputTheme({
    controls: slotControls(data.controls),
    labelPlacement: slotValue<LabelPlacementValue>(data.labelPlacement),
    labelAlwaysRaised: slotValue<boolean>(data.labelAlwaysRaised),
    rest: slotFieldParts(data.rest),
    error: slotFieldParts(data.error),
    readOnly: slotFieldParts(data.readOnly),
    search: slotInput(data.search),
    picker: slotInput(data.picker),
    upload: slotInput(data.upload),
    gap: slotValue<number>(data.gap),
    iconInset: slotValue<number>(data.iconInset),
    labelGap: slotValue<number>(data.labelGap),
    supportingGap: slotValue<number>(data.supportingGap),
    cutoutPadding: slotValue<number>(data.cutoutPadding),
    unlabelledPadding: slotInsets(data.unlabelledPadding),
    multilinePadding: slotInsets(data.multilinePadding),
    multilineAlign: slotValue<CrossAlignValue>(data.multilineAlign),
    panelElevation: slotValue<number>(data.panelElevation),
    panelBorderColor: slotToken(data.panelBorderColor),
    panelRowHeight: slotValue<number>(data.panelRowHeight),
  });
}

/** `CheckboxParts` as the bridge wrote it. */
export function slotCheckboxParts(data: unknown): CheckboxParts | null {
  if (!data) return null;
  const d = data as SlotData;
  return new CheckboxParts({
    box: slotPartStyle(d.box),
    mark: slotPartStyle(d.mark),
    label: slotPartStyle(d.label),
    stateLayer: slotPartStyle(d.stateLayer),
  });
}

/** `CheckboxTheme` as the bridge wrote it. */
export function slotCheckboxTheme(data: unknown): CheckboxTheme | null {
  if (!data) return null;
  const d = data as SlotData;
  return new CheckboxTheme({
    rest: slotCheckboxParts(d.rest),
    compact: slotCheckboxParts(d.compact),
    selected: slotCheckboxParts(d.selected),
    mixed: slotCheckboxParts(d.mixed),
    error: slotCheckboxParts(d.error),
    selectedError: slotCheckboxParts(d.selectedError),
    gap: slotValue<number>(d.gap),
  });
}

/** `RadioParts` as the bridge wrote it. */
export function slotRadioParts(data: unknown): RadioParts | null {
  if (!data) return null;
  const d = data as SlotData;
  return new RadioParts({
    ring: slotPartStyle(d.ring),
    dot: slotPartStyle(d.dot),
    label: slotPartStyle(d.label),
    stateLayer: slotPartStyle(d.stateLayer),
    title: slotPartStyle(d.title),
  });
}

/** `RadioTheme` as the bridge wrote it. */
export function slotRadioTheme(data: unknown): RadioTheme | null {
  if (!data) return null;
  const d = data as SlotData;
  return new RadioTheme({
    rest: slotRadioParts(d.rest),
    compact: slotRadioParts(d.compact),
    selected: slotRadioParts(d.selected),
    gap: slotValue<number>(d.gap),
    rowHeight: slotValue<number>(d.rowHeight),
    optionGap: slotValue<number>(d.optionGap),
  });
}

/** `SwitchParts` as the bridge wrote it. */
export function slotSwitchParts(data: unknown): SwitchParts | null {
  if (!data) return null;
  const d = data as SlotData;
  return new SwitchParts({
    track: slotPartStyle(d.track),
    handle: slotPartStyle(d.handle),
    stateLayer: slotPartStyle(d.stateLayer),
  });
}

/** `SwitchTheme` as the bridge wrote it. */
export function slotSwitchTheme(data: unknown): SwitchTheme | null {
  if (!data) return null;
  const d = data as SlotData;
  return new SwitchTheme({
    rest: slotSwitchParts(d.rest),
    compact: slotSwitchParts(d.compact),
    selected: slotSwitchParts(d.selected),
  });
}

/** `SliderTheme` as the bridge wrote it. */
export function slotSliderTheme(data: unknown): SliderTheme | null {
  if (!data) return null;
  const d = data as SlotData;
  return new SliderTheme({
    container: slotPartStyle(d.container),
    activeTrack: slotPartStyle(d.activeTrack),
    inactiveTrack: slotPartStyle(d.inactiveTrack),
    handle: slotPartStyle(d.handle),
    stop: slotPartStyle(d.stop),
    handleGap: slotValue<number>(d.handleGap),
    minWidth: slotValue<number>(d.minWidth),
  });
}

/** The selection controls' slot the bridge wrote. */
export function selectionControlsTheme(data: SlotData): SelectionControlsTheme {
  return new SelectionControlsTheme({
    checkbox: slotCheckboxTheme(data.checkbox),
    radio: slotRadioTheme(data.radio),
    switch: slotSwitchTheme(data.switch),
    slider: slotSliderTheme(data.slider),
  });
}

/** A glyph as the bridge wrote it: `[name, path, style, viewBox, strokeWidth, evenOdd, matchTextDirection]`. */
export function slotIconGlyph(data: unknown): IconGlyph | null {
  if (!data) return null;
  const [name, path, style, viewBox, strokeWidth, evenOdd, matchTextDirection] = data as [
    string,
    string,
    IconGlyphStyleValue,
    string,
    number,
    boolean,
    boolean,
  ];
  return new IconGlyph(name, path, style, viewBox, strokeWidth, evenOdd, matchTextDirection);
}

/** `StepperParts` as the bridge wrote it. */
export function slotStepperParts(data: unknown): StepperParts | null {
  if (!data) return null;
  const d = data as SlotData;
  return new StepperParts({
    container: slotPartStyle(d.container),
    button: slotPartStyle(d.button),
    value: slotPartStyle(d.value),
  });
}

/** The segmented controls' slot the bridge wrote. */
export function segmentedTheme(data: SlotData): SegmentedTheme {
  return new SegmentedTheme({
    controls: slotControls(data.controls),
    overflow: slotValue<SegmentedOverflowValue>(data.overflow),
    track: slotPartStyle(data.track),
    segment: slotPartStyle(data.segment),
    selected: slotPartStyle(data.selected),
    first: slotPartStyle(data.first),
    last: slotPartStyle(data.last),
    only: slotPartStyle(data.only),
    gap: slotValue<number>(data.gap),
    runGap: slotValue<number>(data.runGap),
    selectedGlyph: slotIconGlyph(data.selectedGlyph),
    selectedMark: slotPartStyle(data.selectedMark),
    stepper: slotStepperParts(data.stepper),
  });
}

/** The Chip slot the bridge wrote. */
export function chipTheme(data: SlotData): ChipTheme {
  return new ChipTheme({
    gap: slotValue<number>(data.gap),
    container: slotChipStyles(data.container),
    compactContainer: slotChipStyles(data.compactContainer),
    selected: slotChipStyles(data.selected),
    withLeading: slotChipStyles(data.withLeading),
    withRemove: slotChipStyles(data.withRemove),
    icon: slotChipStyles(data.icon),
    selectedIcon: slotChipStyles(data.selectedIcon),
    remove: slotPartStyle(data.remove),
  });
}

/** The ModalTheme the bridge wrote. */
export function modalTheme(data: SlotData): ModalTheme {
  return new ModalTheme({
    dialogMaxWidth: slotValue<number>(data.dialogMaxWidth),
    dialogShape: slotValue<ShapeScaleValue>(data.dialogShape),
    dialogElevation: slotValue<number>(data.dialogElevation),
    dialogPadding: slotInsets(data.dialogPadding),
    dialogGap: slotValue<number>(data.dialogGap),
    dialogTextGap: slotValue<number>(data.dialogTextGap),
    dialogActionGap: slotValue<number>(data.dialogActionGap),
    dialogGutter: slotValue<number>(data.dialogGutter),
    bottomSheetShape: slotValue<ShapeScaleValue>(data.bottomSheetShape),
    bottomSheetElevation: slotValue<number>(data.bottomSheetElevation),
    bottomSheetPadding: slotInsets(data.bottomSheetPadding),
    bottomSheetGap: slotValue<number>(data.bottomSheetGap),
    handleWidth: slotValue<number>(data.handleWidth),
    handleHeight: slotValue<number>(data.handleHeight),
    handleColor: slotToken(data.handleColor),
    drawerElevation: slotValue<number>(data.drawerElevation),
    drawerPadding: slotInsets(data.drawerPadding),
  });
}

/** The MenuTheme the bridge wrote. */
export function menuTheme(data: SlotData): MenuTheme {
  return new MenuTheme({
    panelShape: slotValue<ShapeScaleValue>(data.panelShape),
    panelBorderWidth: slotValue<number>(data.panelBorderWidth),
    panelElevation: slotValue<number>(data.panelElevation),
    popoverPadding: slotInsets(data.popoverPadding),
    menuMinWidth: slotValue<number>(data.menuMinWidth),
    menuPadding: slotInsets(data.menuPadding),
    itemPadding: slotInsets(data.itemPadding),
    itemGap: slotValue<number>(data.itemGap),
    tooltipShape: slotValue<ShapeScaleValue>(data.tooltipShape),
    tooltipPadding: slotInsets(data.tooltipPadding),
    tooltipFill: slotToken(data.tooltipFill),
    tooltipText: slotToken(data.tooltipText),
  });
}

/** The NoticeTheme the bridge wrote. */
export function noticeTheme(data: SlotData): NoticeTheme {
  return new NoticeTheme({
    toastFill: slotToken(data.toastFill),
    toastText: slotToken(data.toastText),
    toastShape: slotValue<ShapeScaleValue>(data.toastShape),
    toastElevation: slotValue<number>(data.toastElevation),
    toastPadding: slotInsets(data.toastPadding),
    toastMaxWidth: slotValue<number>(data.toastMaxWidth),
    toastDot: slotValue<number>(data.toastDot),
    toastGap: slotValue<number>(data.toastGap),
    toastMargin: slotInsets(data.toastMargin),
    bannerShape: slotValue<ShapeScaleValue>(data.bannerShape),
    bannerPadding: slotInsets(data.bannerPadding),
    bannerIconGap: slotValue<number>(data.bannerIconGap),
    bannerGap: slotValue<number>(data.bannerGap),
    bannerTextSize: slotValue<number>(data.bannerTextSize),
    bannerLineHeight: slotValue<number>(data.bannerLineHeight),
    bannerTitleWeight: slotValue<FontWeightValue>(data.bannerTitleWeight),
    bannerBodyWeight: slotValue<FontWeightValue>(data.bannerBodyWeight),
    consentShape: slotValue<ShapeScaleValue>(data.consentShape),
    consentElevation: slotValue<number>(data.consentElevation),
    consentBorderWidth: slotValue<number>(data.consentBorderWidth),
    consentPadding: slotInsets(data.consentPadding),
  });
}

/** The CardTheme the bridge wrote. */
export function cardTheme(data: SlotData): CardTheme {
  return new CardTheme({
    shape: slotValue<ShapeScaleValue>(data.shape),
    borderWidth: slotValue<number>(data.borderWidth),
    elevation: slotValue<number>(data.elevation),
    filledColor: slotToken(data.filledColor),
    elevatedBorderColor: slotToken(data.elevatedBorderColor),
  });
}

/** A motion as the bridge wrote it, `[durationMs, x1, y1, x2, y2]`, each point of its curve a float, as every curve the
 * browser holds is. */
export function slotMotion(data: unknown): MotionSpec | null {
  if (!data) return null;
  const [durationMs, x1, y1, x2, y2] = data as readonly [number, number, number, number, number];
  const f = Math.fround;
  return new MotionSpec(durationMs, { x1: f(x1), y1: f(y1), x2: f(x2), y2: f(y2) });
}

function slotProgressParts(data: unknown): ProgressParts | null {
  if (!data) return null;
  const d = data as SlotData;
  return new ProgressParts({
    track: slotPartStyle(d.track),
    indicator: slotPartStyle(d.indicator),
    stop: slotPartStyle(d.stop),
  });
}

function slotProgressSizes(data: unknown): ProgressSizes | null {
  if (!data) return null;
  const d = data as SlotData;
  return new ProgressSizes({
    defaultSize: slotValue<SizeVariantValue>(d.defaultSize),
    small: slotProgressParts(d.small),
    medium: slotProgressParts(d.medium),
    large: slotProgressParts(d.large),
    xLarge: slotProgressParts(d.xLarge),
    xSmall: slotProgressParts(d.xSmall),
  });
}

/** The ProgressTheme the bridge wrote. */
export function progressTheme(data: SlotData): ProgressTheme {
  return new ProgressTheme({
    track: slotPartStyle(data.track),
    indicator: slotPartStyle(data.indicator),
    stop: slotPartStyle(data.stop),
    barSizes: slotProgressSizes(data.barSizes),
    trackExtent: slotValue<ProgressTrackValue>(data.trackExtent),
    trackGap: slotValue<number>(data.trackGap),
    sweep: slotMotion(data.sweep),
    refreshThreshold: slotValue<number>(data.refreshThreshold),
    refreshSurface: slotPartStyle(data.refreshSurface),
    refreshSpinner: slotPartStyle(data.refreshSpinner),
    skeleton: slotPartStyle(data.skeleton),
    skeletonLine: slotPartStyle(data.skeletonLine),
    skeletonCircle: slotPartStyle(data.skeletonCircle),
    skeletonGlint: slotThemeColor(data.skeletonGlint),
    shimmer: slotMotion(data.shimmer),
  });
}

/**
 * A family's slot the bridge wrote, read member by member into its mirror. The wire has one form per
 * kind, so a member's shape says how to read it: a light/dark tuple is a colour, an object is a size
 * ladder (the only record these slots nest), and anything else (a number, a flag, an enum's name)
 * crosses as itself. A name the mirror does not declare is skipped, so a page whose runtime is older
 * than its server's theme keeps every look it can read: `theme-bridge.spec.ts` holds the mirrors to
 * every member the server writes, where a refusal would fail the test and not a page.
 */
function familySlot<T extends object>(slot: T, data: SlotData): T {
  const members = slot as unknown as Record<string, unknown>;
  for (const [name, value] of Object.entries(data)) {
    if (!(name in members)) continue;
    members[name] = Array.isArray(value)
      ? slotToken(value)
      : value !== null && typeof value === 'object'
        ? slotSizeLadder(value)
        : slotValue(value);
  }
  return slot;
}

/** The navigation family's slot the bridge wrote. */
export const navigationTheme = (data: SlotData): NavigationTheme => familySlot(new NavigationTheme(), data);
/** The list family's slot the bridge wrote. */
export const listTheme = (data: SlotData): ListTheme => familySlot(new ListTheme(), data);
/** The table family's slot the bridge wrote. */
export const tableTheme = (data: SlotData): TableTheme => familySlot(new TableTheme(), data);
/** The badge family's slot the bridge wrote. */
export const badgeTheme = (data: SlotData): BadgeTheme => familySlot(new BadgeTheme(), data);
/** The calendar family's slot the bridge wrote. */
export const calendarTheme = (data: SlotData): CalendarTheme => familySlot(new CalendarTheme(), data);
/** The rendered document's slot the bridge wrote. */
export const markdownTheme = (data: SlotData): MarkdownTheme => familySlot(new MarkdownTheme(), data);
/** The look of a carried item the bridge wrote. */
export const sortableTheme = (data: SlotData): SortableTheme => familySlot(new SortableTheme(), data);

/**
 * Every slot the browser's theme carries, by the name the bridge writes it under and the builder that
 * reads it. `materializeTheme` walks this, so a family adds its slot here and nowhere in the bridge.
 */
export const slotBuilders: Record<string, (data: SlotData) => unknown> = {
  sheet: sheetTheme,
  controls: controlsTheme,
  button: buttonTheme,
  iconButton: iconButtonTheme,
  input: inputTheme,
  selectionControls: selectionControlsTheme,
  segmented: segmentedTheme,
  chip: chipTheme,
  modal: modalTheme,
  menu: menuTheme,
  notice: noticeTheme,
  progress: progressTheme,
  card: cardTheme,
  navigation: navigationTheme,
  list: listTheme,
  table: tableTheme,
  badge: badgeTheme,
  calendar: calendarTheme,
  markdown: markdownTheme,
  sortable: sortableTheme,
};

/**
 * What the bridge's marker `"default"` stands for, by the slot's name: the record's own fallback (C# `ThemeBridge.DefaultMarker`),
 * which the server does not repeat in every page. A slot the payload leaves out is the theme answering none, which is not this.
 */
export const slotDefaults: Record<string, () => unknown> = {
  button: () => ButtonTheme.default,
  iconButton: () => IconButtonTheme.default,
  chip: () => ChipTheme.default,
  segmented: () => SegmentedTheme.default,
  input: () => InputTheme.default,
  selectionControls: () => SelectionControlsTheme.default,
  progress: () => ProgressTheme.default,
};

/**
 * The twin of C# `AppThemeExtensions`, as the static home its extension lowers to (`theme.With(…)` is
 * `AppThemeExtensions.with(theme, …)`, the receiver first): the theme with each slot it is given laid over
 * its own, member by member (`mergeSlot`), and every other member forwarded, its defaults included, as
 * `OverriddenTheme` does.
 */
export class AppThemeExtensions {
  static with(
    theme: AppTheme,
    controls: ControlsTheme | null = null,
    button: ButtonTheme | null = null,
    iconButton: IconButtonTheme | null = null,
    input: InputTheme | null = null,
    selectionControls: SelectionControlsTheme | null = null,
    segmented: SegmentedTheme | null = null,
    chip: ChipTheme | null = null,
    modal: ModalTheme | null = null,
    menu: MenuTheme | null = null,
    notice: NoticeTheme | null = null,
    progress: ProgressTheme | null = null,
    card: CardTheme | null = null,
    navigation: NavigationTheme | null = null,
    list: ListTheme | null = null,
    table: TableTheme | null = null,
    badge: BadgeTheme | null = null,
    calendar: CalendarTheme | null = null,
    markdown: MarkdownTheme | null = null,
    sortable: SortableTheme | null = null,
    spacing: SpaceScale | null = null,
    motion: MotionRoles | null = null,
    values: readonly object[] | null = null,
  ): AppTheme {
    // A map, so a slot's name is never confused with a member every object inherits; each merge once.
    const given = new Map<PropertyKey, object | null>([
      ['controls', controls],
      ['button', button],
      ['iconButton', iconButton],
      ['input', input],
      ['selectionControls', selectionControls],
      ['segmented', segmented],
      ['chip', chip],
      ['modal', modal],
      ['menu', menu],
      ['notice', notice],
      ['progress', progress],
      ['card', card],
      ['navigation', navigation],
      ['list', list],
      ['table', table],
      ['badge', badge],
      ['calendar', calendar],
      ['markdown', markdown],
      ['sortable', sortable],
    ]);
    const merged = new Map<PropertyKey, unknown>();
    // The records it is given laid over the theme's, each replacing the one of its class, once (C# OverriddenTheme.Values,
    // whose `[.. values]` walks a list class of the app's own as this does).
    let laid: ThemeValues | undefined;
    return new Proxy(theme, {
      get(target, key) {
        // A scale is one grid and no slot to merge: the one given replaces the theme's whole.
        if (key === 'spacing') return spacing ?? (Reflect.get(target, key, target) as SpaceScale | undefined) ?? SpaceScale.default;
        // So do the roles given.
        if (key === 'motionRoles' && motion !== null) return motion;
        if (key === 'values' && values !== null) {
          laid ??= (Reflect.get(target, key, target) as ThemeValues).with([...values]);
          return laid;
        }
        if (given.has(key)) {
          if (!merged.has(key)) merged.set(key, mergeSlot(Reflect.get(target, key, target) as object | null, given.get(key)));
          return merged.get(key);
        }
        const value = Reflect.get(target, key, target);
        return typeof value === 'function' ? value.bind(target) : value;
      },
    });
  }

  /**
   * C# `AppThemeExtensions.Value<T>()`, which eqc lowers with the record's full name and its twin, since a type
   * argument does not reach JavaScript: the record the theme carries, a payload the server wrote revived by the twin
   * on the first read and the same instance on every read after it. A theme that carries none throws C#'s message.
   */
  static value(theme: AppTheme, name: string, Twin: HydratableConstructor): object {
    const record = theme.values.get(name, Twin);
    if (record !== null) return record;
    throw exception(
      'System.InvalidOperationException',
      `The theme ${themeName(theme)} carries no ${(Twin as { name?: string }).name ?? name}. Add the record to the theme's Values, `
        + 'or choose the theme that carries it.',
    );
  }
}

/**
 * The theme's type, as C# names it in the read's message: the class of a theme an app's code built in the browser.
 * A theme rebuilt from the server's JSON is data with no class, and the wire carries no name for it (a theme that
 * carries no record sends the JSON it always sent), so it is the theme in effect.
 */
function themeName(theme: AppTheme): string {
  const type = (theme as { constructor?: { name?: string } }).constructor;
  return type !== undefined && type !== Object && type.name ? type.name : 'in effect';
}
