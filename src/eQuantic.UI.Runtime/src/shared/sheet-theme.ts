/**
 * Mirror of the C# `SheetTheme`: the spreadsheet's slot of the theme, every member optional. A member
 * left null is the spreadsheet's default, derived from the theme's foundation colours. Built from a
 * config object, as eqc writes a record whose members are all `init` (`new SheetTheme({ gridline })`),
 * and from the bridge's JSON (`theme-bridge.ts`).
 */

import type { AppTheme, ColorToken } from './value-types';
import { hashesByValue } from '../utils/hash';
import { ReferenceTones } from './reference-tones';

export class SheetTheme {
  gridline: ColorToken | null = null;
  headerBackground: ColorToken | null = null;
  headerText: ColorToken | null = null;
  headerSelectedBackground: ColorToken | null = null;
  headerSelectedText: ColorToken | null = null;
  cellBackground: ColorToken | null = null;
  cellText: ColorToken | null = null;
  rangeFill: ColorToken | null = null;
  activeOutline: ColorToken | null = null;
  fillPreview: ColorToken | null = null;
  fillHandle: ColorToken | null = null;
  entrySelection: ColorToken | null = null;
  rangeOutline: ColorToken | null = null;
  headerWholeBackground: ColorToken | null = null;
  headerWholeText: ColorToken | null = null;
  dimmedRangeFill: ColorToken | null = null;
  dimmedOutline: ColorToken | null = null;
  /** The tones a formula's references are drawn in (C# `SheetTheme.References`), when the theme names them. */
  references: readonly ColorToken[] | null = null;

  constructor(config?: Partial<SheetTheme>) {
    if (config) Object.assign(this, config);
  }

  /**
   * The twin of C# `SheetTheme.ReferencesOf`: the tones the theme's formula references are drawn in, its slot's
   * `references` when it names them, else each hue of its data series with only its lightness moved until it reads at
   * 4.5:1 against the cell (`ReferenceTones.derive`), the slot's `cellBackground` or the theme's surface (#989). A theme
   * built in the browser, a `Theme` section's, carries no list a server resolved, and derives them as Photon does for the
   * same theme.
   */
  static referencesOf(theme: AppTheme): readonly ColorToken[] {
    return theme.sheet?.references ?? ReferenceTones.derive(theme.data.series, theme.sheet?.cellBackground ?? theme.surface);
  }
}

/** A record: it hashes by its members, as `equals` compares it (`ValueTwinHashTests` holds this to the C#). */
hashesByValue(SheetTheme);
