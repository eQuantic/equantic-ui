/**
 * How a distance is written in CSS: a length, a length with some dp more or less, and a box's padding. The twins of the C#
 * `TokenCss.Space`, `TokenCss.SpaceShifted` and `CssPadding`, character for character, since the class a declaration hashes
 * to is how hydration recognises the server's markup. It imports no lowering, so the borders and the styles both write with it.
 */
import { num, pair, px } from './css-values';
import type { EdgeInsetsValue, SpaceLike } from './nodes';
import { spaceVariable } from './space-steps';
import { ResolvedInsets, Space } from './value-types';

/**
 * A distance as the CSS length that reaches the page (C# `TokenCss.Space`): a literal its px, a step the variable the
 * nearest scale declares, `var(--eq-space-s4)`, with `calc(… * factor)` where it is repeated or negated, and `0` where it
 * is no distance. Character for character the C# writer's: the atomic class of a declaration is a hash of this text.
 */
export function spaceValue(distance: SpaceLike): string {
  const space = Space.from(distance);
  if (space.isLiteral || space.value === 0) return px(space.value);
  const step = `var(${spaceVariable(space.step)})`;
  return space.value === 1 ? step : `calc(${step} * ${num(space.value)})`;
}

/**
 * A distance and a number of dp more, or less (C# `TokenCss.SpaceShifted`), as a collapsing header pins at and as the
 * padding gives a state's border its room: px where the distance is a number of dp, `calc(var(--eq-space-s4) - 144px)` where
 * it is a step, whose dp only the cascade knows.
 */
export function spaceShifted(distance: SpaceLike, by: number): string {
  const space = Space.from(distance);
  if (space.isLiteral || space.value === 0) return px(Math.fround(space.value + by));
  return by === 0 ? spaceValue(space) : `calc(${spaceValue(space)} ${by < 0 ? '-' : '+'} ${px(Math.abs(by))})`;
}

const NONE = new ResolvedInsets();

/**
 * The declarations of a padding and the dp `more` adds to each side (C# `CssPadding`): the physical shorthand where the
 * start and the end agree, the logical pair, which mirrors under `rtl`, where they differ (#1568).
 */
export function paddingDeclarations(own: EdgeInsetsValue | null | undefined, more: ResolvedInsets): Record<string, string> {
  const start = spaceShifted(own?.start ?? 0, more.start);
  const top = spaceShifted(own?.top ?? 0, more.top);
  const end = spaceShifted(own?.end ?? 0, more.end);
  const bottom = spaceShifted(own?.bottom ?? 0, more.bottom);
  if (start === end) return { padding: `${top} ${end} ${bottom} ${start}` };
  return { 'padding-block': pair(top, bottom), 'padding-inline': pair(start, end) };
}

const isNothing = (distance: SpaceLike): boolean => {
  const space = Space.from(distance);
  return space.isLiteral && space.value === 0;
};

/** The padding a box, a flex line or a grid writes at rest, none where it has none (C# `TokenCss.Padding`). */
export function paddingEntries(insets: EdgeInsetsValue | null | undefined, more: ResolvedInsets = NONE): Record<string, string> {
  const padded = insets != null && !(isNothing(insets.start) && isNothing(insets.top) && isNothing(insets.end) && isNothing(insets.bottom));
  const kept = more.start !== 0 || more.top !== 0 || more.end !== 0 || more.bottom !== 0;
  return padded || kept ? paddingDeclarations(insets, more) : {};
}
