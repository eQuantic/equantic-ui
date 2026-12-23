/**
 * The client half of the SSR→client THEME BRIDGE: rehydrate the JSON the server serialized from the
 * app-selected `IAppTheme` (see C# `ThemeBridge.SerializeJson`) back into an `AppTheme` the runtime
 * swaps in via `setPhotonTheme` at boot. This is what lets an app pick Material — or a seeded theme —
 * for hydration: client re-renders then resolve the SAME colors/shape the server baked into the SSR
 * markup. The wire shape mirrors the generated `photonTheme`; the round-trip is pinned in vitest.
 */

import { ColorToken, SpaceScale, ThemeValues, TypeStyle, VariantColors, codeTokenColor } from './value-types';
import type { AppTheme, ShadowSpec } from './value-types';
import type { ColorValue } from './nodes';
import { MotionRoles } from './design-system.generated';
import { MotionSpec } from './primitive-values';
import { DataPalette, DivergingScale, StatusScale } from './data-palette';
import type { SheetTheme } from './sheet-theme';
import { fontFamily, slotBuilders, typeStyle, type FontFamilyData, type SlotData, type TypeTuple } from './theme-slots';
import { SPACE_STEPS } from './space-steps';

type RgbaTuple = readonly [number, number, number, number];
/** A token's light and dark legs, its More pair after them where it differs from Standard at More or at Medium (#1937),
 * and its Medium pair last where that is not its More pair (C# `ThemeBridge.Token`). */
type TokenTuple =
  | readonly [RgbaTuple, RgbaTuple]
  | readonly [RgbaTuple, RgbaTuple, RgbaTuple, RgbaTuple]
  | readonly [RgbaTuple, RgbaTuple, RgbaTuple, RgbaTuple, RgbaTuple, RgbaTuple];

/** The exact JSON `ThemeBridge.SerializeJson` emits into `window.__EQ_THEME__`. */
export interface ThemeData {
  surfaces: Record<string, TokenTuple>;
  disabledOpacity: number;
  variants: Record<string, readonly TokenTuple[]>; // [base, onBase, pressed, subtle, onSubtle]
  /** `[size, lineHeight, weight, tracking, maxScale]`, plus `mono, italic, family` when a role
   *  carries any of them — the tail rides only when it says something. */
  type: Record<string, TypeTuple>;
  /** The theme's code face, present only when it names one — same rule as the type tail. */
  monoFamily?: FontFamilyData;
  /** The theme's text face, by the same rule. */
  textFamily?: FontFamilyData;
  /** The selected text's colour, present only when the theme names one. */
  onSelection?: TokenTuple;
  elevations: ReadonlyArray<readonly [number, number, number, TokenTuple]>;
  shape: Record<string, number>;
  /** The spacing scale, rung by rung, present only when the theme states another grid than the default one. */
  spacing?: Record<(typeof SPACE_STEPS)[number], number>;
  /** The motion roles, each `[durationMs, x1, y1, x2, y2]`, present only when the theme states its own. */
  motionRoles?: Record<string, readonly [number, number, number, number, number]>;
  /** The colour of every kind of code token, by the enum's lowered name. */
  code?: Record<string, TokenTuple>;
  /** The data palette: series and sequential as token lists, diverging as [negative, midpoint,
   * positive], status as [good, warning, serious, critical]. */
  data: {
    series: readonly TokenTuple[];
    sequential: readonly TokenTuple[];
    diverging: readonly [TokenTuple, TokenTuple, TokenTuple];
    other: TokenTuple;
    status: readonly [TokenTuple, TokenTuple, TokenTuple, TokenTuple];
  };
  /** The spreadsheet's slot, present only when the theme names one: the members it names, each with its More legs where it
   * steps up there, and the tones it names for a formula's references. A theme that names none sends no slot, and the
   * browser derives the tones from the theme's series, as Photon does (#989). */
  sheet?: Partial<Record<Exclude<keyof SheetTheme, 'references'>, TokenTuple>> & { references?: readonly TokenTuple[] };
  /** The control ladder, present only when the theme answers one, with the members it names. */
  controls?: SlotData;
  /** The Button's slot, by the same rule. */
  button?: SlotData;
  /** The form controls' slots (E6b), by the same rule. */
  iconButton?: SlotData;
  input?: SlotData;
  selectionControls?: SlotData;
  segmented?: SlotData;
  chip?: SlotData;
  /** The navigation and collection families' slots and the document's (E6d), by the same rule. */
  navigation?: SlotData;
  list?: SlotData;
  table?: SlotData;
  badge?: SlotData;
  calendar?: SlotData;
  markdown?: SlotData;
  /** The theme's own records (C# `IAppTheme.Values`), present only when it carries one: each as a Server Action's
   * result is written, under its type's full name, revived by the record's twin on its first read. */
  values?: Record<string, unknown>;
}

const color = (t: RgbaTuple): ColorValue => ({ r: t[0], g: t[1], b: t[2], a: t[3] });
const token = (t: TokenTuple): ColorToken =>
  t.length === 6
    ? new ColorToken(color(t[0]), color(t[1]), color(t[2]), color(t[3]), color(t[4]), color(t[5]))
    : t.length === 4
      ? new ColorToken(color(t[0]), color(t[1]), color(t[2]), color(t[3]))
      : new ColorToken(color(t[0]), color(t[1]));

/** The roles a theme states of its own, each point of a curve a float, as every curve the browser holds is. */
function motionRoles(roles: NonNullable<ThemeData['motionRoles']>): MotionRoles {
  const f = Math.fround;
  return new MotionRoles(
    Object.fromEntries(
      Object.entries(roles).map(([role, [durationMs, x1, y1, x2, y2]]) => [
        role,
        new MotionSpec(durationMs, { x1: f(x1), y1: f(y1), x2: f(x2), y2: f(y2) }),
      ]),
    ),
  );
}

/**
 * Rebuild an `AppTheme` from the serialized blob — the mirror of the generated `photonTheme` object:
 * surface tokens spread as top-level props, plus the four map-backed lookups (colors/type/elevation/
 * shape) with the same fallbacks the generator emits.
 */
export function materializeTheme(data: ThemeData): AppTheme {
  const surfaces: Record<string, ColorToken> = {};
  for (const key of Object.keys(data.surfaces)) surfaces[key] = token(data.surfaces[key]);

  const variants: Record<string, VariantColors> = {};
  for (const key of Object.keys(data.variants)) {
    const [base, onBase, pressed, subtle, onSubtle] = data.variants[key];
    variants[key] = new VariantColors(
      token(base),
      token(onBase),
      token(pressed),
      token(subtle),
      token(onSubtle),
    );
  }

  const typeScale: Record<string, TypeStyle> = {};
  for (const key of Object.keys(data.type)) typeScale[key] = typeStyle(data.type[key]);

  const elevations: ShadowSpec[] = data.elevations.map(([offsetY, blur, spread, c]) => ({
    offsetY,
    blur,
    spread,
    color: token(c),
  }));

  const palette = new DataPalette(
    data.data.series.map(token),
    data.data.sequential.map(token),
    new DivergingScale(
      token(data.data.diverging[0]),
      token(data.data.diverging[1]),
      token(data.data.diverging[2]),
    ),
    token(data.data.other),
    new StatusScale(
      token(data.data.status[0]),
      token(data.data.status[1]),
      token(data.data.status[2]),
      token(data.data.status[3]),
    ),
  );
  // Every slot, through its family's builder (theme-slots.ts): one the payload does not carry is null,
  // as a theme that answers none.
  const slots: Record<string, unknown> = {};
  for (const [name, build] of Object.entries(slotBuilders)) {
    const slot = (data as unknown as Record<string, SlotData | undefined>)[name];
    slots[name] = slot ? build(slot) : null;
  }
  const code: Record<string, ColorToken> = {};
  for (const [kind, value] of Object.entries(data.code ?? {})) code[kind] = token(value);
  return {
    ...(surfaces as unknown as Pick<AppTheme, never>),
    ...(slots as unknown as Pick<AppTheme, never>),
    data: palette,
    // The theme's own records, as payloads the first read revives; a theme that sends none carries none.
    values: data.values ? ThemeValues.fromPayloads(data.values) : ThemeValues.none,
    disabledOpacity: data.disabledOpacity,
    // The wire omits the default scale; the theme the browser holds never does.
    spacing: data.spacing ? new SpaceScale(data.spacing) : SpaceScale.default,
    motionRoles: data.motionRoles ? motionRoles(data.motionRoles) : MotionRoles.default,
    monoFamily: data.monoFamily ? fontFamily(data.monoFamily) : undefined,
    textFamily: data.textFamily ? fontFamily(data.textFamily) : undefined,
    onSelection: data.onSelection ? token(data.onSelection) : undefined,
    colors(variant: string): VariantColors {
      return variants[variant] ?? variants.primary;
    },
    type(role: string): TypeStyle {
      return typeScale[role] ?? typeScale.bodyL;
    },
    elevation(level: number): ShadowSpec {
      return elevations[Math.max(0, Math.min(5, Math.trunc(level)))];
    },
    code(kind: string): ColorToken {
      // The server's palette, kind by kind (#936); a payload written before it crossed derives it.
      return code[kind] ?? codeTokenColor(this as unknown as AppTheme, kind);
    },
    shape(scale: string): number {
      return data.shape[scale] ?? data.shape.medium;
    },
  } as AppTheme;
}
