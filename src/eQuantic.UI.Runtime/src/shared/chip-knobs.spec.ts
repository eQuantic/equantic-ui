import { describe, expect, it } from 'vitest';
import { UI$chip } from './components/UI$chip';
import { photonTheme } from './design-system.generated';
import { AppThemeExtensions, ChipStyles, ChipTheme, PartStyle } from './theme-slots';
import { EdgeInsets } from './value-types';
import type { ChipKindValue } from './enums.generated';
import type { BuildContext } from './runtime-exports';
import { Box, Pressable, Text } from './vocabulary';

/**
 * The transpiled chip (#2997): its factory hands `disabled` on by position, a disabled input chip nobody can press is a
 * disabled pressable where a tag stays a box, and the looks of its two sides give the padding their side alone.
 */
describe('a chip through its factory', () => {
  const context = (theme: unknown) =>
    ({ theme, density: 'comfortable' }) as unknown as BuildContext;
  const chip = (kind: ChipKindValue, disabled: boolean) =>
    UI$chip(new Text('Tokyo', 'label'), kind, false, null, null, null, null, undefined, disabled);

  it('takes disabled from its own argument, and an input chip nobody can press says so', () => {
    expect(chip('input', true).disabled).toBe(true);
    const announced = chip('input', true).build(context(photonTheme)) as Pressable;
    expect(announced).toBeInstanceOf(Pressable);
    expect(announced.disabled).toBe(true);
    expect(chip('input', false).build(context(photonTheme))).toBeInstanceOf(Box);
  });

  it('leaves a tag a box, disabled or not: it is no control', () => {
    expect(chip('tag', true).disabled).toBe(true);
    expect(chip('tag', true).build(context(photonTheme))).toBeInstanceOf(Box);
    expect(chip('tag', false).build(context(photonTheme))).toBeInstanceOf(Box);
  });

  it('gives each side the padding of the look about it', () => {
    const theme = AppThemeExtensions.with(
      photonTheme,
      null,
      null,
      null,
      null,
      null,
      null,
      new ChipTheme({
        withLeading: ChipStyles.every(new PartStyle({ padding: new EdgeInsets(3, 99, 99, 99) })),
        withRemove: ChipStyles.every(new PartStyle({ padding: new EdgeInsets(99, 99, 5, 99) })),
      }),
    );
    const chip = UI$chip(
      new Text('Tokyo', 'label'),
      'input',
      false,
      null,
      () => {},
      new Text('a', 'label'),
    );
    const box = chip.build(context(theme)) as Box;

    expect(box.style.padding).toEqual(new EdgeInsets(3, 0, 5, 0));
  });
});
