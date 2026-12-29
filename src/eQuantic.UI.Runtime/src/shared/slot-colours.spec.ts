import { describe, expect, it } from 'vitest';
import type { ColorValue } from './nodes';
import { materializeTheme, type ThemeData } from './theme-bridge';
import { ThemeBrush, type ThemeColor } from './theme-slots';
import type { ColorToken } from './value-types';
import photonData from './theme-bridge.photon.json';
// What C#'s ASlotsColourCrossesWithEveryPairTests writes: a colour of each shape as the bridge writes it, what .NET
// answers for it at each contrast level, every member of every slot that holds a colour, and every part's look a slot
// holds with the colours of one (#2568).
import fixture from './slot-colours.fixture.json';

type Members = Record<string, readonly string[]>;

const legs = (token: ColorToken): string[] =>
  [
    token.light,
    token.dark,
    token.moreLight,
    token.moreDark,
    token.mediumLight,
    token.mediumDark,
  ].map((leg: ColorValue) => `${leg.r} ${leg.g} ${leg.b} ${leg.a}`);

/** Every colour of every look a slot holds, by its slot and the path the wire holds it at. */
const lookColours = Object.entries(fixture.looks as Members).flatMap(([slot, looks]) =>
  looks.flatMap((look) =>
    fixture.lookColours.map((colour) => ({ slot, path: `${look}.${colour}` })),
  ),
);

function put(record: Record<string, unknown>, path: string, value: unknown): void {
  const names = path.split('.');
  const last = names.pop()!;
  let at = record;
  for (const name of names) at = (at[name] ??= {}) as Record<string, unknown>;
  at[last] = value;
}

const read = (record: unknown, path: string): unknown =>
  path.split('.').reduce((at, name) => (at as Record<string, unknown>)[name], record);

/** The colour a look holds at a path: its fill is a brush (#2528), here a solid of the one colour. */
function lookColour(record: unknown, path: string): ColorToken {
  const value = read(record, path) as ThemeColor | ThemeBrush;
  if (!(value instanceof ThemeBrush)) return value.token as ColorToken;
  expect(value.shape, `${path} is a solid`).toBeNull();
  return value.colors[0].token as ColorToken;
}

/** The theme the server would write whose every slot colour, and whose border, is `wire`. */
function themeOf(wire: unknown): Record<string, Record<string, unknown>> {
  const slots: Record<string, Record<string, unknown>> = {};
  for (const [slot, members] of Object.entries(fixture.colours as Members)) {
    for (const member of members) (slots[slot] ??= {})[member] = wire;
  }
  for (const [slot, members] of Object.entries(fixture.lists as Members)) {
    for (const member of members) (slots[slot] ??= {})[member] = [wire, wire];
  }
  for (const { slot, path } of lookColours) put((slots[slot] ??= {}), path, wire);
  const data = photonData as unknown as ThemeData;
  const theme = materializeTheme({
    ...data,
    ...slots,
    surfaces: { ...data.surfaces, border: wire },
  } as ThemeData);
  return theme as unknown as Record<string, Record<string, unknown>>;
}

// The browser read a slot's colour by its first two legs and the sheet's by its first four, so a control drew its
// Standard colour at more contrast from the first time the page drew it again (#2703).
describe('a colour a theme states in a slot keeps every pair it was written with', () => {
  it.each(fixture.shapes)('$name', (shape) => {
    const theme = themeOf(JSON.parse(shape.wire));

    expect(legs(theme.border as unknown as ColorToken), 'a colour of the theme itself').toEqual(
      shape.legs,
    );
    const answered: Record<string, string[]> = {};
    const written: Record<string, string[]> = {};
    for (const [slot, members] of Object.entries(fixture.colours as Members)) {
      for (const member of members) {
        answered[`${slot}.${member}`] = legs(theme[slot][member] as ColorToken);
        written[`${slot}.${member}`] = shape.legs;
      }
    }
    for (const [slot, members] of Object.entries(fixture.lists as Members)) {
      for (const member of members) {
        (theme[slot][member] as ColorToken[]).forEach((token, at) => {
          answered[`${slot}.${member}[${at}]`] = legs(token);
        });
        for (const at of [0, 1]) written[`${slot}.${member}[${at}]`] = shape.legs;
      }
    }
    for (const { slot, path } of lookColours) {
      answered[`${slot}.${path}`] = legs(lookColour(theme[slot], path));
      written[`${slot}.${path}`] = shape.legs;
    }
    expect(answered).toEqual(written);
  });
});
