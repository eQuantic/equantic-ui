/**
 * The runtime's copy of every vocabulary interface default, cross-pinned with
 * `VocabularyInterfaceDefaultsTests.cs`, which lists the defaults by reflection into the fixture.
 *
 * The twin of an app's theme, language, completion provider or signature provider delegates a
 * default it relies on to this copy, because the app compiles against the vocabulary's assemblies
 * and eqc has no body to convert there (#414). A line with no function here is a member that app's
 * twin answers undefined for.
 */

import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import * as defaults from './interface-defaults';
import { photonTheme } from './design-system.generated';
import { DataPalette } from './data-palette';
import { codeTokenColor } from './value-types';
import { AppThemeExtensions, ButtonTheme, ControlsTheme } from './theme-slots';

const lines = readFileSync('src/shared/__fixtures__/interface-defaults.txt', 'utf8')
  .split('\n')
  .filter((line) => line.length > 0);
/** `Interface.member`: a default the runtime carries. */
const fixture = lines.filter((line) => !line.includes('|'));
/** `code|kind|light|dark`: the C# default `Code` over the reference theme's palette, for every token kind. */
const codeColors = lines.filter((line) => line.startsWith('code|'));
/** `own|kind|light|dark`: what the reference theme itself answers, which colours some kinds on its own. */
const ownColors = lines.filter((line) => line.startsWith('own|'));

/** A colour's channels as the fixture writes them. */
const rgba = (color: { r: number; g: number; b: number; a: number }): string =>
  `${color.r},${color.g},${color.b},${color.a}`;

describe('the vocabulary interface defaults (cross-pinned with VocabularyInterfaceDefaultsTests.cs)', () => {
  it('lists the defaults it is held to', () => {
    expect(fixture).toContain('ICodeLanguage.rules');
  });

  for (const line of fixture) {
    it(`carries ${line}`, () => {
      const [contract, member] = line.split('.');
      const copy = (defaults as unknown as Record<string, Record<string, unknown>>)[contract];
      expect(copy, `interface-defaults.ts exports no ${contract}`).toBeDefined();
      expect(typeof copy[member], `${contract} has no ${member}`).toBe('function');
    });
  }

  // `codeTokenColor` is a hand copy of `IAppTheme.Code`'s switch; every arm is held here, not one.
  it('holds a colour for every token kind', () => {
    expect(codeColors.length).toBeGreaterThanOrEqual(13);
    expect(ownColors).toHaveLength(codeColors.length);
  });
  for (const line of codeColors) {
    const [, kind, light, dark] = line.split('|');
    it(`colours ${kind} as C#'s default does`, () => {
      const token = codeTokenColor(photonTheme, kind);
      expect(`${rgba(token.light)}|${rgba(token.dark)}`).toBe(`${light}|${dark}`);
    });
  }
  for (const line of ownColors) {
    const [, kind, light, dark] = line.split('|');
    it(`colours ${kind} as C#'s Photon theme does`, () => {
      const token = photonTheme.code(kind);
      expect(`${rgba(token.light)}|${rgba(token.dark)}`).toBe(`${light}|${dark}`);
    });
  }

  it('answers each default as C# does', async () => {
    expect(defaults.ICodeLanguage.rules({}).indentWidth).toBe(4);
    expect(defaults.ICodeLanguage.keywords({})).toEqual([]);
    expect(defaults.ICodeLanguage.folds({})).toBeNull();
    const language = { rules: defaults.ICodeLanguage.rules({}) };
    expect(
      ['if (a) {  ', 'a;', '', '{ a'].map((line) =>
        defaults.ICodeLanguage.opensBlock(language, line),
      ),
    ).toEqual([true, false, false, false]);
    expect(
      ['} else', 'a }', ''].map((line) => defaults.ICodeLanguage.closesBlock(language, line)),
    ).toEqual([true, false, false]);
    expect(defaults.ICodeLanguage.endsBlock(language, 'a ;;')).toBe(false);
    expect(defaults.ICodeLanguage.blocksOf(language, 'if a', 'fi')).toBe(0);
    expect(defaults.ICodeLanguage.continues(language, '- a')).toBe('');
    // A trigger character is a claim about a language, so a provider makes none unless it says so.
    expect(defaults.ICodeCompletionProvider.triggerCharacters({})).toEqual([]);
    const item = { label: 'Theme' };
    await expect(defaults.ICodeCompletionProvider.resolveAsync({}, item, null)).resolves.toBe(item);
    // What a provider offers is whole unless it says it completes it later (#1122).
    const action = { title: 'Extract method' };
    await expect(defaults.ICodeActionProvider.resolveActionAsync({}, action, null)).resolves.toBe(
      action,
    );
    // A call opens at its parenthesis and moves to its next argument at a comma, unless a provider says otherwise.
    expect(defaults.ICodeSignatureProvider.signatureTriggerCharacters({})).toEqual(['(']);
    expect(defaults.ICodeSignatureProvider.signatureRetriggerCharacters({})).toEqual([',']);
    expect(defaults.IAppTheme.monoFamily(photonTheme)).toBeNull();
    expect(defaults.IAppTheme.data(photonTheme)).toBe(DataPalette.default);
    expect(defaults.IAppTheme.code(photonTheme, 'keyword')).toEqual(
      photonTheme.colors('primary').base,
    );
  });
});

describe('AppThemeExtensions.with, the C# OverriddenTheme (E6a, #1241)', () => {
  it('lays the slot it is given over the theme and forwards every other member', () => {
    const button = new ButtonTheme({ minWidth: 88 });
    const theme = AppThemeExtensions.with(photonTheme, null, button);

    expect(theme.button?.minWidth).toBe(88);
    // Photon's Button slot is the SDK's own (`ButtonTheme.default`), as C# answers it: the slot given is laid over it, so
    // what it leaves null is the default's and the theme answers one whole recipe table.
    expect(photonTheme.button).toBe(ButtonTheme.default);
    expect(theme.button?.container).toBe(ButtonTheme.default.container);
    expect(theme.controls).toBe(photonTheme.controls);
    expect(theme.colors('primary')).toBe(photonTheme.colors('primary'));
    expect(theme.code('keyword')).toEqual(photonTheme.code('keyword'));
  });

  it('keeps its slot through a further with, as the C# override does', () => {
    const button = new ButtonTheme({ minWidth: 88 });
    const controls = new ControlsTheme();
    const again = AppThemeExtensions.with(
      AppThemeExtensions.with(photonTheme, null, button),
      controls,
      null,
    );

    // An empty controls slot laid over Photon's is Photon's ladder, rung for rung.
    expect(again.controls).toEqual(photonTheme.controls);
    expect(again.button?.minWidth).toBe(88);
  });
});
