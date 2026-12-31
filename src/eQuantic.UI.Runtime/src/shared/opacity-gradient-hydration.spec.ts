/**
 * A mask and a pattern held in a component's state, or returned by a Server Action, cross as data and are rebuilt as
 * the KIND they are (#1938, #2528): the C# `GradientKind` and `BrushKind` are written by EqJson (`EqJsonTests`), the
 * base twin reads them (`$kindOf`), and the spec eqc writes for a field declared by the base names every kind
 * (`HydrationSpecEmissionTests.AClosedHierarchyHeldByItsBase_CrossesAsTheKindItIs`). Rebuilt on the abstract base, as
 * before, a mask reached its CSS with no kind and threw.
 */

import { describe, expect, it } from 'vitest';
import { hydrate, type HydrationSpec } from '../utils/hydrate';
import {
  Brush,
  DrawingPattern,
  GridPattern,
  ImagePattern,
  LayeredBrush,
  LinearOpacityGradient,
  OpacityGradient,
  OpacityMask,
  OpacityStop,
  RadialExtent,
  Pattern,
  RadialOpacityGradient,
  SolidBrush,
  TileLength,
  Box,
  BoxStyle,
} from './vocabulary';
import { effectiveStyle } from './style-atomizer';
import { ColorToken, Point } from './value-types';
import { enumRestorer, singleRestorer } from '../utils/hydrate-scalars';

/** What eqc writes for a stop list, a centre and an extent: each on its twin, its floats rounded to singles. */
const stopsSpec = [{ of: OpacityStop, members: { offset: singleRestorer, opacity: singleRestorer } }];
const pointSpec = { of: Point, members: { x: singleRestorer, y: singleRestorer } };
const extentSpec = { of: RadialExtent, members: { kind: enumRestorer, x: singleRestorer, y: singleRestorer } };

/** What eqc writes for `OpacityGradient? _mask` (`HydrationSpecEmissionTests`). */
const maskSpec = {
  of: OpacityGradient,
  members: { stops: stopsSpec },
  kinds: [
    { of: LinearOpacityGradient, members: { angle: singleRestorer, stops: stopsSpec } },
    { of: RadialOpacityGradient, members: { center: pointSpec, extent: extentSpec, stops: stopsSpec } },
  ],
} as unknown as HydrationSpec;

/** What eqc writes for `RadialOpacityGradient? _radial`: the kind itself, on its twin. */
const radialSpec = {
  of: RadialOpacityGradient,
  members: { center: pointSpec, extent: extentSpec, stops: stopsSpec },
} as unknown as HydrationSpec;

/** What eqc writes for `Pattern? _pattern`, its kinds' members left out: the kind is what is read here. */
const patternSpec = {
  of: Pattern,
  members: { area: enumRestorer, clipTo: enumRestorer, attachment: enumRestorer },
  kinds: [
    { of: DrawingPattern, members: {} },
    { of: GridPattern, members: { cell: singleRestorer, color: ColorToken, lineWidth: singleRestorer } },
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
    const wire = JSON.parse(
      '{"brushKind":"grid","cell":12.1,"color":{"light":{"r":1,"g":2,"b":3,"a":255},"dark":{"r":1,"g":2,"b":3,"a":255}},' +
        '"lineWidth":1,"area":"padding","clipTo":"border","attachment":"box"}',
    );

    const pattern = hydrate(wire, patternSpec) as GridPattern;

    expect(pattern).toBeInstanceOf(GridPattern);
    expect(pattern.cell).toBe(Math.fround(12.1));
  });

  it('a mask comes back with what it was built with: its stops, centre and extent on their twins, as singles', () => {
    // EqJson writes the shortest text of each single, which JavaScript reads as the nearest double, and the stops
    // the server resolved, which the twin derives again rather than adopting.
    const wire = JSON.parse(
      '{"gradientKind":"radial","center":{"x":0.7,"y":0.35},"extent":{"kind":"fraction","x":0.7,"y":0.7},' +
        '"stops":[{"offset":0.35,"opacity":1},{"offset":0.76,"opacity":0}],' +
        '"resolved":[{"offset":0.35,"opacity":1},{"offset":0.76,"opacity":0}]}',
    );

    for (const mask of [hydrate(wire, maskSpec), hydrate(wire, radialSpec)] as RadialOpacityGradient[]) {
      expect(mask).toBeInstanceOf(RadialOpacityGradient);
      expect(mask.stops[0]).toBeInstanceOf(OpacityStop);
      expect(mask.stops[0].offset).toBe(Math.fround(0.35));
      expect(mask.center).toBeInstanceOf(Point);
      expect(mask.center.y).toBe(Math.fround(0.35));
      expect(mask.extent).toBeInstanceOf(RadialExtent);
      expect(mask.extent.x).toBe(Math.fround(0.7));
      expect(mask.resolved[1]).toBeInstanceOf(OpacityStop);
      expect(mask.resolved[1].offset).toBe(Math.fround(0.76));
    }
  });

  it('a drawing held by its base comes back with the tile size it was built with', () => {
    // The sides are get-only members its constructor was handed, so they are data: each on the TileLength twin, which
    // holds whether it is auto as the wire writes it.
    const tileSpec = { of: TileLength, members: { value: singleRestorer } };
    const spec = {
      of: Pattern,
      members: { area: enumRestorer, clipTo: enumRestorer, attachment: enumRestorer },
      kinds: [{ of: DrawingPattern, members: { width: tileSpec, height: tileSpec } }],
    } as unknown as HydrationSpec;
    const wire = JSON.parse(
      '{"brushKind":"drawing","artwork":{"minX":0,"minY":0,"width":58,"height":58,"shapes":[]},"tint":null,' +
        '"width":{"value":0.3,"isFraction":true,"isAuto":false},"height":{"value":0,"isFraction":false,"isAuto":true},' +
        '"opacity":1,"area":"padding","clipTo":"border","attachment":"box"}',
    );

    const pattern = hydrate(wire, spec) as DrawingPattern;

    expect(pattern).toBeInstanceOf(DrawingPattern);
    expect(pattern.width).toBeInstanceOf(TileLength);
    expect(pattern.width.isAuto).toBe(false);
    expect(pattern.width.value).toBe(Math.fround(0.3));
    expect(pattern.height.isAuto).toBe(true);
  });

  // A member declared the concrete kind is described by its members, and the wire still writes a solid of the default
  // areas as the token it holds (C# `EqJsonTests`): rebuilt member by member, it had a token's legs and no colour.
  it('a solid held as a solid is rebuilt from the token it crossed as', () => {
    const spec = { of: SolidBrush, members: { color: ColorToken, area: enumRestorer, clipTo: enumRestorer } } as unknown as HydrationSpec;
    const token = '{"light":{"r":1,"g":2,"b":3,"a":255},"dark":{"r":4,"g":5,"b":6,"a":255}}';

    const plain = hydrate(JSON.parse(token), spec) as SolidBrush;
    const clipped = hydrate(JSON.parse(`{"brushKind":"solid","color":${token},"area":"border","clipTo":"padding"}`), spec) as SolidBrush;

    for (const solid of [plain, clipped]) {
      expect(solid).toBeInstanceOf(SolidBrush);
      expect(solid.color).toBeInstanceOf(ColorToken);
      expect(solid.color.light).toMatchObject({ r: 1, g: 2, b: 3, a: 255 });
      expect((solid.withOpacity(0.5) as SolidBrush).color.light.a).toBeLessThan(255);
    }
    expect([plain.clipTo, clipped.clipTo]).toEqual(['border', 'padding']);
  });

  // A layered brush crosses with the areas of its own beside its layers', and rebuilding it from them sets none of
  // them again on the layers: a grid keeps its padding box under a layered brush clipped as every layer is.
  it('a layered brush is rebuilt with each layer keeping its area', () => {
    const color = '{"light":{"r":1,"g":2,"b":3,"a":255},"dark":{"r":1,"g":2,"b":3,"a":255}}';
    const wire = JSON.parse(
      `{"brushKind":"layered","layers":[${color},{"brushKind":"grid","cell":8,"color":${color},"lineWidth":1,` +
        '"attachment":"box","area":"padding","clipTo":"border"}],"area":"border","clipTo":"border"}',
    );

    const layered = hydrate(wire, Brush as unknown as HydrationSpec) as LayeredBrush;

    expect(layered).toBeInstanceOf(LayeredBrush);
    expect(layered.layers.map((layer) => [layer.brushKind, layer.area])).toEqual([
      ['solid', 'border'],
      ['grid', 'padding'],
    ]);
  });

  // What a server action is handed (C# `EqJsonTests`, the server reads it back): the members by name, the areas among
  // them, and no store of the twin's.
  it('writes a brush as the server reads it', () => {
    const color = new ColorToken({ r: 1, g: 2, b: 3, a: 255 });
    const wire = JSON.parse(JSON.stringify(Brush.layered([Brush.solid(color), new GridPattern(8, color)])));

    expect(wire).toMatchObject({
      brushKind: 'layered',
      area: 'border',
      clipTo: 'border',
      layers: [
        { brushKind: 'solid', area: 'border', clipTo: 'border' },
        { brushKind: 'grid', area: 'padding', clipTo: 'border', cell: 8 },
      ],
    });
    expect(JSON.stringify(wire)).not.toContain('$');
  });

  it('a payload with no kind stays on the base, as before', () => {
    expect(hydrate({ angle: 90 }, maskSpec)).not.toBeInstanceOf(LinearOpacityGradient);
  });
});
