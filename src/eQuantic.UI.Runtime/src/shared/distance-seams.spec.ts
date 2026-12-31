/**
 * WHERE A NUMBER CROSSES AS ITSELF, THE TWIN MAKES IT THE DISTANCE C# MADE (#2448).
 *
 * `Space`'s conversion from a number is `[ConversionPassesThrough]`, as `SizeValue`'s and `TileLength`'s are
 * (`size-seams.spec.ts`): eqc hands a twin the number, `Gap = 12` as `{ gap: 12 }`, and C# made a literal of 12 dp of it. A
 * twin that keeps the number answers `gap.step` with nothing, and is written `12px` where its server wrote the same by the
 * other road.
 *
 * `SizeSeamsTests` (eQuantic.UI.Web.Tests) derives every member a number reaches this way and holds each to a line of this
 * table, `Type(parameter)` or `Type.Property`, which builds the twin as eqc emits it, the number as the argument or in the
 * initializer's config, and answers what the twin keeps.
 */
import { describe, expect, it } from 'vitest';
import { withPatch } from '../eq';
import { Sortable } from './sortable-nodes';
import { EdgeInsets, Space } from './value-types';
import { Anchored, Box, Column, Grid, GridTrack, Pinned, Positioned, Row, Spacer } from './vocabulary';

const box = (): Box => new Box();
const columns = (): GridTrack[] => [GridTrack.flex()];
/** `insets with { Top = 12 }` as eqc writes it: the number goes in the patch. */
const changed = (patch: object): EdgeInsets => withPatch(new EdgeInsets(), patch as Partial<EdgeInsets>);
const sorted = (indent: number): Sortable =>
  new Sortable(box(), 'list', () => {}, null, null, '', 'vertical', false, null, null, true, '', indent);

const seams: Record<string, (dp: number) => unknown> = {
  'Anchored(gap)': (dp) => new Anchored(box(), box(), 'bottomStart', null, dp).gap,
  'Column(gap)': (dp) => new Column(dp).gap,
  'Column(runGap)': (dp) => new Column(0, 'start', 'stretch', true, dp).runGap,
  'EdgeInsets(Bottom)': (dp) => new EdgeInsets(0, 0, 0, dp).bottom,
  'EdgeInsets(End)': (dp) => new EdgeInsets(0, 0, dp, 0).end,
  'EdgeInsets(Start)': (dp) => new EdgeInsets(dp, 0, 0, 0).start,
  'EdgeInsets(Top)': (dp) => new EdgeInsets(0, dp, 0, 0).top,
  'EdgeInsets.Bottom': (dp) => changed({ bottom: dp }).bottom,
  'EdgeInsets.End': (dp) => changed({ end: dp }).end,
  'EdgeInsets.Start': (dp) => changed({ start: dp }).start,
  'EdgeInsets.Top': (dp) => changed({ top: dp }).top,
  'FlexNode.Gap': (dp) => new Row(0, 'start', 'center', false, null, null, { gap: dp }).gap,
  'FlexNode.RunGap': (dp) => new Row(0, 'start', 'center', true, null, null, { runGap: dp }).runGap,
  'Grid(gap)': (dp) => new Grid(columns(), dp).gap,
  'Grid(rowGap)': (dp) => new Grid(columns(), 0, dp).rowGap,
  'Grid.Gap': (dp) => new Grid(columns(), 0, null, { gap: dp }).gap,
  'Grid.RowGap': (dp) => new Grid(columns(), 0, null, { rowGap: dp }).rowGap,
  'Pinned(offset)': (dp) => new Pinned(box(), dp).offset,
  'Pinned.Offset': (dp) => new Pinned(box(), 0, { offset: dp }).offset,
  'Positioned(bottom)': (dp) => new Positioned(box(), null, null, dp).bottom,
  'Positioned(end)': (dp) => new Positioned(box(), null, dp).end,
  'Positioned(start)': (dp) => new Positioned(box(), null, null, null, dp).start,
  'Positioned(top)': (dp) => new Positioned(box(), dp).top,
  'Positioned.Bottom': (dp) => new Positioned(box(), null, null, null, null, { bottom: dp }).bottom,
  'Positioned.End': (dp) => new Positioned(box(), null, null, null, null, { end: dp }).end,
  'Positioned.Start': (dp) => new Positioned(box(), null, null, null, null, { start: dp }).start,
  'Positioned.Top': (dp) => new Positioned(box(), null, null, null, null, { top: dp }).top,
  'Row(gap)': (dp) => new Row(dp).gap,
  'Row(runGap)': (dp) => new Row(0, 'start', 'center', true, dp).runGap,
  'Sortable(indent)': (dp) => sorted(dp).indent,
  'Spacer.FixedLength': (dp) => new Spacer(1, { fixedLength: dp }).fixedLength,
};

describe('a distance handed as a number is the literal C# made of it (#2448)', () => {
  it.each(Object.entries(seams))('%s', (_, held) => {
    expect(held(12), 'the twin holds a Space, not the number eqc handed it').toBeInstanceOf(Space);
    expect(held(12)).toEqual(new Space('none', 12));
    // Zero is a distance like another, never the absence of one.
    expect(held(0)).toEqual(new Space('none', 0));
  });
});
