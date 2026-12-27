/**
 * The rungs of the spacing scale, as the browser names them (C# `SpaceStep`, but for `None`, which is no rung): the order
 * of the scale, which is the order a theme's ten variables are declared in and a `SpaceScale` states its rungs in.
 * Apart from the lowering, whose style writers import the atomizer, which has to name the variables a scope declares.
 */

import type { SpaceStepValue } from './enums.generated';

/** The rungs, written as a record so a step the C# enum gains stops this compiling until it is named here. */
const RUNGS: Record<Exclude<SpaceStepValue, 'none'>, true> = {
  s1: true,
  s2: true,
  s3: true,
  s4: true,
  s5: true,
  s6: true,
  s8: true,
  s10: true,
  s12: true,
  s16: true,
};

export const SPACE_STEPS = Object.keys(RUNGS) as Array<Exclude<SpaceStepValue, 'none'>>;

/** The custom property a spacing step is read through, `--eq-space-s4` (C# `TokenCss.SpaceVariable`). */
export function spaceVariable(step: SpaceStepValue): string {
  return `--eq-space-${step}`;
}
