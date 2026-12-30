/**
 * Runtime classes for the shared vocabulary's VALUE types — the exact call shapes eqc emits for
 * `eQuantic.UI.Primitives` structs (`new TypeStyle(15, 15, 'semiBold', 0.1, 1.3)`,
 * `SizeValue.fill`, `EdgeInsets.symmetric(16, 0)`, `token.withOpacity(0.38)`). Instances satisfy the
 * plain `*Value` interfaces in `nodes.ts`, so the lowering consumes them directly. C#'s implicit
 * float→SizeValue conversion has no JS equivalent — the node classes normalize raw numbers instead.
 */

import { round as dotnetRound } from '../utils/rounding';
import { Boxed } from '../utils/box';
import { exception } from '../utils/exceptions';
import { heldType } from '../utils/unboxing';
import type { Settled } from '../utils/initializer';
import { FourSides, sameSide } from './border-sides';
import { invalidArgument, refused, refusedSingle, singleText, throwIfNull } from '../utils/guards';
import type { StylusReading } from './components/StylusReading';
import type { PanZoomReading } from './components/PanZoomReading';
import type { SpaceStepValue } from './enums.generated';
import type { ColorValue, CurveValue, SizeKindValue, TypeStyleValue } from './nodes';
import type { BorderLineValue, TypeScalingKindValue } from './enums.generated';
import type { DataPalette } from './data-palette';
import type { MotionRoles } from './design-system.generated';
import type { SheetTheme } from './sheet-theme';
import type {
  BadgeTheme,
  ButtonTheme,
  CalendarTheme,
  CardTheme,
  ChipTheme,
  ControlsTheme,
  IconButtonTheme,
  InputTheme,
  ListTheme,
  MarkdownTheme,
  MenuTheme,
  ModalTheme,
  NavigationTheme,
  NoticeTheme,
  ProgressTheme,
  SegmentedTheme,
  SelectionControlsTheme,
  SortableTheme,
  TableTheme,
} from './theme-slots';
import { equals } from '../utils/equals';
import { hashCombine } from '../utils/hash';
import { valueTwins } from './value-twins';
import { hydrate, type HydratableConstructor } from '../utils/hydrate';
import {
  FontWeightNumbers,
  type ContrastLevelValue,
  type FontWeightValue,
  type PointerKindValue,
  type PointerPhaseValue,
  type TextEditKindValue,
  type ThemeModeValue,
} from './enums.generated';

/**
 * Companion of the C# `Color` struct — the statics transpiled code references. The surface must
 * MIRROR `Primitives/Color.cs` member for member: a missing member is not a type error anywhere
 * (the transpiler routes `Color` to the runtime and trusts it), it is a module that fails to load
 * in the browser. `fromRgba` was missing until the site dogfood defined a brand token with alpha
 * and the page died with a misleading 404.
 */
export const Color = {
  transparent: { r: 0, g: 0, b: 0, a: 0 } as ColorValue,
  black: { r: 0, g: 0, b: 0, a: 255 } as ColorValue,
  white: { r: 255, g: 255, b: 255, a: 255 } as ColorValue,
  fromRgb(r: number, g: number, b: number): ColorValue {
    return { r, g, b, a: 255 };
  },
  fromRgba(r: number, g: number, b: number, a: number): ColorValue {
    return { r, g, b, a };
  },
  /** Alpha scaled by `opacity` (0..1) — byte-rounded exactly like C# `Color.WithOpacity`. */
  withOpacity(color: ColorValue, opacity: number): ColorValue {
    // A NaN is 0, as .NET's conversion to an int makes it.
    return { ...color, a: Math.max(0, Math.min(255, dotnetRound(Math.fround(color.a * opacity)))) || 0 };
  },
  /**
   * `color` laid over `under`: source-over of straight alpha in sRGB, as C# `Color.Over` writes it, the arithmetic
   * in the same order and the bytes rounded as .NET rounds (to the even one at .5). Over nothing it is the colour
   * itself, and an opaque colour hides what is under it.
   */
  over(color: ColorValue, under: ColorValue): ColorValue {
    if (color.a === 255 || under.a === 0) return color;
    if (color.a === 0) return under;
    const layer = color.a / 255;
    const beneath = under.a / 255;
    const alpha = layer + beneath * (1 - layer);
    const channel = (over: number, below: number): number =>
      Math.max(0, Math.min(255, dotnetRound((over * layer + below * beneath * (1 - layer)) / alpha)));
    return {
      r: channel(color.r, under.r),
      g: channel(color.g, under.g),
      b: channel(color.b, under.b),
      a: Math.max(0, Math.min(255, dotnetRound(alpha * 255))),
    };
  },
  /** Per-channel midpoint, alpha included — byte-exact with C# `Color.MidpointWith`
   * (`(a + b + 1) >> 1`, the §10 hover derivation's primitive). */
  midpointWith(color: ColorValue, other: ColorValue): ColorValue {
    return {
      r: (color.r + other.r + 1) >> 1,
      g: (color.g + other.g + 1) >> 1,
      b: (color.b + other.b + 1) >> 1,
      a: (color.a + other.a + 1) >> 1,
    };
  },
};

/**
 * Mirror of the C# `[Flags] StyleChannels` (spec S6) — the transpiler emits flags enums
 * NUMERICALLY, so these bits ARE the wire values app code arrives with. Lives here (not in
 * vocabulary) so the lowering can read it without importing back into a module that imports it.
 */
export const StyleChannels = {
  none: 0,
  colors: 1,
  opacity: 2,
  transform: 4,
  shadow: 8,
  filters: 16,
  size: 32,
  all: 63,
} as const;

/** Paired light/dark color — mirrors `eQuantic.UI.Primitives.ColorToken` (channels are 0–255 bytes). */
export class ColorToken {
  readonly light: ColorValue;
  readonly dark: ColorValue;
  /**
   * The pairs the token STATES at `ContrastLevel.More` and at `ContrastLevel.Medium` (C#'s `_moreLight`, `_moreDark`,
   * `_mediumLight` and `_mediumDark`): each both of its legs or neither, a leg equal to its Standard one kept, since
   * dropping it would make the pair stated after it answer the level it was stated for. A reader asks
   * {@link moreLight}, {@link mediumLight}, {@link differsAtMore} and the rest, which answer as C# does, and never
   * these.
   */
  private readonly statedMoreLight: ColorValue | null;
  private readonly statedMoreDark: ColorValue | null;
  private readonly statedMediumLight: ColorValue | null;
  private readonly statedMediumDark: ColorValue | null;

  /**
   * The members a token revived from the wire is built from, through this constructor (`utils/hydrate.ts`): the
   * server writes a pair only where the token steps up, and adopting them as keys would land on the accessors that
   * answer them, which take nothing.
   */
  static readonly $primary: readonly string[] = ['light', 'dark', 'moreLight', 'moreDark', 'mediumLight', 'mediumDark'];

  /**
   * A pair is stated when either of its legs is given, and a leg it lacks is the one the token answers without the
   * pair: the other level's, then the Standard one. A leg given as null or undefined is not given.
   */
  constructor(
    light: ColorValue,
    dark: ColorValue = light,
    moreLight?: ColorValue | null,
    moreDark?: ColorValue | null,
    mediumLight?: ColorValue | null,
    mediumDark?: ColorValue | null,
  ) {
    this.light = light;
    this.dark = dark;
    const more = (moreLight ?? null) !== null || (moreDark ?? null) !== null;
    const medium = (mediumLight ?? null) !== null || (mediumDark ?? null) !== null;
    this.statedMoreLight = more ? (moreLight ?? mediumLight ?? light) : null;
    this.statedMoreDark = more ? (moreDark ?? mediumDark ?? dark) : null;
    this.statedMediumLight = medium ? (mediumLight ?? moreLight ?? light) : null;
    this.statedMediumDark = medium ? (mediumDark ?? moreDark ?? dark) : null;
  }

  /**
   * The token that answers these six legs, stating the fewest pairs that do (C#'s internal six-leg constructor): the
   * one place a token derived from another's legs is built, so a derivation names every level or none.
   */
  static fromLegs(
    light: ColorValue,
    dark: ColorValue,
    moreLight: ColorValue,
    moreDark: ColorValue,
    mediumLight: ColorValue,
    mediumDark: ColorValue,
  ): ColorToken {
    const differsAtMedium = !sameColor(mediumLight, moreLight) || !sameColor(mediumDark, moreDark);
    const differsAtMore = !sameColor(moreLight, light) || !sameColor(moreDark, dark);
    return new ColorToken(
      light,
      dark,
      differsAtMedium || differsAtMore ? moreLight : null,
      differsAtMedium || differsAtMore ? moreDark : null,
      differsAtMedium ? mediumLight : null,
      differsAtMedium ? mediumDark : null,
    );
  }

  /** C# `MoreLight`: the light leg at `ContrastLevel.More`: the More pair, else the Medium pair, else {@link light}. */
  get moreLight(): ColorValue {
    return this.statedMoreLight ?? this.statedMediumLight ?? this.light;
  }

  /** C# `MoreDark`: the dark leg at `ContrastLevel.More`: the More pair, else the Medium pair, else {@link dark}. */
  get moreDark(): ColorValue {
    return this.statedMoreDark ?? this.statedMediumDark ?? this.dark;
  }

  /** C# `DiffersAtMore`: whether either More leg differs from its Standard one, the tokens the web switches under
   * `prefers-contrast: more`. */
  get differsAtMore(): boolean {
    return !sameColor(this.moreLight, this.light) || !sameColor(this.moreDark, this.dark);
  }

  /** C# `MediumLight`: the light leg at `ContrastLevel.Medium`: the Medium pair, else the More pair, else {@link light}. */
  get mediumLight(): ColorValue {
    return this.statedMediumLight ?? this.statedMoreLight ?? this.light;
  }

  /** C# `MediumDark`: the dark leg at `ContrastLevel.Medium`: the Medium pair, else the More pair, else {@link dark}. */
  get mediumDark(): ColorValue {
    return this.statedMediumDark ?? this.statedMoreDark ?? this.dark;
  }

  /** C# `DiffersAtMedium`: whether either Medium leg differs from its More one. */
  get differsAtMedium(): boolean {
    return !sameColor(this.mediumLight, this.moreLight) || !sameColor(this.mediumDark, this.moreDark);
  }

  /** C# `Resolve(mode, contrast)`: the leg of that mode at that contrast level. */
  resolve(mode: ThemeModeValue, contrast: ContrastLevelValue): ColorValue {
    if (mode === 'dark') return contrast === 'more' ? this.moreDark : contrast === 'medium' ? this.mediumDark : this.dark;
    return contrast === 'more' ? this.moreLight : contrast === 'medium' ? this.mediumLight : this.light;
  }

  /** C# twin: this token with its pair at `ContrastLevel.More`; the Medium pair, if any, stays as it was. */
  withMore(light: ColorValue, dark: ColorValue): ColorToken {
    return new ColorToken(this.light, this.dark, light, dark, this.statedMediumLight, this.statedMediumDark);
  }

  /** C# twin: this token with its pair at `ContrastLevel.Medium`; the More pair, if any, stays as it was. */
  withMedium(light: ColorValue, dark: ColorValue): ColorToken {
    return new ColorToken(this.light, this.dark, this.statedMoreLight, this.statedMoreDark, light, dark);
  }

  /** Both modes with alpha scaled — the C# token-level disabled 38% group, each leg by `Color.WithOpacity`. */
  withOpacity(opacity: number): ColorToken {
    const scale = (c: ColorValue): ColorValue => Color.withOpacity(c, opacity);
    return ColorToken.fromLegs(
      scale(this.light),
      scale(this.dark),
      scale(this.moreLight),
      scale(this.moreDark),
      scale(this.mediumLight),
      scale(this.mediumDark),
    );
  }

  /** This token laid over `under`, leg by leg (C# `ColorToken.Over`): `Color.over` of each of the six legs. */
  over(under: ColorToken): ColorToken {
    return ColorToken.fromLegs(
      Color.over(this.light, under.light),
      Color.over(this.dark, under.dark),
      Color.over(this.moreLight, under.moreLight),
      Color.over(this.moreDark, under.moreDark),
      Color.over(this.mediumLight, under.mediumLight),
      Color.over(this.mediumDark, under.mediumDark),
    );
  }

  /** Per-leg channel midpoint — the §10 hover derivation, byte-exact with C# `ColorToken.MidpointWith`. */
  midpointWith(other: ColorToken): ColorToken {
    return ColorToken.fromLegs(
      Color.midpointWith(this.light, other.light),
      Color.midpointWith(this.dark, other.dark),
      Color.midpointWith(this.moreLight, other.moreLight),
      Color.midpointWith(this.moreDark, other.moreDark),
      Color.midpointWith(this.mediumLight, other.mediumLight),
      Color.midpointWith(this.mediumDark, other.mediumDark),
    );
  }

  /** C#'s record equality, which `==` on two tokens reads: the same colour in both modes at every level, whatever each
   * states. A value of another type is unequal, since `$eq.equals` hands it whatever an `object` holds. */
  equals(other: unknown): boolean {
    return (
      other instanceof ColorToken &&
      sameColor(this.light, other.light) &&
      sameColor(this.dark, other.dark) &&
      sameColor(this.moreLight, other.moreLight) &&
      sameColor(this.moreDark, other.moreDark) &&
      sameColor(this.mediumLight, other.mediumLight) &&
      sameColor(this.mediumDark, other.mediumDark)
    );
  }

  /** C#'s `GetHashCode`: the six legs this token answers, so tokens that `equals` finds equal hash alike. */
  getHashCode(): number {
    return hashCombine(
      ...[this.light, this.dark, this.moreLight, this.moreDark, this.mediumLight, this.mediumDark].map((c) =>
        hashCombine(c.r, c.g, c.b, c.a),
      ),
    );
  }

  /**
   * What `EqJson` writes for the token, and so what the server reads back from an argument: its two legs, its More
   * pair where it differs from Standard at either level, and its Medium pair where that is not its More pair. Its own
   * keys are how it is kept, which no reader on either side knows.
   */
  toJSON(): {
    light: ColorValue;
    dark: ColorValue;
    moreLight?: ColorValue;
    moreDark?: ColorValue;
    mediumLight?: ColorValue;
    mediumDark?: ColorValue;
  } {
    const medium = this.differsAtMedium;
    const standard = { light: this.light, dark: this.dark };
    if (!medium && !this.differsAtMore) return standard;
    const more = { ...standard, moreLight: this.moreLight, moreDark: this.moreDark };
    return medium ? { ...more, mediumLight: this.mediumLight, mediumDark: this.mediumDark } : more;
  }

  /** C# `default(ColorToken)`: transparent black in both modes. */
  static $zero(): ColorToken {
    return new ColorToken({ r: 0, g: 0, b: 0, a: 0 });
  }
}

/** C# `default(ColorToken)`: transparent black in both modes, what a member of the type holds until something sets it. */
export const NO_COLOR = ColorToken.$zero();

/** C# `default(Curve)`: the four zeros a member of the type holds until something sets it. */
export const NO_CURVE: CurveValue = { x1: 0, y1: 0, x2: 0, y2: 0 };

function sameColor(a: ColorValue, b: ColorValue): boolean {
  return a.r === b.r && a.g === b.g && a.b === b.b && a.a === b.a;
}

export class SizeValue {
  readonly kind: SizeKindValue;
  readonly value: number;

  private constructor(kind: SizeKindValue, value: number) {
    this.kind = kind;
    this.value = value;
  }

  static readonly hug = new SizeValue('hug', 0);
  static readonly fill = new SizeValue('fill', 0);
  static fixed(dp: number): SizeValue {
    return new SizeValue('fixed', dp);
  }

  /**
   * C#'s `SizeValue.WindowMinus(inset)` — the window's extent less a fixed inset, which refuses what C# refuses: an
   * inset is what to SUBTRACT, so it is never negative; for more than the window, ask for the size you want.
   */
  static windowMinus(inset: number): SizeValue {
    if (!(inset >= 0)) {
      throw refusedSingle(
        'inset',
        inset,
        'A window inset is what to SUBTRACT from the window, so it is never negative. ' +
          'For more than the window, ask for the size you want.',
      );
    }
    return new SizeValue('windowMinus', inset);
  }

  /**
   * C#'s `implicit operator SizeValue(float dp)`, which eqc calls wherever a number lands in code it writes: a
   * component it transpiles holds what it is handed, and normalizes nothing (#2425). A number handed straight to a
   * node twin passes through instead, and the twin normalizes it with `from`.
   */
  static fromFloat(dp: number): SizeValue {
    return SizeValue.fixed(dp);
  }

  /** A size as a node twin receives it: a number (C#'s implicit float→SizeValue), a size, or nothing, which is the
   * hug C#'s `default(SizeValue)` is. */
  static from(value: SizeValue | number | undefined | null): SizeValue {
    if (value === undefined || value === null) return SizeValue.hug;
    return typeof value === 'number' ? SizeValue.fixed(value) : value;
  }

  /** C# `default(SizeValue)`: hug. */
  static $zero(): SizeValue {
    return new SizeValue('hug', 0);
  }
}

/**
 * Mirror of the C# `ImageSource` (#682): where a picture is, and the size its file states for it as it is displayed,
 * what an `Image` lays its box out with before the file is read. 0 is a size not known, which a string converts to.
 * A record in C#: it compares and hashes by what it holds.
 */
export class ImageSource {
  readonly location: string;
  readonly width: number;
  readonly height: number;

  constructor(location: string, width = 0, height = 0) {
    throwIfNull(location, 'location');
    const [wide, tall] = [f(width), f(height)];
    const unstated = "A picture's size is zero or more, and finite; 0 is a size not known.";
    if (!(wide >= 0) || wide === Infinity) throw refusedSingle('width', wide, unstated);
    if (!(tall >= 0) || tall === Infinity) throw refusedSingle('height', tall, unstated);
    if (wide > 0 !== tall > 0) {
      throw invalidArgument(
        `A picture's size is both numbers or neither: a width of ${singleText(wide)} with a height of ${singleText(tall)} is half of one.`,
        wide > 0 ? 'height' : 'width',
      );
    }
    this.location = location;
    this.width = wide;
    this.height = tall;
  }

  /** Width over height, or 0 when the size is not known (C# `Aspect`). */
  get aspect(): number {
    return this.height > 0 ? f(this.width / this.height) : 0;
  }

  /** C#'s `implicit operator ImageSource?(string?)`, which eqc calls wherever a string lands in code it writes (#2425):
   * a null address is no source. */
  static fromString(location: string | null): ImageSource | null {
    return location === null || location === undefined ? null : new ImageSource(location);
  }

  /** A source as the `Image` twin receives it: an address as C#'s conversion makes it one, a source, or nothing. */
  static from(value: ImageSource | string | null | undefined): ImageSource | null {
    if (value === null || value === undefined) return null;
    return typeof value === 'string' ? new ImageSource(value) : value;
  }
}

/**
 * C#'s `WebContent`: what an embedded document IS — an address to load, or a document handed over
 * whole. Exactly one of the two, which is the entire reason the type exists: `WebFrame` used to
 * carry both as nullable strings with a precedence between them, stated only in the web realizer's
 * prose.
 *
 * The private constructor is the fence on both sides — `url` and `document` are the only ways to
 * make one, so no caller can build a value that is an address AND a document.
 */
export class WebContent {
  /** What one revived from the wire is built from (`utils/hydrate.ts`), since {@link value} is answered, not held. */
  static readonly $primary: readonly string[] = ['value', 'isInline'];

  /** C#'s `_value`: null in the zero alone, which is so another value than an empty address. */
  private readonly given: string | null;
  readonly isInline: boolean;

  private constructor(given: string | null, isInline: boolean) {
    this.given = given;
    this.isInline = isInline;
  }

  /** The address, or the markup: {@link isInline} says which. */
  get value(): string {
    return this.given ?? '';
  }

  /** What `EqJson` writes for it: its public members. */
  toJSON(): { value: string; isInline: boolean } {
    return { value: this.value, isInline: this.isInline };
  }

  /** Embed by ADDRESS: someone else's page, a map, a video. */
  static url(address: string): WebContent {
    return new WebContent(address, false);
  }

  /** Embed by VALUE: markup that exists only in memory and never at an address. */
  static document(markup: string): WebContent {
    return new WebContent(markup, true);
  }

  /** The content as a frame's constructor receives it: absent, it is the zero, which draws neither attribute. */
  static from(content: WebContent | undefined | null): WebContent {
    return content ?? WebContent.$zero();
  }

  /** C# `default(WebContent)`: no content, an address that loads nothing. */
  static $zero(): WebContent {
    return new WebContent(null, false);
  }
}

/**
 * SINGLE precision, because the subject is. Every component of this geometry is a C# `float`, so
 * every derived value is a float ADD or a float divide — and eqc emits `Math.fround` for exactly
 * that reason wherever it transpiles one. A twin doing the arithmetic in doubles answers a
 * different last bit, and a hit test comparing a pointer against an edge classifies it differently.
 * Found in review: the transpiled hit test this replaced was `Math.fround(b.x + b.width + slack)`,
 * and reaching for `Rect.inflate().right` quietly dropped the rounding.
 */
const f = Math.fround;

/**
 * Mirror of the C# `LayoutMetrics`: what a target knows where it resolves a distance, as the config bag a C# object
 * initializer lowers to. `windowWidth` is the window's width in dp, null where the target knows none.
 */
export class LayoutMetrics {
  readonly windowWidth: number | null;

  constructor(config?: { windowWidth?: number | null }) {
    this.windowWidth = config?.windowWidth ?? null;
  }

  /** C# `default(LayoutMetrics)`. */
  static $zero(): LayoutMetrics {
    return new LayoutMetrics();
  }
}

/** Mirror of the C# `ResolvedInsets`: an inset once the theme has said what its steps mean, with the sums a measure reads. */
/** Mirror of the C# `ResolvedInsets`: four insets in dp, each held as the C# `float` holds it, and their sums. */
export class ResolvedInsets {
  readonly start: number;
  readonly top: number;
  readonly end: number;
  readonly bottom: number;

  constructor(start = 0, top = 0, end = 0, bottom = 0) {
    this.start = f(start);
    this.top = f(top);
    this.end = f(end);
    this.bottom = f(bottom);
  }

  /** C# `default(ResolvedInsets)`. */
  static $zero(): ResolvedInsets {
    return new ResolvedInsets();
  }

  /** C#'s `ResolvedInsets.Horizontal`. */
  get horizontal(): number {
    return f(this.start + this.end);
  }

  /** C#'s `ResolvedInsets.Vertical`. */
  get vertical(): number {
    return f(this.top + this.bottom);
  }
}

/**
 * Mirror of the C# `Space`: a distance as the theme's spacing scale states it, which is either a STEP of the scale
 * (`step` is a rung, `value` how many times over: 1 for `Space.S4`) or a LITERAL (`step` is `'none'`, `value` its dp).
 * A step means the dp the scale of the theme it is drawn in gives the rung (`SpaceScale.resolve`); a literal means
 * itself on every scale. A bare number converts to a literal (`Space.from`), as C#'s implicit conversion does, so a
 * node that takes a distance takes `12` and means twelve.
 */
export class Space {
  constructor(
    readonly step: SpaceStepValue = 'none',
    readonly value = 0,
  ) {
    this.value = f(value);
  }

  /**
   * C#'s `implicit operator Space(float dp)`, which eqc calls wherever a number lands in code it writes (#2425): a
   * component it transpiles holds what it is handed. A number handed straight to a node twin passes through instead,
   * and the twin normalizes it with `from`.
   */
  static fromFloat(dp: number): Space {
    return new Space('none', dp);
  }

  /**
   * A distance as a twin receives it: a number (C#'s implicit float→Space, `[ConversionPassesThrough]`), a `Space`, or
   * nothing, which is the zero distance. Every member of the twin that takes a distance takes it through here, so
   * `Resolve(12)` and `Resolve(Space.S4)` (the const 16) read as the literals they are.
   */
  static from(space: Space | number | undefined | null): Space {
    if (space === undefined || space === null) return new Space();
    return typeof space === 'number' ? new Space('none', space) : space;
  }

  /**
   * What `$eq.equals` compares a bare number with: a number held where a Space is expected is the literal it converts to,
   * so `default(Space) == 0` is true as it is in C# (utils/equals.ts asks the twin of the other operand for this).
   */
  static readonly $fromNumber = (value: number): Space => new Space('none', value);

  /** C#'s record equality: the same rung as many times over, a literal and a step never the same. */
  equals(other: unknown): boolean {
    return other instanceof Space && this.step === other.step && this.value === other.value;
  }

  /** C#'s `IsLiteral`: a literal number of dp, no rung of a scale. */
  get isLiteral(): boolean {
    return this.step === 'none';
  }

  /** C#'s `Space * float`: the same rung, `factor` times over. A copy with the value changed, as C#'s `with`, so a member gained later survives it. */
  times(factor: number): Space {
    return this.withValue(this.value * factor);
  }

  /** C#'s unary `-`: the same rung the other way. */
  negate(): Space {
    return this.withValue(-this.value);
  }

  /**
   * C#'s `operator *(Space, float)` and `operator *(float, Space)`, the static a call site of the operator reaches
   * (`UserDefinedOperators`): either operand may be the distance, and a literal arrives as the number it is.
   */
  static opMultiply(left: Space | number, right: Space | number): Space {
    return typeof left === 'number' && typeof right !== 'number' ? right.times(left) : Space.from(left).times(right as number);
  }

  /** C#'s unary `-`, the static a call site reaches. */
  static opNegate(space: Space | number): Space {
    return Space.from(space).negate();
  }

  private withValue(value: number): Space {
    return Object.assign(Object.create(Space.prototype) as Space, this, { value: Math.fround(value) });
  }

  /** C# `default(Space)`. */
  static $zero(): Space {
    return new Space();
  }
}

/**
 * Mirror of the C# `EdgeInsets`: each side a `Space`, a step of the theme's scale or a literal. An initializer and a
 * `with` hand a side the number a literal crosses as, and `$settle` makes it the distance it is, since a number left
 * there would answer no `step`.
 */
export class EdgeInsets implements Settled {
  start: Space;
  top: Space;
  end: Space;
  bottom: Space;

  constructor(start: Space | number = 0, top: Space | number = 0, end: Space | number = 0, bottom: Space | number = 0) {
    this.start = Space.from(start);
    this.top = Space.from(top);
    this.end = Space.from(end);
    this.bottom = Space.from(bottom);
  }

  $settle(): void {
    this.start = Space.from(this.start);
    this.top = Space.from(this.top);
    this.end = Space.from(this.end);
    this.bottom = Space.from(this.bottom);
  }

  static all(value: Space | number): EdgeInsets {
    return new EdgeInsets(value, value, value, value);
  }

  static symmetric(horizontal: Space | number, vertical: Space | number): EdgeInsets {
    return new EdgeInsets(horizontal, vertical, horizontal, vertical);
  }

  /** C#'s `EdgeInsets.Resolve`: the insets in dp on `scale`, with the sums a component computes with. */
  resolve(scale: SpaceScale, at?: LayoutMetrics): ResolvedInsets {
    const dp = (side: Space): number => scale.resolve(side, at);
    return new ResolvedInsets(dp(this.start), dp(this.top), dp(this.end), dp(this.bottom));
  }

  static readonly zero = new EdgeInsets();

  /** C# `default(EdgeInsets)`. */
  static $zero(): EdgeInsets {
    return new EdgeInsets();
  }
}

/** The rungs a `SpaceScale` states, keyed as the wire and the config bag key them. */
type SpaceScaleConfig = Partial<Omit<SpaceScale, 'of' | 'resolve' | 'equals'>>;

/**
 * Mirror of the C# `SpaceScale`: what a theme says its spacing rungs are, in dp, `s1` to `s16`. The default is the 4dp
 * grid. Two scales are the same when their ten numbers are (`equals`), which is how a lowering decides whether a
 * section needs a scope of its own. It is built from the config bag a C# object initializer lowers to
 * (`new SpaceScale { S4 = 20 }` is `new SpaceScale({ s4: 20 })`, and a `with` spreads the receiver's rungs into one), each
 * rung a float as C#'s are, and a rung left out is the default's.
 */
export class SpaceScale {
  readonly s1: number;
  readonly s2: number;
  readonly s3: number;
  readonly s4: number;
  readonly s5: number;
  readonly s6: number;
  readonly s8: number;
  readonly s10: number;
  readonly s12: number;
  readonly s16: number;

  constructor(config?: SpaceScaleConfig) {
    this.s1 = f(config?.s1 ?? 4);
    this.s2 = f(config?.s2 ?? 8);
    this.s3 = f(config?.s3 ?? 12);
    this.s4 = f(config?.s4 ?? 16);
    this.s5 = f(config?.s5 ?? 20);
    this.s6 = f(config?.s6 ?? 24);
    this.s8 = f(config?.s8 ?? 32);
    this.s10 = f(config?.s10 ?? 40);
    this.s12 = f(config?.s12 ?? 48);
    this.s16 = f(config?.s16 ?? 64);
  }

  /** The 4dp grid: today's ten values. */
  static readonly default = new SpaceScale();

  /** C#'s `SpaceScale.OnGrid`: each rung its number times `unit`, so `onGrid(6)` makes `s4` 24dp. */
  static onGrid(unit: number): SpaceScale {
    const at = (rung: number): number => f(rung * unit);
    return new SpaceScale({
      s1: at(1),
      s2: at(2),
      s3: at(3),
      s4: at(4),
      s5: at(5),
      s6: at(6),
      s8: at(8),
      s10: at(10),
      s12: at(12),
      s16: at(16),
    });
  }

  /** The dp of one rung, where `at` says it is resolved: ignored by every scale there is today (C# `Of(step, at)`). */
  of(step: SpaceStepValue, at?: LayoutMetrics): number {
    void at;
    switch (step) {
      case 's1':
        return this.s1;
      case 's2':
        return this.s2;
      case 's3':
        return this.s3;
      case 's4':
        return this.s4;
      case 's5':
        return this.s5;
      case 's6':
        return this.s6;
      case 's8':
        return this.s8;
      case 's10':
        return this.s10;
      case 's12':
        return this.s12;
      case 's16':
        return this.s16;
      default:
        throw exception('System.ArgumentOutOfRangeException', 'A spacing scale has a value for each rung of the scale.', {
          paramName: 'step',
          actualValue: step,
          actualText: step === 'none' ? 'None' : String(step),
        });
    }
  }

  /** C#'s `Resolve`: a literal is itself, a step is its rung times the factor. */
  resolve(space: Space | number, at?: LayoutMetrics): number {
    const distance = Space.from(space);
    return distance.isLiteral ? distance.value : f(this.of(distance.step, at) * distance.value);
  }

  /** Whether `other` states the same ten numbers (the C# record's `==`). */
  equals(other: SpaceScale): boolean {
    return (
      this.s1 === other.s1 &&
      this.s2 === other.s2 &&
      this.s3 === other.s3 &&
      this.s4 === other.s4 &&
      this.s5 === other.s5 &&
      this.s6 === other.s6 &&
      this.s8 === other.s8 &&
      this.s10 === other.s10 &&
      this.s12 === other.s12 &&
      this.s16 === other.s16
    );
  }
}


/**
 * Mirror of the C# `Point` — a point, and a vector, in the vocabulary's own geometry. Y grows DOWN,
 * the screen convention every target shares.
 */
export class Point {
  readonly x: number;
  readonly y: number;

  constructor(x = 0, y = 0) {
    // At construction, because a caller can hand this twin a double no transpiled code produced —
    // a DOM coordinate, a hand-written call — and a C# `float` field holds the nearest float.
    // Transpiled code rounds each float where it is produced (SinglePrecision), so for it this is
    // a no-op; for everyone else it is the difference between two answers.
    this.x = f(x);
    this.y = f(y);
  }

  static readonly zero = new Point(0, 0);

  dot(other: Point): number {
    return f(f(this.x * other.x) + f(this.y * other.y));
  }
  length(): number {
    return f(Math.sqrt(f(f(this.x * this.x) + f(this.y * this.y))));
  }

  /** C# `default(Point)`. */
  static $zero(): Point {
    return new Point();
  }
}

/**
 * Mirror of the C# `ContextRequest` (#1531): a person asked for the menu of a `ContextTarget`, at a point of its
 * box, or with none when the keyboard asked.
 */
export class ContextRequest {
  readonly at: Point | null;

  constructor(at: Point | null = null) {
    this.at = at;
  }
}

/**
 * Mirror of the C# `PointerEvent` record (#1562): what a `Listener` hears of a pointer, in its own coordinates. The
 * DOM's own `PointerEvent` is a different thing, and this one shadows it only where it is imported.
 */
export class PointerEvent {
  readonly phase: PointerPhaseValue;
  readonly position: Point;
  /** How far the pointer moved since its previous event (#1664): zero on a down, an up, a cancel and a scroll. */
  readonly delta: Point;
  readonly kind: PointerKindValue;
  /** The C# `[Flags] PointerButtons`, numeric: Flutter's constants, which are also the DOM's `buttons` bits. */
  readonly buttons: number;
  /** The C# `[Flags] KeyModifiers`, numeric. */
  readonly modifiers: number;
  readonly pointer: number;
  readonly scrollDelta: Point;
  /** When the platform saw it, in milliseconds on a monotonic clock (#1563): the DOM event's `timeStamp`. */
  readonly timeMs: number;
  /** What a pen reads of itself (#1669): nothing of a mouse or a finger. */
  readonly stylus: StylusReading;
  /** What two fingers on a trackpad did since their gesture began (#1662): nothing on every other phase. */
  readonly panZoom: PanZoomReading;

  constructor(
    phase: PointerPhaseValue,
    position: Point,
    delta: Point,
    kind: PointerKindValue,
    buttons: number,
    modifiers: number,
    pointer: number,
    scrollDelta: Point,
    timeMs: number,
    stylus: StylusReading,
    panZoom: PanZoomReading,
  ) {
    this.phase = phase;
    this.position = position;
    this.delta = delta;
    this.kind = kind;
    this.buttons = buttons;
    this.modifiers = modifiers;
    this.pointer = pointer;
    this.scrollDelta = scrollDelta;
    this.timeMs = timeMs;
    this.stylus = stylus;
    this.panZoom = panZoom;
  }
}

/** Mirror of the C# `Size`. */
export class Size {
  readonly width: number;
  readonly height: number;

  constructor(width = 0, height = 0) {
    this.width = f(width);
    this.height = f(height);
  }

  static readonly zero = new Size(0, 0);

  /** C# `default(Size)`. */
  static $zero(): Size {
    return new Size();
  }
}

/**
 * Mirror of the C# `Rect` — an axis-aligned box, x/y at its top-left.
 *
 * The four derived edges and the three operations are arithmetic, which means this twin can DRIFT
 * from its subject in a way a missing export cannot: it would load, and answer differently. So the
 * answers are cross-pinned — `PrimitiveValueFixtureTests` computes them in C# and
 * `primitives-exports.spec.ts` asserts these against that fixture.
 */
export class Rect {
  readonly x: number;
  readonly y: number;
  readonly width: number;
  readonly height: number;

  constructor(x = 0, y = 0, width = 0, height = 0) {
    this.x = f(x);
    this.y = f(y);
    this.width = f(width);
    this.height = f(height);
  }

  static fromLTRB(left: number, top: number, right: number, bottom: number): Rect {
    // A `float` PARAMETER is storage too, and that is the half this twin was missing: on the C#
    // side the four arguments are already single precision before `right - left` runs, because the
    // conversion happens at the call. Here they arrive as doubles, so the subtraction has to see
    // the rounded values — rounding only the result gives a different width for fractional input.
    // Found in review, after the same rule had already been applied to fields and to each step.
    const l = f(left);
    const t = f(top);
    return new Rect(l, t, f(f(right) - l), f(f(bottom) - t));
  }

  /** The rect `t` of the way from `a` to `b` (#1561). Every operation is rounded, as RyuJIT rounds each one: the sum
   * in double rounded once at the end answers another single. */
  static lerp(a: Rect, b: Rect, t: number): Rect {
    const s = f(t);
    const mix = (from: number, to: number) => f(from + f(f(to - from) * s));
    return new Rect(mix(a.x, b.x), mix(a.y, b.y), mix(a.width, b.width), mix(a.height, b.height));
  }

  get left(): number {
    return this.x;
  }
  get top(): number {
    return this.y;
  }
  get right(): number {
    return f(this.x + this.width);
  }
  get bottom(): number {
    return f(this.y + this.height);
  }
  get center(): Point {
    return new Point(f(this.x + f(this.width / 2)), f(this.y + f(this.height / 2)));
  }
  get size(): Size {
    return new Size(this.width, this.height);
  }
  get isEmpty(): boolean {
    return this.width <= 0 || this.height <= 0;
  }

  contains(p: Point): boolean {
    return p.x >= this.left && p.x < this.right && p.y >= this.top && p.y < this.bottom;
  }

  /** The overlap with `other`, or an empty rect pinned at the overlap's corner when disjoint. */
  intersect(other: Rect): Rect {
    const l = Math.max(this.left, other.left);
    const t = Math.max(this.top, other.top);
    const r = Math.min(this.right, other.right);
    const b = Math.min(this.bottom, other.bottom);
    return r <= l || b <= t ? new Rect(l, t, 0, 0) : Rect.fromLTRB(l, t, r, b);
  }

  /** Grows the box by `amount` on every side; a negative amount insets it. */
  inflate(amount: number): Rect {
    // `amount` is a `float` parameter in the subject, so it is rounded before any of this runs —
    // see `fromLTRB`. The fields are already single precision; only the argument was not.
    const by = f(amount);
    return new Rect(
      f(this.x - by),
      f(this.y - by),
      f(this.width + f(by * 2)),
      f(this.height + f(by * 2)),
    );
  }

  /** C# `default(Rect)`. */
  static $zero(): Rect {
    return new Rect();
  }
}

/**
 * Mirror of the C# `BoxConstraints`: the room a box may take, a minimum and a maximum on each axis, an
 * unbounded maximum being `Infinity`. What a `LayoutBuilder`'s builder is handed in the browser, and what
 * the transpiled `ConstrainedBox` applies. Single precision throughout, as every number of its subject is
 * a C# `float`; its answers are cross-pinned with .NET's by the primitive values fixture.
 */
export class BoxConstraints {
  /** No limit on either axis. */
  static readonly unbounded = new BoxConstraints();

  readonly minWidth: number;
  readonly maxWidth: number;
  readonly minHeight: number;
  readonly maxHeight: number;

  constructor(minWidth = 0, maxWidth = Infinity, minHeight = 0, maxHeight = Infinity) {
    const [minW, maxW, minH, maxH] = [f(minWidth), f(maxWidth), f(minHeight), f(maxHeight)];
    refuseBounds(minW, maxW, 'minWidth', 'maxWidth');
    refuseBounds(minH, maxH, 'minHeight', 'maxHeight');
    this.minWidth = minW;
    this.maxWidth = maxW;
    this.minHeight = minH;
    this.maxHeight = maxH;
  }

  static tight(size: Size): BoxConstraints {
    return new BoxConstraints(size.width, size.width, size.height, size.height);
  }

  static loose(size: Size): BoxConstraints {
    return new BoxConstraints(0, size.width, 0, size.height);
  }

  get isTight(): boolean {
    return this.minWidth >= this.maxWidth && this.minHeight >= this.maxHeight;
  }

  get hasBoundedWidth(): boolean {
    return this.maxWidth < Infinity;
  }

  get hasBoundedHeight(): boolean {
    return this.maxHeight < Infinity;
  }

  get biggest(): Size {
    return new Size(this.maxWidth, this.maxHeight);
  }

  get smallest(): Size {
    return new Size(this.minWidth, this.minHeight);
  }

  constrain(size: Size): Size {
    return new Size(
      clampBound(size.width, this.minWidth, this.maxWidth),
      clampBound(size.height, this.minHeight, this.maxHeight),
    );
  }

  enforce(parent: BoxConstraints): BoxConstraints {
    // As the C# method refuses it, before it reads a bound.
    throwIfNull(parent, 'parent');
    return new BoxConstraints(
      clampBound(this.minWidth, parent.minWidth, parent.maxWidth),
      clampBound(this.maxWidth, parent.minWidth, parent.maxWidth),
      clampBound(this.minHeight, parent.minHeight, parent.maxHeight),
      clampBound(this.maxHeight, parent.minHeight, parent.maxHeight),
    );
  }

  loosen(): BoxConstraints {
    return new BoxConstraints(0, this.maxWidth, 0, this.maxHeight);
  }

  deflate(insets: ResolvedInsets): BoxConstraints {
    // The C# reads `insets.Horizontal`, a float add, so the sum is rounded before it is taken away.
    const horizontal = f(f(insets.start) + f(insets.end));
    const vertical = f(f(insets.top) + f(insets.bottom));
    const minWidth = Math.max(0, f(this.minWidth - horizontal));
    const minHeight = Math.max(0, f(this.minHeight - vertical));
    return new BoxConstraints(
      minWidth,
      Math.max(minWidth, f(this.maxWidth - horizontal)),
      minHeight,
      Math.max(minHeight, f(this.maxHeight - vertical)),
    );
  }

  /** The C# record's value equality, which `==` on two of them reads: a value of another type is unequal. */
  equals(other: unknown): boolean {
    return (
      other instanceof BoxConstraints &&
      other.minWidth === this.minWidth &&
      other.maxWidth === this.maxWidth &&
      other.minHeight === this.minHeight &&
      other.maxHeight === this.maxHeight
    );
  }
}

/** Flutter's `num.clamp`, as the C# writes it: never throws, the ranges being valid by construction. */
function clampBound(value: number, min: number, max: number): number {
  return Math.min(Math.max(value, min), max);
}

/** As the C# constructor refuses a bound, in its order and with its message. */
function refuseBounds(min: number, max: number, minName: string, maxName: string): void {
  if (Number.isNaN(min) || !Number.isFinite(min) || min < 0)
    throw refusedSingle(minName, min, 'A minimum is a finite number of points, zero or more.');
  if (Number.isNaN(max) || max < min)
    throw refusedSingle(maxName, max, 'A maximum is a number of points no smaller than its minimum.');
}

/** Mirror of the C# `Transform2D` — components applied translate → rotate → scale, center-anchored.
 * The translation is units plus fractions of the box's own size (#614). */
export class Transform2D {
  constructor(
    readonly translateX = 0,
    readonly translateY = 0,
    readonly rotationDegrees = 0,
    readonly scaleX = 1,
    readonly scaleY = 1,
    readonly translateFractionX = 0,
    readonly translateFractionY = 0,
  ) {}

  static translate(x: number, y = 0): Transform2D {
    return new Transform2D(x, y);
  }
  static fractionalTranslate(x: number, y = 0): Transform2D {
    return new Transform2D(0, 0, 0, 1, 1, x, y);
  }
  static rotate(degrees: number): Transform2D {
    return new Transform2D(0, 0, degrees);
  }
  static scale(x: number, y?: number): Transform2D {
    return new Transform2D(0, 0, 0, x, y ?? x);
  }

  withTranslate(x: number, y = 0): Transform2D {
    return new Transform2D(x, y, this.rotationDegrees, this.scaleX, this.scaleY, this.translateFractionX, this.translateFractionY);
  }
  withFractionalTranslate(x: number, y = 0): Transform2D {
    return new Transform2D(this.translateX, this.translateY, this.rotationDegrees, this.scaleX, this.scaleY, x, y);
  }
  withRotate(degrees: number): Transform2D {
    return new Transform2D(this.translateX, this.translateY, degrees, this.scaleX, this.scaleY, this.translateFractionX, this.translateFractionY);
  }
  withScale(uniform: number): Transform2D {
    return new Transform2D(
      this.translateX,
      this.translateY,
      this.rotationDegrees,
      uniform,
      uniform,
      this.translateFractionX,
      this.translateFractionY,
    );
  }

  /** The fractions turned into units for a box of this size (C# `Transform2D.Resolved`). */
  resolved(width: number, height: number): Transform2D {
    if (this.translateFractionX === 0 && this.translateFractionY === 0) return this;
    return new Transform2D(
      f(this.translateX + f(this.translateFractionX * width)),
      f(this.translateY + f(this.translateFractionY * height)),
      this.rotationDegrees,
      this.scaleX,
      this.scaleY,
    );
  }

  get isIdentity(): boolean {
    return (
      this.translateX === 0 && this.translateY === 0 && this.rotationDegrees === 0 &&
      this.scaleX === 1 && this.scaleY === 1 &&
      this.translateFractionX === 0 && this.translateFractionY === 0
    );
  }

  /** C# `default(Transform2D)`: a scale of nothing, where a transform built with no arguments is the identity. */
  static $zero(): Transform2D {
    return new Transform2D(0, 0, 0, 0, 0);
  }
}

export class CornerRadii {
  readonly topLeft: number;
  readonly topRight: number;
  readonly bottomRight: number;
  readonly bottomLeft: number;

  /** One argument = uniform radius (the C# `CornerRadii(float uniform)` overload); four = per corner. */
  constructor(topLeft = 0, topRight?: number, bottomRight?: number, bottomLeft?: number) {
    if (topRight === undefined) {
      this.topLeft = this.topRight = this.bottomRight = this.bottomLeft = topLeft;
    } else {
      this.topLeft = topLeft;
      this.topRight = topRight;
      this.bottomRight = bottomRight ?? 0;
      this.bottomLeft = bottomLeft ?? 0;
    }
  }

  static readonly zero = new CornerRadii();

  get isZero(): boolean {
    return this.topLeft === 0 && this.topRight === 0 && this.bottomRight === 0 && this.bottomLeft === 0;
  }

  /** Every radius less `amount`, never below 0 (C# `CornerRadii.Deflate`). */
  deflate(amount: number): CornerRadii {
    const less = (radius: number) => Math.max(0, f(radius - amount));
    return new CornerRadii(less(this.topLeft), less(this.topRight), less(this.bottomRight), less(this.bottomLeft));
  }

  /** C# `default(CornerRadii)`. */
  static $zero(): CornerRadii {
    return new CornerRadii();
  }
}

/**
 * C# `FontFile` twin: one OpenType file of a family, embedded in an assembly. The browser never reads
 * one: the server serves the files of the families it declares and writes their `@font-face` rules, so
 * this exists for a transpiled module that builds a family, a catalog's, and it refuses what C# does.
 */
export class FontFile {
  constructor(
    readonly assembly: string,
    readonly resource: string,
    readonly minWeight: number,
    readonly maxWeight: number,
    readonly italic = false,
  ) {
    if (!assembly) throw invalidArgument('A face names the assembly it is embedded in.', 'Assembly');
    if (!/\.(ttf|otf)$/i.test(resource)) throw invalidArgument('A face is an OpenType file, a .ttf or an .otf.', 'Resource');
    if (!(minWeight >= 1 && minWeight <= 1000)) throw refused('MinWeight', "A face's weights run from 1 to 1000.");
    if (!(maxWeight >= 1 && maxWeight <= 1000 && maxWeight >= minWeight))
      throw refused('MaxWeight', "A face's weights run from 1 to 1000, the lightest first.");
  }
}

/**
 * C# `FontFamily` twin: a family by name, and the files that ship it. The browser sets text in it by
 * its NAME, which is all a page needs: a family with files was declared by the server, and one with
 * none is the platform's.
 */
export class FontFamily {
  constructor(
    readonly name: string,
    readonly files: readonly FontFile[],
  ) {}

  /** The same name with the same files, as C# compares them, whichever list holds them: one of a class of the app's own is walked. */
  equals(other: unknown): boolean {
    return other instanceof FontFamily && other.name === this.name && equals([...this.files], [...other.files]);
  }

  /** The name and how many files, as C# hashes them, so families that `equals` finds equal hash alike. */
  getHashCode(): number {
    return hashCombine(this.name, [...this.files].length);
  }

  toString(): string {
    return this.name;
  }
}

/**
 * C# `TypeStop` twin: the size and the line box a style has at one factor of the person's text size
 * (`TypeScaling.Stops`). Single precision, as the C# floats are: the factors of Apple's table are
 * quotients (`14f / 17`), and the style compares them against the one it is handed.
 */
export class TypeStop {
  readonly scale: number;
  readonly size: number;
  readonly lineHeight: number;

  constructor(scale = 0, size = 0, lineHeight = 0) {
    this.scale = f(scale);
    this.size = f(size);
    this.lineHeight = f(lineHeight);
  }

  equals(other: unknown): boolean {
    return (
      other instanceof TypeStop && other.scale === this.scale && other.size === this.size && other.lineHeight === this.lineHeight
    );
  }

  /** C# `default(TypeStop)`. */
  static $zero(): TypeStop {
    return new TypeStop(0, 0, 0);
  }
}

/**
 * C# `TypeScaling` twin: how a style grows with the person's text size, as the platform's own curve
 * (`platform`, what a style that states nothing has), a growth up to a ceiling (`linear`) or a table of
 * sizes and line boxes (`stops`). It refuses what C# refuses, in the same words, and two scalings with the
 * same table are equal.
 */
export class TypeScaling {
  private constructor(
    readonly kind: TypeScalingKindValue,
    readonly growth: number,
    readonly ceiling: number | null,
    /** The stops of a table, and null for the other kinds, as in C#. */
    readonly table: readonly TypeStop[] | null,
  ) {}

  /** The platform's own curve: C# `TypeScaling.Platform`, which is also `default(TypeScaling)`. */
  static readonly platform = new TypeScaling('platform', 0, null, null);

  /** A growth of 0: the style is set at its own size at every text size (C# `TypeScaling.Fixed`). */
  static get fixed(): TypeScaling {
    return TypeScaling.linear(0, 1);
  }

  /** `min(ceiling, 1 + growth × (s − 1))` of the factor `s`, which is never read under 0.5 (C# `TypeScaling.Linear`). */
  static linear(growth: number, ceiling: number | null = null): TypeScaling {
    if (!(growth >= 0 && growth < 2))
      throw refusedSingle(
        'growth',
        growth,
        'A growth must be a finite number from 0 to under 2: a negative one shrinks the type as the text grows, and from 2 on no size is left at the smallest factor, 0.5.',
      );
    if (ceiling !== null && !(ceiling >= 1)) throw refusedSingle('ceiling', ceiling, 'A ceiling must be at least 1.');
    // No ceiling is null, as in C#: infinity is no JSON, and a theme's record that crossed holds null for it.
    return new TypeScaling('linear', f(growth), ceiling === null || ceiling === Number.POSITIVE_INFINITY ? null : f(ceiling), null);
  }

  /** A size and a line box at each of a table's factors (C# `TypeScaling.Stops`). */
  static stops(stops: readonly TypeStop[]): TypeScaling {
    // The table keeps a copy, as the C# does, made first: a list class of the app's own is walked, and has no length or place here.
    const table = stops ? [...stops] : [];
    if (table.length === 0) throw invalidArgument('A table of stops needs at least one stop.', 'stops');
    let stated = false;
    for (let i = 0; i < table.length; i++) {
      const stop = table[i];
      if (!(Number.isFinite(stop.scale) && stop.scale > 0))
        throw invalidArgument(`Stop ${i} states a factor that is not a finite number above 0.`, 'stops');
      if (!(Number.isFinite(stop.size) && stop.size > 0))
        throw invalidArgument(`Stop ${i} states a size that is not a finite number above 0.`, 'stops');
      if (!(Number.isFinite(stop.lineHeight) && stop.lineHeight > 0))
        throw invalidArgument(`Stop ${i} states a line height that is not a finite number above 0.`, 'stops');
      if (i > 0) {
        const before = table[i - 1];
        if (!(stop.scale > before.scale))
          throw invalidArgument(`The factors of the stops must strictly ascend, and stop ${i} does not.`, 'stops');
        if (stop.size < before.size)
          throw invalidArgument(`A size must not be smaller than the one before it, and stop ${i}'s is.`, 'stops');
        if (stop.lineHeight < before.lineHeight)
          throw invalidArgument(`A line height must not be smaller than the one before it, and stop ${i}'s is.`, 'stops');
      }
      if (stop.scale === 1) stated = true;
    }
    if (!stated) throw invalidArgument('The table states no size at a factor of 1.', 'stops');
    return new TypeScaling('stops', 0, null, table);
  }

  equals(other: unknown): boolean {
    return (
      other instanceof TypeScaling &&
      other.kind === this.kind &&
      other.growth === this.growth &&
      other.ceiling === this.ceiling &&
      other.table?.length === this.table?.length &&
      (this.table ?? []).every((stop, i) => stop.equals(other.table![i]))
    );
  }

  /** The text C# writes of it: `Platform`, `Linear(0.3, 1.15)` or `Stops(12)`. */
  toString(): string {
    if (this.kind === 'platform') return 'Platform';
    if (this.kind === 'stops') return `Stops(${this.table!.length})`;
    return `Linear(${singleText(this.growth)}${this.ceiling === null ? '' : `, ${singleText(this.ceiling)}`})`;
  }

  /** C# `default(TypeScaling)`: what `platform` equals, in an object of its own. */
  static $zero(): TypeScaling {
    return new TypeScaling('platform', 0, null, null);
  }
}

/**
 * C# `TypeScale` twin: the person's text size as the platform states it, the factor its body text grows
 * by and the size it sets a text of a given size at. The browser's is proportional, since `rem` is linear;
 * a test or a host states a function with `ofPlatform`.
 */
export class TypeScale {
  readonly factor: number;
  private readonly platformSize: ((size: number) => number) | null;

  private constructor(factor: number, platformSize: ((size: number) => number) | null) {
    if (!(Number.isFinite(factor) && factor > 0)) throw refusedSingle('factor', factor, 'The type scale must be a finite number above 0.');
    this.factor = f(factor);
    this.platformSize = platformSize;
  }

  /** The platform's default text size: a factor of 1 (C# `TypeScale.None`). */
  static readonly none = new TypeScale(1, null);

  static proportional(factor: number): TypeScale {
    return new TypeScale(factor, null);
  }

  static ofPlatform(factor: number, size: (size: number) => number): TypeScale {
    throwIfNull(size, 'size');
    return new TypeScale(factor, size);
  }

  /** The size the platform sets a text of `size` dp at: its own function, or the size times the factor. */
  sizeOf(size: number): number {
    return this.platformSize ? f(this.platformSize(size)) : f(size * this.factor);
  }

  equals(other: unknown): boolean {
    return other instanceof TypeScale && other.factor === this.factor && other.platformSize === this.platformSize;
  }
}

/** Positional mirror of the C# `TypeStyle(Size, LineHeight, Weight, Tracking, Scaling)` record. */
export class TypeStyle implements TypeStyleValue, Settled {
  readonly scaling: TypeScaling;
  /** In single precision, as the C# floats are: a size that crossed as text (13.6) is the single the table's stop at 1 holds. */
  readonly size: number;
  readonly lineHeight: number;
  readonly tracking: number;

  constructor(
    size: number,
    lineHeight: number,
    readonly weight: string | number,
    tracking = 0,
    scaling: TypeScaling = TypeScaling.platform,
    /** The MONOSPACED face — code, keys, versions (C# `TypeStyle.Mono`). */
    readonly mono = false,
    /** The SLANTED cut — an AXIS, so it composes with weight and mono (C# `TypeStyle.Italic`). */
    readonly italic = false,
    /** The FACE (C# `TypeStyle.Family`), or undefined for the platform's own. */
    readonly family: FontFamily | undefined = undefined,
  ) {
    size = f(size);
    lineHeight = f(lineHeight);
    this.size = size;
    this.lineHeight = lineHeight;
    this.tracking = f(tracking);
    this.scaling = scaling;
    this.$settle(this);
  }

  /**
   * The refusal of the C# `Scaling` init accessor: a table's stop at a factor of 1 is the style's own size and line box. It
   * runs where a scaling is set, so a `with` that sets the size alone goes through and the table goes on saying the old one.
   */
  $settle(set?: object): void {
    if (!set || !('scaling' in set)) return;
    const stop = this.scaling.table?.find((candidate) => candidate.scale === 1);
    if (!stop || (stop.size === this.size && stop.lineHeight === this.lineHeight)) return;
    throw invalidArgument(
      `The table's stop at a factor of 1 is ${singleText(stop.size)} on ${singleText(stop.lineHeight)}, and the style is ${singleText(this.size)} on ${singleText(this.lineHeight)}: a style's own size is its size at the platform's default text size.`,
      'Scaling',
    );
  }

  /**
   * The same style at another SIZE, with the line box following the ratio — the C# twin of
   * `TypeStyle.WithSize`. Patching only the size leaves a bigger glyph in the old box, which is
   * how a descender ends up outside its line. A table of stops grows with the size: each stop scales by
   * the ratio, and the stop at a factor of 1 is the new size and line box.
   */
  withSize(size: number): TypeStyle {
    size = f(size);
    const lineHeight = this.size <= 0 ? this.lineHeight : f(dotnetRound(f(f(f(this.lineHeight * size) / this.size) * 2)) / 2);
    let scaling = this.scaling;
    if (this.size > 0 && scaling.table) {
      // Every stop scales as the stop at a factor of 1 does (C# twin): its line box rounded to the half dp, so a flat row
      // stays flat, and a stop of the style's own size takes the new size itself, which `size * ratio` can miss by a unit
      // in the last place; neither is ever below the one before it.
      const ratio = f(size / this.size);
      const table: TypeStop[] = [];
      let previous: TypeStop | null = null;
      for (const stop of scaling.table) {
        let stopSize = stop.size === this.size ? size : f(stop.size * ratio);
        let stopLine = f(dotnetRound(f(f(f(stop.lineHeight * size) / this.size) * 2)) / 2);
        if (previous) {
          stopSize = Math.max(stopSize, previous.size);
          stopLine = Math.max(stopLine, previous.lineHeight);
        }
        previous = new TypeStop(stop.scale, stopSize, stopLine);
        table.push(previous);
      }
      scaling = TypeScaling.stops(table);
    }
    return new TypeStyle(
      size,
      lineHeight,
      this.weight,
      this.tracking,
      scaling,
      this.mono,
      this.italic,
      // The face survives a resize. Dropping it here is invisible until a control that resizes its
      // own label — SegmentedControl, Stepper — comes out in the system face beside siblings that
      // did not resize and kept the brand's.
      this.family,
    );
  }

  /**
   * The same style with the size and the line box of its table's stop at a factor of 1, whose stops are
   * the ones given — the C# twin of `TypeStyle.WithStops`.
   */
  withStops(stops: readonly TypeStop[]): TypeStyle {
    const scaling = TypeScaling.stops(stops);
    const own = scaling.table!.find((stop) => stop.scale === 1)!;
    return new TypeStyle(own.size, own.lineHeight, this.weight, this.tracking, scaling, this.mono, this.italic, this.family);
  }

  /**
   * A size that follows the window (C# `TypeStyle.Fluid`), or null for a size in dp. Not a
   * constructor parameter because it is not one in C#: an init property, set by `withFluidSize`
   * or a `with`, and dropped by `withSize` — a size given there is a size in dp.
   */
  readonly fluid: FluidSize | null = null;

  /** C# `TypeStyle.WithFluidSize` twin: `clamp(min, Nvw, max)`, the line box at the style's ratio. */
  withFluidSize(min: number, percentOfWindow: number, max: number): TypeStyle {
    if (this.scaling.kind === 'stops')
      throw exception('System.InvalidOperationException', 'A style that grows by stops states its own sizes, and a size that follows the window cannot state others.');
    // The C# refusals, word for word: an infinite one is `Infinityvw` or `Infinitypx`.
    if (!(min > 0) || !Number.isFinite(min)) throw refused('min', 'A fluid size needs a positive, finite floor.');
    if (!(percentOfWindow > 0) || !Number.isFinite(percentOfWindow))
      throw refused('percentOfWindow', 'A fluid size needs a positive, finite share of the window.');
    if (!(max >= min) || !Number.isFinite(max)) throw refused('max', "A fluid size's ceiling must be finite and not under its floor.");
    // The ceiling keeps the EXACT ratios (C# twin): the web writes them unitless and in em, and
    // atWindow rounds once, at the size it resolves to.
    // In single precision, each operation rounded as C# rounds it: a double here leaves a value a bit
    // away from the server's, and that bit can change a ratio's last printed digit on hydration.
    const ratio = (value: number) => (this.size > 0 ? Math.fround(Math.fround(value * max) / this.size) : value);
    return Object.assign(
      new TypeStyle(max, ratio(this.lineHeight), this.weight, ratio(this.tracking), this.scaling, this.mono, this.italic, this.family),
      { fluid: new FluidSize(min, percentOfWindow, max) },
    );
  }

  /**
   * C# `TypeStyle.AtWindow` twin: the fluid size resolved at a window `windowWidth` dp wide, between its
   * floor and its ceiling each grown as the style grows a size of that many dp. The answer is a style whose
   * scaling is `fixed`, already grown, so the text service that sets it does not grow it a second time.
   */
  atWindow(windowWidth: number, scale: TypeScale): TypeStyle {
    const fluid = this.fluid;
    if (!fluid || this.size <= 0) return this;
    const grown = (size: number) => Object.assign(new TypeStyle(size, this.lineHeight, this.weight, this.tracking, this.scaling), { fluid: null }).scaledSize(scale);
    const floor = grown(fluid.min);
    const ceiling = grown(fluid.max);
    const share = Math.fround(Math.fround(windowWidth * fluid.percentOfWindow) / 100);
    const size = Math.min(Math.max(share, floor), ceiling);
    // The line box and the tracking keep their ratio to the size, whatever the scaling (C# twin).
    return new TypeStyle(
      size,
      Math.fround(Math.fround(this.lineHeight * size) / this.size),
      this.weight,
      Math.fround(Math.fround(this.tracking * size) / this.size),
      TypeScaling.fixed,
      this.mono,
      this.italic,
      this.family,
    );
  }

  /**
   * A style as the runtime holds one from a node's plain `styleOverride`: the style itself, or one built from the
   * members that arrived, in single precision as C# holds them, and the platform's own curve where none says otherwise.
   */
  static from(value: TypeStyleValue): TypeStyle {
    if (value instanceof TypeStyle) return value;
    return new TypeStyle(f(value.size), f(value.lineHeight), value.weight, f(value.tracking), value.scaling ?? TypeScaling.platform);
  }

  /** A style from a SIZE alone, with the typographic default line box (1.25×). */
  static ofSize(size: number, weight: string | number, tracking: number, scaling: TypeScaling): TypeStyle {
    return new TypeStyle(size, dotnetRound(size * 1.25 * 2) / 2, weight, tracking, scaling);
  }

  /** The size under the person's text size: the C# twin of `TypeStyle.ScaledSize`. */
  scaledSize(scale: TypeScale): number {
    return typeStyleAt(this, scale).size;
  }

  /** The line box under the person's text size: the C# twin of `TypeStyle.ScaledLineHeight`. */
  scaledLineHeight(scale: TypeScale): number {
    return typeStyleAt(this, scale).lineHeight;
  }

  /** The letter spacing under the person's text size: the C# twin of `TypeStyle.ScaledTracking`. */
  scaledTracking(scale: TypeScale): number {
    return typeStyleAt(this, scale).tracking;
  }

  /** C# `default(TypeStyle)`: every number 0, the weight that names no `FontWeight` among them. */
  static $zero(): TypeStyle {
    return new TypeStyle(0, 0, 0, 0, TypeScaling.$zero());
  }
}

/**
 * The one resolution, as C#'s `TypeStyle.Resolve` computes it, for a style as the runtime holds it (a `TypeStyle`, or a node's
 * plain `styleOverride`, whose absent scaling is the platform's), in the single precision it computes in:
 * the platform's own size with the line box and the tracking at the style's ratio, a linear growth whose
 * factor is never read under 0.5 nor over the ceiling, and the straight line between two stops. No step.
 */
export function typeStyleAt(style: TypeStyleValue, scale: TypeScale): { size: number; lineHeight: number; tracking: number } {
  const { size, lineHeight } = style;
  const tracking = style.tracking ?? 0;
  const scaling = style.scaling ?? TypeScaling.platform;
  if (size <= 0) return { size, lineHeight, tracking };
  if (scaling.kind === 'linear') {
    const k = Math.min(scaling.ceiling ?? Number.POSITIVE_INFINITY, f(1 + f(scaling.growth * f(Math.max(scale.factor, 0.5) - 1))));
    return { size: f(size * k), lineHeight: f(lineHeight * k), tracking: f(tracking) };
  }
  if (scaling.table) {
    const stops = scaling.table;
    const factor = scale.factor;
    let at: { size: number; lineHeight: number };
    const first = stops[0];
    const last = stops[stops.length - 1];
    if (factor <= first.scale) at = first;
    else if (factor >= last.scale) at = last;
    else {
      let i = 0;
      while (stops[i + 1].scale <= factor) i++;
      const from = stops[i];
      if (factor === from.scale) at = from;
      else {
        const to = stops[i + 1];
        const t = f(f(factor - from.scale) / f(to.scale - from.scale));
        at = {
          size: f(from.size + f(f(to.size - from.size) * t)),
          lineHeight: f(from.lineHeight + f(f(to.lineHeight - from.lineHeight) * t)),
        };
      }
    }
    return { size: at.size, lineHeight: at.lineHeight, tracking: f(f(tracking * at.size) / size) };
  }
  const platform = scale.sizeOf(size);
  return { size: platform, lineHeight: f(f(lineHeight * platform) / size), tracking: f(f(tracking * platform) / size) };
}

/**
 * C# `FluidSize` twin: `percentOfWindow` percent of the window's width, between `min` and `max` dp
 * — CSS's `clamp(min, Nvw, max)`.
 */
export class FluidSize {
  constructor(
    readonly min: number,
    readonly percentOfWindow: number,
    readonly max: number,
  ) {}

  /** The size at a window `windowWidth` dp wide. */
  at(windowWidth: number): number {
    // Single precision, as C#'s `windowWidth * PercentOfWindow / 100f`: 1000 × 4.2f is 42 there.
    const share = Math.fround(Math.fround(windowWidth * this.percentOfWindow) / 100);
    return Math.min(Math.max(share, this.min), this.max);
  }

  /** C# `default(FluidSize)`. */
  static $zero(): FluidSize {
    return new FluidSize(0, 0, 0);
  }
}

/** The five sub-tokens of an interactive variant (spec §01). */
export class VariantColors {
  constructor(
    readonly base: ColorToken,
    readonly onBase: ColorToken,
    readonly pressed: ColorToken,
    readonly subtle: ColorToken,
    readonly onSubtle: ColorToken,
  ) {}

  /** The DERIVED §10 hover fill for a filled control: midpoint of base → pressed. Derived, never
   * a sixth slot — mirrors C# `VariantColors.Hover`. */
  get hover(): ColorToken {
    return this.base.midpointWith(this.pressed);
  }

  /** C# `default(VariantColors)`. */
  static $zero(): VariantColors {
    return new VariantColors(NO_COLOR, NO_COLOR, NO_COLOR, NO_COLOR, NO_COLOR);
  }
}

/** One side of a border (#712): the C# `BorderSide` record struct. */
export class BorderSide implements Settled {
  constructor(
    readonly width = 0,
    readonly color: ColorToken = NO_COLOR,
    readonly line: BorderLineValue = 'solid',
  ) {
    this.$settle();
  }

  /** C# `default(BorderSide)`. */
  static readonly $zero = (): BorderSide => new BorderSide();

  /** C# `BorderSide.Width`'s init accessor: zero or more, held as the C# `float` holds it. */
  $settle(): void {
    if (!Number.isFinite(this.width) || this.width < 0) {
      throw refusedSingle('Width', this.width, "A border's width is zero or more.");
    }
    (this as { width: number }).width = f(this.width);
  }

  /** Whether it has no width, so there is nothing to draw. */
  get isNone(): boolean {
    return this.width === 0;
  }

  /** C#'s record equality. */
  equals(other: unknown): boolean {
    return sameSide(this, other);
  }
}

/**
 * A box's border as its author states it (#712): the C# `Border` record struct, four sides, start, top, end and bottom,
 * where it sits against the box's edge and whether it is drawn over the box.
 */
export class Border extends FourSides<BorderSide, ColorToken> {
  static readonly $side = BorderSide;

  /** C# `default(Border)`. */
  static readonly $zero = (): Border => new Border();

  /** C# `Border.Only(sides, width, color, line)`: `sides` alone, a number of the `BorderSides` flags. */
  static only(sides: number, width: number, color: ColorToken, line: BorderLineValue = 'solid'): Border {
    const side = width === 0 ? new BorderSide() : new BorderSide(width, color, line);
    const none = new BorderSide();
    // BorderSides: Top 1, End 2, Bottom 4, Start 8.
    return new Border(
      (sides & 8) !== 0 ? side : none,
      (sides & 1) !== 0 ? side : none,
      (sides & 2) !== 0 ? side : none,
      (sides & 4) !== 0 ? side : none,
    );
  }

  /** C# `Room`: the part of each side inside the box's edge, which the box keeps out of its content. */
  get room(): ResolvedInsets {
    const inside = this.overlay ? 0 : this.align === 'center' ? 0.5 : this.align === 'outside' ? 0 : 1;
    return new ResolvedInsets(
      Math.fround(this.start.width * inside),
      Math.fround(this.top.width * inside),
      Math.fround(this.end.width * inside),
      Math.fround(this.bottom.width * inside),
    );
  }

  /** C# `WithColor`: the same border in `color`, a side of no width left none. */
  withColor(color: ColorToken): Border {
    return this.mapped(Border, (side) => (side.isNone ? side : new BorderSide(side.width, color, side.line)));
  }
}

/** One shadow of a box as its author states it (#2482): the C# `ShadowSpec` record struct. */
export class ShadowSpec {
  /** Whether the shadow is inside the box rather than cast outside it (C# `Inner`, set by an initializer or a `with`). */
  readonly inner: boolean = false;

  constructor(
    readonly offsetX = 0,
    readonly offsetY = 0,
    readonly blur = 0,
    readonly spread = 0,
    readonly color: ColorToken = NO_COLOR,
  ) {}

  /** Whether it has no offset, no blur and no spread, so there is nothing to draw. */
  get isNone(): boolean {
    return this.offsetX === 0 && this.offsetY === 0 && this.blur === 0 && this.spread === 0;
  }

  /** C# `default(ShadowSpec)`. */
  static $zero(): ShadowSpec {
    return new ShadowSpec();
  }
}

/**
 * One record of a theme's values: the record itself, once it is one, and before that the payload the server wrote
 * for it under its type's full name, which the first read revives with the record's twin. Shared by every set laid
 * over the one the bridge built, so a payload is revived once whichever layer reads it.
 */
interface ThemeValue {
  readonly name?: string;
  record?: object;
  readonly payload?: unknown;
}

/**
 * C# `ThemeValues` twin: the records a theme carries beyond the members every theme answers, one of each type, in
 * the order given (#2464). Built by an app's code with `of` and laid over with `with`, as in C#; and by the theme
 * bridge from the JSON the server wrote, where a record is a payload under its type's full name until a read names
 * its twin. `get(name, Twin)` is the read eqc lowers `Values.Get<T>()` to, with the record's full name and its
 * twin, since a type argument does not reach JavaScript; `AppThemeExtensions.value` is `Value<T>()`.
 */
export class ThemeValues {
  private constructor(private readonly entries: readonly ThemeValue[]) {}

  /** C# `ThemeValues.None`: the set with no record. */
  static readonly none: ThemeValues = new ThemeValues([]);

  /** C# `ThemeValues.Of`. */
  static of(records: readonly object[]): ThemeValues {
    refuse(records);
    return records.length === 0 ? ThemeValues.none : new ThemeValues(records.map((record) => ({ record })));
  }

  /** The set the theme bridge writes: each payload under its type's full name, revived on its first read. */
  static fromPayloads(payloads: Readonly<Record<string, unknown>>): ThemeValues {
    const entries = Object.keys(payloads).map((name) => ({ name, payload: payloads[name] }));
    return entries.length === 0 ? ThemeValues.none : new ThemeValues(entries);
  }

  /** C# `All`: every record in the order given, a payload no read has revived yet as the server wrote it. */
  get all(): readonly unknown[] {
    return this.entries.map((entry) => entry.record ?? entry.payload);
  }

  /**
   * C# `Get<T>()`: the record whose twin is `Twin`, or the payload written under `name` revived by it, kept so a
   * second read answers the same instance; null when the set holds neither. A record found by its own class, as C#
   * finds it by its own type; the last one answers, which is the one a subtree laid over a payload never read.
   */
  get(name: string, Twin: HydratableConstructor): object | null {
    for (let i = this.entries.length - 1; i >= 0; i--) {
      const entry = this.entries[i];
      if (entry.record !== undefined) {
        if (entry.record.constructor === Twin) return entry.record;
        continue;
      }
      if (entry.name === name) {
        entry.record = hydrate(entry.payload, Twin) as object;
        return entry.record;
      }
    }
    return null;
  }

  /**
   * C# `With`: this set with `records` laid over it, each replacing the record of its class where that one stood, a
   * record of a class it does not hold added after the rest. A set never changes: this answers a new one.
   */
  with(records: readonly object[]): ThemeValues {
    refuse(records);
    if (records.length === 0) return this;
    const laid = [...this.entries];
    for (const record of records) {
      const at = laid.findIndex((entry) => entry.record !== undefined && entry.record.constructor === record.constructor);
      if (at >= 0) laid[at] = { record };
      else laid.push({ record });
    }
    return new ThemeValues(laid);
  }
}

/**
 * Whether a value C# hands over as `object` is of a value type, as far as the browser tells: a box, a number, a bool
 * and a long are, a struct the compiler wrote carries its zero, and a string is not.
 */
function isOfAValueType(value: unknown): boolean {
  if (typeof value === 'string' || typeof value === 'function') return false;
  if (typeof value !== 'object' || value instanceof Boxed) return true;
  return typeof ((value as object).constructor as { $zero?: unknown }).$zero === 'function';
}

/**
 * `GetType().Name`, as far as the browser tells it. A bundle renames a class, and the text of a record or of a vocabulary
 * value still begins with the name C# gave it.
 */
function typeNameOf(value: unknown): string {
  if (value instanceof Boxed) return shortName(value.type);
  return /^(\w+) \{/.exec(String(value))?.[1] ?? shortName(heldType(value));
}

/** The last part of a type's full name. */
function shortName(name: string): string {
  return name.slice(Math.max(name.lastIndexOf('.'), name.lastIndexOf('+')) + 1);
}

/** C# `ThemeValues`' refusals, in its words: a null, a value that is no record, and two records of one class. */
function refuse(records: readonly unknown[]): void {
  if (records == null) throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'records')");
  const seen = new Set<unknown>();
  records.forEach((record, i) => {
    if (record == null)
      throw exception('System.ArgumentException', `A theme's value is a record, and the one at position ${i} is null. (Parameter 'records')`);
    if (isOfAValueType(record))
      throw exception(
        'System.ArgumentException',
        `A theme's value is a record of reference type, and ${typeNameOf(record)} is a value type: declare it as a record class, so a subtree can lay its own over it. (Parameter 'records')`,
      );
    const type = (record as object).constructor;
    if (seen.has(type)) {
      const name = typeNameOf(record);
      throw exception(
        'System.ArgumentException',
        `A theme carries one ${name}, and ${name} was given twice: a record is keyed by its type. (Parameter 'records')`,
      );
    }
    seen.add(type);
  });
}

/**
 * The theme contract transpiled components read through `context.theme` — the camelCase mirror of
 * `eQuantic.UI.Primitives.IAppTheme`. Variants/roles arrive as camelCase member-name strings (the
 * enum lowering). The values live in `design-system.generated.ts` — never hand-written.
 */
export interface AppTheme {
  background: ColorToken;
  surface: ColorToken;
  surfaceSubtle: ColorToken;
  surfaceHighlight: ColorToken;
  border: ColorToken;
  borderStrong: ColorToken;
  textPrimary: ColorToken;
  textSecondary: ColorToken;
  textMuted: ColorToken;
  textInverse: ColorToken;
  focusRing: ColorToken;
  linkColor: ColorToken;
  scrim: ColorToken;
  /** The wash behind selected text (C# `IAppTheme.Selection`). */
  selection: ColorToken;
  /** The selected text's colour (C# `IAppTheme.OnSelection`), or undefined for its own. */
  onSelection?: ColorToken | null;
  /** An empty field's placeholder (C# `IAppTheme.Placeholder`). */
  placeholder: ColorToken;
  /** A scrollbar's thumb (C# `IAppTheme.ScrollbarThumb`). */
  scrollbarThumb: ColorToken;
  /** A scrollbar's track (C# `IAppTheme.ScrollbarTrack`). */
  scrollbarTrack: ColorToken;
  /** The colours a chart draws DATA with (C# `IAppTheme.Data`): series, sequential, diverging, other, status. */
  data: DataPalette;
  /** The records the theme carries beyond these members (C# `IAppTheme.Values`), `ThemeValues.none` for none. */
  values: ThemeValues;
  /** The spreadsheet's slot (C# `IAppTheme.Sheet`), absent or null for its own colours. */
  sheet?: SheetTheme | null;
  /** The control ladder (C# `IAppTheme.Controls`), absent or null for `Sizing`'s. */
  controls: ControlsTheme | null;
  /** The Button's slot (C# `IAppTheme.Button`), absent or null for its own defaults. */
  button?: ButtonTheme | null;
  /** The IconButton's slot (C# `IAppTheme.IconButton`), absent or null for its own defaults. */
  iconButton?: IconButtonTheme | null;
  /** The fields' slot (C# `IAppTheme.Input`), absent or null for their own defaults. */
  input?: InputTheme | null;
  /** The selection controls' slot (C# `IAppTheme.SelectionControls`), absent or null for their own defaults. */
  selectionControls?: SelectionControlsTheme | null;
  /** The segmented controls' slot (C# `IAppTheme.Segmented`), absent or null for their own defaults. */
  segmented?: SegmentedTheme | null;
  /** The Chip's slot (C# `IAppTheme.Chip`), absent or null for its own defaults. */
  chip?: ChipTheme | null;
  /** The modal surfaces' slot: Dialog, BottomSheet and Drawer (C# `IAppTheme.Modal`). */
  modal?: ModalTheme | null;
  /** The menus' slot: Popover, Menu and Tooltip (C# `IAppTheme.Menu`). */
  menu?: MenuTheme | null;
  /** The notices' slot: Toast, Banner and CookieConsent (C# `IAppTheme.Notice`). */
  notice?: NoticeTheme | null;
  /** The progress slot: ProgressBar, PullToRefresh and Skeleton (C# `IAppTheme.Progress`). */
  progress?: ProgressTheme | null;
  /** The Card's slot (C# `IAppTheme.Card`). */
  card?: CardTheme | null;
  /** The navigation family's slot (C# `IAppTheme.Navigation`), absent or null for each component's own defaults. */
  navigation?: NavigationTheme | null;
  /** The list family's slot (C# `IAppTheme.List`), absent or null for each component's own defaults. */
  list?: ListTheme | null;
  /** The table family's slot (C# `IAppTheme.Table`), absent or null for each component's own defaults. */
  table?: TableTheme | null;
  /** The badge family's slot (C# `IAppTheme.Badge`), absent or null for each component's own defaults. */
  badge?: BadgeTheme | null;
  /** The calendar family's slot (C# `IAppTheme.Calendar`), absent or null for each component's own defaults. */
  calendar?: CalendarTheme | null;
  /** The rendered document's slot (C# `IAppTheme.Markdown`), absent or null for each component's own defaults. */
  markdown?: MarkdownTheme | null;
  /** The look of an item carried in a sortable list (#1602); null, `SortPlacement`'s defaults. */
  sortable?: SortableTheme | null;
  disabledOpacity: number;
  /**
   * What the spacing steps mean in this theme (C# `IAppTheme.Spacing`), the 4dp grid for a theme that states no other.
   * Always carried: the generated theme and the bridge's say it, and an app theme's twin answers the default through
   * `IAppTheme.spacing`, so transpiled `context.Theme.Spacing` (`context.theme.spacing`) never reads undefined.
   */
  spacing: SpaceScale;
  /** How this theme times the movements it has a role for (C# `IAppTheme.MotionRoles`), always carried as `spacing` is. */
  motionRoles: MotionRoles;
  /**
   * The face this theme sets CODE in (C# `IAppTheme.MonoFamily`), or undefined for the platform's
   * own fixed-pitch face. Here because a component may read it: `IAppTheme` is vocabulary, so a
   * property the server answers and the client does not is the hydration hole `[ServerOnly]` and
   * EQ2010 exist to close — and a theme property is better carried than fenced.
   */
  monoFamily?: FontFamily;
  /** The face this theme sets TEXT in (C# `IAppTheme.TextFamily`), or undefined for the platform's own. */
  textFamily?: FontFamily;
  colors(variant: string): VariantColors;
  type(role: string): TypeStyle;
  elevation(level: number): ShadowSpec[];
  shape(scale: string): number;
  /** Syntax ink for one code token kind (C# `IAppTheme.Code`). */
  code(kind: string): ColorToken;
}

/**
 * C# `IAppTheme.Code`'s default derivation, twin for twin: the mapping is chosen for READING —
 * comments recede to the muted tier, strings and numbers take the two calm variants, keywords take
 * the primary accent, and separating punctuation stays quieter than the code it separates. Every
 * AppTheme producer (the generated default and the SSR bridge) implements `code` through this one
 * function, so a custom palette crossing the bridge inherits it for free.
 */
export function codeTokenColor(theme: AppTheme, kind: string): ColorToken {
  switch (kind) {
    case 'keyword':
      return theme.colors('primary').base;
    case 'type':
      return theme.colors('info').base;
    case 'string':
      return theme.colors('success').base;
    case 'number':
      return theme.colors('warning').base;
    case 'comment':
      return theme.textMuted;
    case 'function':
      return theme.colors('tertiary').base;
    case 'attribute':
      return theme.colors('warning').onSubtle;
    case 'property':
      return theme.colors('info').onSubtle;
    case 'constant':
      return theme.colors('destructive').base;
    case 'parameter':
      return theme.colors('primary').onSubtle;
    case 'operator':
    case 'punctuation':
      return theme.textSecondary;
    default:
      return theme.textPrimary;
  }
}

/**
 * A `FontWeight` as CSS writes it. The enum lowers to its camelCase MEMBER NAME (`'semiBold'`), and
 * a name is not a weight anywhere CSS parses one: `ctx.font = "regular 11.5px ui-monospace"` is an
 * invalid shorthand, which a canvas answers by silently keeping `10px sans-serif` — so a code
 * editor measuring its column width got the advance of a proportional face at the wrong size, and
 * placed its caret four characters from where the text actually was.
 */
export function cssFontWeight(weight: string | number | undefined): number {
  if (typeof weight === 'number') return weight;
  // The number of each name is generated from the C# enum (FontWeightNumbers): a switch written here
  // by hand drew the four weights appended to it at 400 (#1082). No weight, or a name that is none, is
  // the regular weight.
  return weight !== undefined && Object.prototype.hasOwnProperty.call(FontWeightNumbers, weight)
    ? FontWeightNumbers[weight as FontWeightValue]
    : FontWeightNumbers.regular;
}

/**
 * Twin of C# `FaceName.IsWellFormed`. What may be spelled as a font family — asked before a family
 * is embedded, because a family is the only free-form text the style pipeline carries.
 *
 * A PREDICATE rather than an escaper, and deliberately: the family lands inside a `<style>` element
 * and inside JSON in a `<script>` element, and neither a CSS string nor a JSON string neutralises
 * `</style>` or `</script>` for the HTML parser — that needs a CSS hex escape in one context and a
 * `\u003c` in the other. Two emitters in two languages reproducing two escape grammars identically
 * is the divergence this repo's cross-pins exist to catch. One rule, both sides hold it.
 *
 * The rule must match the C# character for character: SSR emits from there and hydration from here,
 * so a family one side accepts and the other rejects is a hydration mismatch.
 */
export function isWellFormedFace(family: string | null | undefined): family is string {
  // `null` as well as `undefined`: C# `Family` is nullable and an explicitly supplied default
  // crosses the wire AS null, so a predicate that only guarded `undefined` would throw on
  // `family.length` in the middle of hydration — an unnamed face is the documented default, not an
  // error.
  if (family === null || family === undefined) return false;
  if (family.length === 0 || family.length > 128) return false;
  if (family[0] === ' ' || family[family.length - 1] === ' ') return false;
  // Unicode letters and digits, so a CJK or Cyrillic family passes; the punctuation is what real
  // families use, and nothing that means anything to CSS, JSON or HTML.
  return /^[\p{L}\p{Nd} \-_.+]+$/u.test(family);
}

/**
 * The twin of C# `FaceName`, under its own name — eqc routes the whole `eQuantic.UI.Primitives`
 * namespace to `@equantic/runtime`, so a transpiled component writing `FaceName.IsWellFormed(x)`
 * resolves here.
 */
export const FaceName = {
  isWellFormed: isWellFormedFace,
};

/**
 * Mirror of the C# `TableOffset`: how far a table viewport has scrolled its grid, across and down. In
 * DOUBLES, unlike `Point`: the bottom of Excel's grid is 29 million points down, past what a float
 * holds exactly, so nothing here rounds to a single.
 */
export class TableOffset {
  readonly across: number;
  readonly down: number;

  constructor(across = 0, down = 0) {
    this.across = across;
    this.down = down;
  }

  static readonly zero = new TableOffset(0, 0);

  /** C# `default(TableOffset)`. */
  static $zero(): TableOffset {
    return new TableOffset();
  }
}

/** Mirror of the C# `SurfaceRoom`: the window around a surface, and the part of the surface in sight, both in the
 * surface's own coordinates. */
export class SurfaceRoom {
  readonly window: Rect;
  readonly shown: Rect;

  constructor(window = new Rect(), shown = new Rect()) {
    this.window = window;
    this.shown = shown;
  }

  /** C# `default(SurfaceRoom)`. */
  static $zero(): SurfaceRoom {
    return new SurfaceRoom();
  }
}

/** Mirror of the C# `TableRange`: a rectangle of cells, from a row and a column, over rows and
 * columns. Given a row and a column it covers that one cell, as the C# parameters' defaults say. */
export class TableRange {
  readonly row: number;
  readonly column: number;
  readonly rows: number;
  readonly columns: number;

  constructor(row?: number, column?: number, rows?: number, columns?: number) {
    const bare = row === undefined && column === undefined;
    this.row = row ?? 0;
    this.column = column ?? 0;
    this.rows = rows ?? (bare ? 0 : 1);
    this.columns = columns ?? (bare ? 0 : 1);
  }

  get lastRow(): number {
    return this.row + this.rows - 1;
  }

  get lastColumn(): number {
    return this.column + this.columns - 1;
  }

  /** C# `default(TableRange)`. */
  static $zero(): TableRange {
    return new TableRange();
  }
}

/** Mirror of the C# `SortDrop` (#1535): where a carried item lands, the item's id, the list it left and the
 * one it lands in, and its position there counted without it; `into` names the item it lands inside, in a
 * list that nests. */
export class SortDrop {
  readonly item: string;
  readonly from: string;
  readonly to: string;
  readonly index: number;
  readonly into: string | null = null;
  /** The depth the carried item takes, in a list whose items have depths (C# `SortDrop.Depth`, #1594). */
  readonly depth: number | null = null;

  constructor(
    item = '',
    from = '',
    to = '',
    index = 0,
  ) {
    this.item = item;
    this.from = from;
    this.to = to;
    this.index = index;
  }
}

/** Mirror of the C# `SortAnnouncements` (#1564): what a reader hears while a sortable list's item is sorted by the
 * keyboard, the instructions and each step's words with their numbered holes (`SortWords.fill` fills them). */
export class SortAnnouncements {
  readonly instructions: string;
  readonly pickedUp: string;
  readonly moved: string;
  readonly movedInto: string;
  readonly refused: string;
  readonly dropped: string;
  readonly droppedInto: string;
  readonly putBack: string;

  constructor(
    instructions = '',
    pickedUp = '',
    moved = '',
    movedInto = '',
    refused = '',
    dropped = '',
    droppedInto = '',
    putBack = '',
  ) {
    this.instructions = instructions;
    this.pickedUp = pickedUp;
    this.moved = moved;
    this.movedInto = movedInto;
    this.refused = refused;
    this.dropped = dropped;
    this.droppedInto = droppedInto;
    this.putBack = putBack;
  }
}

/** Mirror of the C# `ZoneDrop` (#2117): where an item carried over a zone lands, the item's id, the zone it left and
 * the one it lands in, and where in it: its top-start corner from the zone's top and reading start, snapped to the
 * zone's steps (`position`), and the pointer, unsnapped (`pointer`). */
export class ZoneDrop {
  readonly item: string;
  readonly from: string;
  readonly to: string;
  readonly position: Point;
  /** The pointer in the zone's coordinates, unsnapped; under the keyboard, the item's centre (C# `ZoneDrop.Pointer`). */
  readonly pointer: Point = Point.zero;

  constructor(
    item = '',
    from = '',
    to = '',
    position: Point = Point.zero,
  ) {
    this.item = item;
    this.from = from;
    this.to = to;
    this.position = position;
  }
}

/** Mirror of the C# `ZoneAnnouncements` (#2117): what a reader hears while an item is carried over a zone by the
 * keyboard, the instructions and each step's words with their numbered holes (`SortWords.fill` fills them). */
export class ZoneAnnouncements {
  readonly instructions: string;
  readonly pickedUp: string;
  readonly moved: string;
  readonly refused: string;
  readonly dropped: string;
  readonly putBack: string;

  constructor(instructions = '', pickedUp = '', moved = '', refused = '', dropped = '', putBack = '') {
    this.instructions = instructions;
    this.pickedUp = pickedUp;
    this.moved = moved;
    this.refused = refused;
    this.dropped = dropped;
    this.putBack = putBack;
  }
}

/** Mirror of the C# `TreePlace`: where one item of a tree stands, its level and its position among its
 * siblings of how many, all from one. */
export class TreePlace {
  readonly level: number;
  readonly positionInSet: number;
  readonly sizeOfSet: number;

  constructor(level = 0, positionInSet = 0, sizeOfSet = 0) {
    this.level = level;
    this.positionInSet = positionInSet;
    this.sizeOfSet = sizeOfSet;
  }

  /** C# `default(TreePlace)`. */
  static $zero(): TreePlace {
    return new TreePlace();
  }
}

/** Mirror of the C# `TableScrollRequest`: an offset to go to or a range to reveal, honoured once per
 * version. */
export class TableScrollRequest {
  readonly version: number;
  readonly offset: TableOffset | null = null;
  readonly reveal: TableRange | null = null;

  constructor(version = 0) {
    this.version = version;
  }
}

/** Mirror of the C# `TextReading` (#1333): the text a screen reader hears a surface hold as its field's
 * value, and the selection in it, its anchor and its focus, in UTF-16 code units of that text. A code
 * surface's model answers one, and the door writes it. */
export class TextReading {
  readonly text: string;
  readonly anchor: number;
  readonly focus: number;

  constructor(text = '', anchor = 0, focus = 0) {
    this.text = text;
    this.anchor = anchor;
    this.focus = focus;
  }

  /** C# `default(TextReading)`: no text, a null as every string of a zero is. */
  static $zero(): TextReading {
    return new TextReading(null!, 0, 0);
  }
}

/**
 * Mirror of the C# `TextEditingValue` (#1966): a text field's state, its text, its selection (the end that stays and
 * the caret) and the composition in it, Flutter's names. A text entry's formatter answers one after each edit.
 */
export class TextEditingValue {
  readonly text: string;
  readonly selectionBase: number;
  readonly selectionExtent: number;
  readonly composingStart: number;
  readonly composingEnd: number;

  constructor(text = '', selectionBase = 0, selectionExtent = 0, composingStart = -1, composingEnd = -1) {
    this.text = text;
    this.selectionBase = selectionBase;
    this.selectionExtent = selectionExtent;
    this.composingStart = composingStart;
    this.composingEnd = composingEnd;
  }

  /** The selection's low end. */
  get selectionStart(): number {
    return Math.min(this.selectionBase, this.selectionExtent);
  }

  /** The selection's high end; equal to `selectionStart` for a caret. */
  get selectionEnd(): number {
    return Math.max(this.selectionBase, this.selectionExtent);
  }

  /** Whether a composition is marked: a range with something in it, inside the text. */
  get hasComposing(): boolean {
    return this.composingStart >= 0 && this.composingEnd > this.composingStart && this.composingEnd <= this.text.length;
  }

  /** The text with the caret at `caret` and nothing composed. */
  static collapsed(text: string, caret: number): TextEditingValue {
    return new TextEditingValue(text, caret, caret);
  }

  /** C# `default(TextEditingValue)`: no text, and the composition from 0 to 0, which is none. */
  static $zero(): TextEditingValue {
    return new TextEditingValue(null!, 0, 0, 0, 0);
  }
}

/**
 * Mirror of the C# `TextEdit` (#1966): an edit a host hands a text entry's formatter before it lands, the range of
 * the text it replaces, what it puts there, and how it was made (`TextEditKind`).
 */
export class TextEdit {
  readonly start: number;
  readonly end: number;
  readonly text: string;
  readonly kind: TextEditKindValue;

  constructor(start = 0, end = 0, text = '', kind: TextEditKindValue = 'typed') {
    this.start = start;
    this.end = end;
    this.text = text;
    this.kind = kind;
  }

  /** C# `default(TextEdit)`. */
  static $zero(): TextEdit {
    return new TextEdit(0, 0, null!);
  }
}

/** Mirror of the C# `ScrollRequest`: an offset a scroll view is asked to go to, honoured once per version. */
export class ScrollRequest {
  readonly version: number;
  readonly offset: number = 0;

  constructor(version = 0) {
    this.version = version;
  }
}

/** Mirror of the C# `FrameMessage` (#2078): one message between a page and the page it frames, what it
 * is about, what it carries, and the origin the browser stamped on it. */
export class FrameMessage {
  readonly kind: string;
  readonly data: string;
  readonly origin: string;

  constructor(kind = '', data = '', origin = '') {
    this.kind = kind;
    this.data = data;
    this.origin = origin;
  }
}

/** Mirror of the C# `FramePost` (#2078): a message a page posts to the document in a frame, sent once
 * per version. */
export class FramePost {
  readonly version: number;
  readonly kind: string;
  readonly data: string;

  constructor(version = 0, kind = '', data = '') {
    this.version = version;
    this.kind = kind;
    this.data = data;
  }
}

/** The twins of the vocabulary's records and structs: each hashes by its members, as `equals`
 * compares it (`ValueTwinHashTests` holds this list to the C#). */
valueTwins({
  ColorToken,
  LayoutMetrics,
  ResolvedInsets,
  ShadowSpec,
  Space,
  SpaceScale,
  ContextRequest,
  PointerEvent,
  SortAnnouncements,
  SortDrop,
  ZoneAnnouncements,
  ZoneDrop,
  TableOffset,
  TableRange,
  TableScrollRequest,
  TextReading,
  TextEditingValue,
  TextEdit,
  TreePlace,
  ScrollRequest,
  FrameMessage,
  FramePost,
  SurfaceRoom,
  SizeValue,
  WebContent,
  ImageSource,
  EdgeInsets,
  Border,
  BorderSide,
  Point,
  Size,
  Rect,
  BoxConstraints,
  Transform2D,
  CornerRadii,
  TypeStyle,
  TypeScaling,
  TypeStop,
  TypeScale,
  FluidSize,
  FontFile,
  FontFamily,
  VariantColors,
});

/**
 * Width over height of an artwork, 1 when it has none (C# `Drawing.Aspect` twin). Defensive about
 * the artwork itself: a drawing whose asset failed to generate should lose a logo, not throw.
 */
export function artworkAspect(artwork: { width: number; height: number } | null | undefined): number {
  const aspect = artwork && artwork.height > 0 ? f(artwork.width / artwork.height) : 1;
  return aspect > 0 ? aspect : 1;
}
