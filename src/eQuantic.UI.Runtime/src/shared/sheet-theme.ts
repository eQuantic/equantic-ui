/**
 * Mirror of the C# `SheetTheme`: the spreadsheet's slot of the theme, every member optional. A member
 * left null is the spreadsheet's default, derived from the theme's foundation colours. Built from a
 * config object, as eqc writes a record whose members are all `init` (`new SheetTheme({ gridline })`),
 * and from the bridge's JSON (`theme-bridge.ts`).
 */

import type { AppTheme, ColorToken } from './value-types';
import { hashesByValue } from '../utils/hash';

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
  /** The tones a formula's references are drawn in (C# `SheetTheme.References`), as the server resolved them. */
  references: readonly ColorToken[] | null = null;

  constructor(config?: Partial<SheetTheme>) {
    if (config) Object.assign(this, config);
  }

  /**
   * The twin of C# `SheetTheme.ReferencesOf`: the tones the theme's formula references are drawn in, which the
   * server resolved (its own, or the ones derived from its data series) and the bridge writes for every theme (#989).
   * The browser derives no colour, so a theme that crossed without them is refused here, loudly, rather than drawn
   * in tones no contrast check ever read.
   */
  static referencesOf(theme: AppTheme): readonly ColorToken[] {
    const references = theme.sheet?.references;
    if (!references) {
      throw new Error(
        "The theme carries no reference tones: the server's ThemeBridge writes sheet.references for every theme, " +
          'and the browser derives none.',
      );
    }
    return references;
  }
}

/** A record: it hashes by its members, as `equals` compares it (`ValueTwinHashTests` holds this to the C#). */
hashesByValue(SheetTheme);
