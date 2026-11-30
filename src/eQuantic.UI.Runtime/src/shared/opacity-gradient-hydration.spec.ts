/**
 * A mask and a pattern held in a component's state, or returned by a Server Action, cross as data and are rebuilt as
 * the KIND they are (#1938): the C# `GradientKind` and `PatternKind` are written by EqJson (`EqJsonTests`), the base
 * twin reads them (`$kindOf`), and the spec eqc writes for a field declared by the base names every kind
 * (`HydrationSpecEmissionTests.AClosedHierarchyHeldByItsBase_CrossesAsTheKindItIs`). Rebuilt on the abstract base, as
 * before, a mask reached its CSS with no kind and threw.
 */

import { describe, expect, it } from 'vitest';
import { hydrate, type HydrationSpec } from '../utils/hydrate';
import {
  DrawingPattern,
  GridPattern,
  ImagePattern,
  LinearOpacityGradient,
  OpacityGradient,
  OpacityMask,
  Pattern,
  RadialOpacityGradient,
  Box,
  BoxStyle,
} from './vocabulary';
import { effectiveStyle } from './style-atomizer';

/** What eqc writes for `OpacityGradient? _mask`. */
const maskSpec = {
  of: OpacityGradient,
  members: {},
  kinds: [
    { of: LinearOpacityGradient, members: {} },
    { of: RadialOpacityGradient, members: {} },
  ],
} as unknown as HydrationSpec;

/** What eqc writes for `Pattern? _pattern`, its kinds' members left out: the kind is what is read here. */
const patternSpec = {
  of: Pattern,
  members: { area: 'enum', clipTo: 'enum', attachment: 'enum' },
  kinds: [
    { of: DrawingPattern, members: {} },
    { of: GridPattern, members: { cell: 'single', lineWidth: 'single' } },
    { of: ImagePattern, members: {} },
  ],
} as unknown as HydrationSpec;

describe('a closed kind crosses as the kind it is', () => {
  it('a radial mask held by its base is rebuilt as a radial mask, and writes its CSS', () => {
    const wire = JSON.parse(
      '{"gradientKind":"radial","center":{"x":0.5,"y":0.5},"extent":{"kind":"closestSide","x":0,"y":0},' +
        '"stops":[{"offset":0,"opacity":1},{"offset":1,"opacity":0}],"resolved":[{"offset":0,"opacity":1},{"offset":1,"opacity":0}]}',
    );

    const mask = hydrate(wire, maskSpec);

    expect(mask).toBeInstanceOf(RadialOpacityGradient);
    const style = effectiveStyle(new OpacityMask(mask as RadialOpacityGradient, new Box(new BoxStyle({ width: 10, height: 10 }))).render());
    expect(style).toContain('mask-image: radial-gradient(closest-side at 50% 50%, rgb(0 0 0 / 1) 0%, rgb(0 0 0 / 0) 100%)');
  });

  it('a linear mask held by its base is rebuilt as a linear mask', () => {
    const wire = JSON.parse(
      '{"gradientKind":"linear","angle":90,"stops":[{"offset":0,"opacity":1}],"resolved":[{"offset":0,"opacity":1}]}',
    );

    const mask = hydrate(wire, maskSpec);

    expect(mask).toBeInstanceOf(LinearOpacityGradient);
    expect((mask as LinearOpacityGradient).gradientKind).toBe('linear');
  });

  it('a grid held by its base is rebuilt as a grid, its members coerced by its own kind', () => {
    const wire = JSON.parse('{"patternKind":"grid","cell":12.1,"lineWidth":1,"area":"padding","clipTo":"border","attachment":"box"}');

    const pattern = hydrate(wire, patternSpec) as GridPattern;

    expect(pattern).toBeInstanceOf(GridPattern);
    expect(pattern.cell).toBe(Math.fround(12.1));
  });

  it('a payload with no kind stays on the base, as before', () => {
    expect(hydrate({ angle: 90 }, maskSpec)).not.toBeInstanceOf(LinearOpacityGradient);
  });
});
