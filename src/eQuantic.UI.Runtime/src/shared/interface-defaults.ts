/**
 * The default members of the vocabulary's interfaces, as functions of the instance (#414).
 *
 * eqc writes each default a class takes into the class's twin, converted from the interface's
 * source. An app compiles against the vocabulary's ASSEMBLIES, where an interface has its signature
 * and not its body, so there the twin delegates here instead: a theme that relies on
 * `IAppTheme.Data` gets `get data() { return IAppTheme.data(this); }`. Each function is its C#
 * default's twin, and `VocabularyInterfaceDefaultsTests` (C#) with `interface-defaults.spec.ts`
 * hold every default of every vocabulary interface to having one here: a default this file lacks
 * is a member an app's twin would answer undefined for.
 */

import { CodeLanguageRules } from './components/CodeLanguageRules';
import { DataPalette } from './data-palette';
import { $eq } from './runtime-exports';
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
  SortableTheme,
  MenuTheme,
  ModalTheme,
  NavigationTheme,
  NoticeTheme,
  ProgressTheme,
  SegmentedTheme,
  SelectionControlsTheme,
  TableTheme,
} from './theme-slots';
import { MotionRoles } from './design-system.generated';
import {
  codeTokenColor,
  SpaceScale,
  ThemeValues,
  type AppTheme,
  type ColorToken,
  type FontFamily,
} from './value-types';

/** `IAppTheme`'s defaults. */
export const IAppTheme = {
  /** `ColorToken Selection => FocusRing.WithOpacity(0.28f);` — the focus colour, washed. */
  selection: (theme: AppTheme): ColorToken => theme.focusRing.withOpacity(0.28),
  /** `ColorToken? OnSelection => null;` — selected text keeps its own colour. */
  onSelection: (_theme: AppTheme): ColorToken | null => null,
  /** `ColorToken Placeholder => TextMuted;` */
  placeholder: (theme: AppTheme): ColorToken => theme.textMuted,
  /** `ColorToken ScrollbarThumb => TextMuted.WithOpacity(0.55f);` */
  scrollbarThumb: (theme: AppTheme): ColorToken => theme.textMuted.withOpacity(0.55),
  /** `ColorToken ScrollbarTrack => SurfaceSubtle;` */
  scrollbarTrack: (theme: AppTheme): ColorToken => theme.surfaceSubtle,
  /** `FontFamily? TextFamily => null;` — no text face of its own. */
  textFamily: (_theme: AppTheme): FontFamily | null => null,
  /** `FontFamily? MonoFamily => null;` — no code face of its own. */
  monoFamily: (_theme: AppTheme): FontFamily | null => null,
  /** `DataPalette Data => DataPalette.Default;` — the validated reference palette. */
  data: (_theme: AppTheme): DataPalette => DataPalette.default,
  /** `ThemeValues Values => ThemeValues.None;` — no record of its own. A constant, never a read of the theme's own
   * `values`, which is the member this default answers. */
  values: (_theme: AppTheme): ThemeValues => ThemeValues.none,
  /** `SheetTheme? Sheet => null;` — the spreadsheet's own colours, from the foundation. */
  sheet: (_theme: AppTheme): SheetTheme | null => null,
  /** `ColorToken Code(CodeTokenKind kind)` — a token's colour from the theme's own roles. */
  code: (theme: AppTheme, kind: string): ColorToken => codeTokenColor(theme, kind),
  /** `SpaceScale Spacing => SpaceScale.Default;` — the 4dp grid. */
  spacing: (_theme: AppTheme): SpaceScale => SpaceScale.default,
  /** `MotionRoles MotionRoles => MotionRoles.Default;` — the design system's own roles. */
  motionRoles: (_theme: AppTheme): MotionRoles => MotionRoles.default,
  /** `ControlsTheme? Controls => null;` — `Sizing`'s ladder. */
  controls: (_theme: AppTheme): ControlsTheme | null => null,
  /** `ButtonTheme? Button => null;` — the button's own defaults. */
  button: (_theme: AppTheme): ButtonTheme | null => null,
  /** `IconButtonTheme? IconButton => null;` — the icon button's own defaults. */
  iconButton: (_theme: AppTheme): IconButtonTheme | null => null,
  /** `InputTheme? Input => null;` — each field's own defaults. */
  input: (_theme: AppTheme): InputTheme | null => null,
  /** `SelectionControlsTheme? SelectionControls => null;` — each selection control's own defaults. */
  selectionControls: (_theme: AppTheme): SelectionControlsTheme | null => null,
  /** `SegmentedTheme? Segmented => null;` — each segmented control's own defaults. */
  segmented: (_theme: AppTheme): SegmentedTheme | null => null,
  /** `ChipTheme? Chip => null;` — the chip's own defaults. */
  chip: (_theme: AppTheme): ChipTheme | null => null,
  /** `ModalTheme? Modal => null;` — the Dialog's, the BottomSheet's and the Drawer's own defaults. */
  modal: (_theme: AppTheme): ModalTheme | null => null,
  /** `MenuTheme? Menu => null;` — the Popover's, the Menu's and the Tooltip's own defaults. */
  menu: (_theme: AppTheme): MenuTheme | null => null,
  /** `NoticeTheme? Notice => null;` — the Toast's, the Banner's and the consent card's own defaults. */
  notice: (_theme: AppTheme): NoticeTheme | null => null,
  /** `ProgressTheme? Progress => null;` — the ProgressBar's, PullToRefresh's and the Skeleton's own defaults. */
  progress: (_theme: AppTheme): ProgressTheme | null => null,
  /** `CardTheme? Card => null;` — the Card's own defaults. */
  card: (_theme: AppTheme): CardTheme | null => null,
  /** `NavigationTheme? Navigation => null;` — each component's own defaults. */
  navigation: (_theme: AppTheme): NavigationTheme | null => null,
  /** `ListTheme? List => null;` — each component's own defaults. */
  list: (_theme: AppTheme): ListTheme | null => null,
  /** `TableTheme? Table => null;` — each component's own defaults. */
  table: (_theme: AppTheme): TableTheme | null => null,
  /** `BadgeTheme? Badge => null;` — each component's own defaults. */
  badge: (_theme: AppTheme): BadgeTheme | null => null,
  /** `CalendarTheme? Calendar => null;` — each component's own defaults. */
  calendar: (_theme: AppTheme): CalendarTheme | null => null,
  /** `MarkdownTheme? Markdown => null;` — each component's own defaults. */
  markdown: (_theme: AppTheme): MarkdownTheme | null => null,
  /** `SortableTheme? Sortable => null;` — `SortPlacement`'s defaults. */
  sortable: (_theme: AppTheme): SortableTheme | null => null,
};

/** `ICodeLanguage`'s defaults. */
export const ICodeLanguage = {
  /** `CodeLanguageRules Rules => CodeLanguageRules.Default;` */
  rules: (_language: unknown): CodeLanguageRules => CodeLanguageRules.default,
  /** `IReadOnlyList<string> Keywords => [];` — a language that only wants colours offers no words. */
  keywords: (_language: unknown): string[] => [],
  /** `ICodeFoldProvider? Folds => null;` — a document folds by its indentation. */
  folds: (_language: unknown): null => null,
  /** `bool OpensBlock(string before, CodeState state)`: the line ends, white space aside, with one of the rules' `IndentAfter`. */
  opensBlock: (
    language: { rules: CodeLanguageRules },
    before: string,
    _state?: unknown,
  ): boolean => {
    const text = $eq.text.trimEnd(before);
    return text.length > 0 && language.rules.indentAfter.includes(text[text.length - 1]);
  },
  /** `bool ClosesBlock(string after)`: the line starts with one of the rules' `OutdentOn`. */
  closesBlock: (language: { rules: CodeLanguageRules }, after: string): boolean =>
    after.length > 0 && language.rules.outdentOn.includes(after[0]),
  /** `bool EndsBlock(string before, CodeState state) => false;` — no line ends the block it is in. */
  endsBlock: (_language: unknown, _before: string, _state?: unknown): boolean => false,
  /** `int BlocksOf(string line, string closing) => 0;` — no line opens a block that a word closes. */
  blocksOf: (_language: unknown, _line: string, _closing: string): number => 0,
  /** `string? Continues(string before) => "";` — a new line starts with its indentation alone. */
  continues: (_language: unknown, _before: string): string | null => '',
};

/** `ICodeCompletionProvider`'s defaults. */
export const ICodeCompletionProvider = {
  /** `IReadOnlyList<char> TriggerCharacters => [];` — a new list per read, as C#'s is. */
  triggerCharacters: (_provider: unknown): string[] => [],
  /** `Task<CodeCompletionItem> ResolveAsync(item, cancellation) => Task.FromResult(item);` */
  resolveAsync: <T>(_provider: unknown, item: T, _cancellation?: unknown): Promise<T> =>
    Promise.resolve(item),
};

/** `ICodeActionProvider`'s defaults. */
export const ICodeActionProvider = {
  /** `Task<CodeAction> ResolveActionAsync(action, cancellation) => Task.FromResult(action);` */
  resolveActionAsync: <T>(_provider: unknown, action: T, _cancellation?: unknown): Promise<T> =>
    Promise.resolve(action),
};

/** `ICodeSignatureProvider`'s defaults. */
export const ICodeSignatureProvider = {
  /** `IReadOnlyList<char> SignatureTriggerCharacters => ['('];` — a new list per read, as C#'s is. */
  signatureTriggerCharacters: (_provider: unknown): string[] => ['('],
  /** `IReadOnlyList<char> SignatureRetriggerCharacters => [','];` */
  signatureRetriggerCharacters: (_provider: unknown): string[] => [','],
};
