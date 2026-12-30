/**
 * WHERE A NUMBER CROSSES AS ITSELF, THE TWIN MAKES IT THE VALUE C# MADE (#2418).
 *
 * `SizeValue`'s conversion from a number and `TileLength`'s are `[ConversionPassesThrough]`: eqc never calls them in
 * the browser, it hands the twin the number, `Width = 96` as `{ width: 96 }` and `Canvas(draw, 96)` as
 * `new Canvas(draw, 96)`. C# made a `SizeValue.Fixed(96)` of it, so the twin must too, or the browser reads a number
 * where every reader expects a size: the canvas twin held its 96 and was built as one that fills (#2407).
 *
 * `SizeSeamsTests` (eQuantic.UI.Web.Tests) derives every member a number reaches this way, by reflection over the
 * vocabulary: each constructor parameter and each settable property whose type is the target of such a conversion.
 * Each must name a test in this file, `Type(parameter)` or `Type.Property`, and each test builds the twin the way eqc
 * emits it, the number as the argument or in the initializer's config, and holds what the twin keeps to what C# made.
 */
import { describe, expect, it } from 'vitest';
import { withPatch } from '../eq';
import { Canvas } from './canvas-node';
import { effectiveStyle } from './style-atomizer';
import { TableViewport } from './table-nodes';
import { PartStyle } from './theme-slots';
import { ImageSource, SizeValue, WebContent } from './value-types';
import {
  Box,
  BoxStyle,
  Column,
  Drawing,
  DrawingPattern,
  Grid,
  GridTrack,
  Image,
  ImagePattern,
  Row,
  ScrollView,
  Stack,
  TileLength,
  VectorDrawing,
} from './vocabulary';
import { WebFrame } from './web-frame-node';

/** The twin holds the size C# made of the number: a `SizeValue`, never the number itself. */
function holdsFixed(held: unknown, dp: number): void {
  expect(held, 'the twin holds a SizeValue, not the number eqc handed it').toBeInstanceOf(
    SizeValue,
  );
  expect(held).toEqual(SizeValue.fixed(dp));
}

/** The twin holds the length C# made of the number: a length in dp, neither auto nor a fraction. */
function holdsLength(held: unknown, dp: number): void {
  expect(held, 'the twin holds a TileLength, not the number eqc handed it').toBeInstanceOf(
    TileLength,
  );
  expect(held).toMatchObject({ value: dp, isFraction: false, isAuto: false });
}

/** C#'s conversion to a TileLength refuses a negative or not finite number, and so must the twin it reaches. */
function refusesLikeCSharp(build: (dp: number) => unknown): void {
  const refusal = "A tile's length in dp is a finite number, zero or more.";
  for (const dp of [-1, Number.POSITIVE_INFINITY, Number.NaN]) {
    expect(() => build(dp), `${dp} dp`).toThrow(refusal);
  }
}

/** C#'s `Image` refuses a negative or not finite size in dp, and so must the twin the number reaches. */
function refusesAnImageSizeLikeCSharp(build: (dp: number) => unknown): void {
  const refusal = 'A size in dp is zero or more, and finite.';
  for (const dp of [-1, Number.POSITIVE_INFINITY, Number.NaN]) {
    expect(() => build(dp), `${dp} dp`).toThrow(refusal);
  }
}

const art = new VectorDrawing(0, 0, 24, 16, []);
const draw = (): void => {};
// A source that states its size, so one axis of an image is enough for its box (#682).
const picture = new ImageSource('img/photo.jpg', 120, 80);

describe('a size handed as a number is the size C# made of it (#2418)', () => {
  it('BoxStyle.Width', () => {
    holdsFixed(new BoxStyle({ width: 96 }).width, 96);
  });

  it('BoxStyle.Height', () => {
    holdsFixed(new BoxStyle({ height: 48 }).height, 48);
  });

  it('BoxStyle.MaxWidth', () => {
    holdsFixed(new BoxStyle({ maxWidth: 980 }).maxWidth, 980);
    // C# makes a zero a box zero wide, and unbounded is Hug: the twin read a zero as no cap at all.
    holdsFixed(new BoxStyle({ maxWidth: 0 }).maxWidth, 0);
    // The server's realizer writes it `max-width: 0` (TokenCss.Px), and so does the browser now.
    expect(effectiveStyle(new Box(new BoxStyle({ maxWidth: 0 })).render())).toMatch(
      /(^|; )max-width: 0(;|$)/,
    );
    expect(new BoxStyle({}).maxWidth).toEqual(SizeValue.hug);
  });

  it('BoxStyle.MaxHeight', () => {
    holdsFixed(new BoxStyle({ maxHeight: 620 }).maxHeight, 620);
    holdsFixed(new BoxStyle({ maxHeight: 0 }).maxHeight, 0);
    expect(effectiveStyle(new Box(new BoxStyle({ maxHeight: 0 })).render())).toMatch(
      /(^|; )max-height: 0(;|$)/,
    );
    expect(new BoxStyle({}).maxHeight).toEqual(SizeValue.hug);
  });

  it('Canvas(width)', () => {
    holdsFixed(new Canvas(draw, 96, 48).width, 96);
  });

  it('Canvas(height)', () => {
    holdsFixed(new Canvas(draw, 96, 48).height, 48);
  });

  it('Canvas.Width', () => {
    holdsFixed(new Canvas(draw, undefined, undefined, { width: 96 }).width, 96);
  });

  it('Canvas.Height', () => {
    holdsFixed(new Canvas(draw, undefined, undefined, { height: 48 }).height, 48);
  });

  it('Drawing(width)', () => {
    holdsFixed(new Drawing(art, 96).width, 96);
  });

  it('Image(width)', () => {
    holdsFixed(new Image(picture, 96).width, 96);
    refusesAnImageSizeLikeCSharp((dp) => new Image(picture, dp));
  });

  it('Image(height)', () => {
    holdsFixed(new Image(picture, undefined, 48).height, 48);
    refusesAnImageSizeLikeCSharp((dp) => new Image(picture, undefined, dp));
  });

  it('DrawingPattern(width)', () => {
    holdsLength(new DrawingPattern(art, 48, 32).width, 48);
    refusesLikeCSharp((dp) => new DrawingPattern(art, dp, 32));
  });

  it('DrawingPattern(height)', () => {
    holdsLength(new DrawingPattern(art, 48, 32).height, 32);
    refusesLikeCSharp((dp) => new DrawingPattern(art, 48, dp));
  });

  it('ImagePattern(width)', () => {
    holdsLength(new ImagePattern('img/linen.png', 120, 80).width, 120);
    refusesLikeCSharp((dp) => new ImagePattern('img/linen.png', dp, 80));
  });

  it('ImagePattern(height)', () => {
    holdsLength(new ImagePattern('img/linen.png', 120, 80).height, 80);
    refusesLikeCSharp((dp) => new ImagePattern('img/linen.png', 120, dp));
  });

  // A part's look takes a box's own size (#2569), and `with` settles it as the construction does.
  it('PartStyle.Width', () => {
    holdsFixed(new PartStyle({ width: 96 }).width, 96);
    holdsFixed(withPatch(new PartStyle({ height: 8 }), { width: 96 as never }).width, 96);
    expect(new PartStyle({}).width).toBeNull();
  });

  it('PartStyle.Height', () => {
    holdsFixed(new PartStyle({ height: 48 }).height, 48);
    holdsFixed(withPatch(new PartStyle({ width: 8 }), { height: 48 as never }).height, 48);
    expect(new PartStyle({}).height).toBeNull();
  });

  // Row and Column are the flex nodes eqc builds; both declare their sizes on FlexNode.
  it('FlexNode.Width', () => {
    holdsFixed(new Row(4, 'start', 'center', false, null, null, { width: 96 }).width, 96);
    holdsFixed(new Column(4, 'start', 'stretch', false, null, null, { width: 96 }).width, 96);
  });

  it('FlexNode.Height', () => {
    holdsFixed(new Row(4, 'start', 'center', false, null, null, { height: 48 }).height, 48);
    holdsFixed(new Column(4, 'start', 'stretch', false, null, null, { height: 48 }).height, 48);
  });

  it('Grid.Width', () => {
    holdsFixed(new Grid([GridTrack.fixed(40)], 0, null, 'stretch', { width: 96 }).width, 96);
  });

  it('Grid.Height', () => {
    holdsFixed(new Grid([GridTrack.fixed(40)], 0, null, 'stretch', { height: 48 }).height, 48);
  });

  it('ScrollView.Width', () => {
    holdsFixed(new ScrollView(new Stack(), 'horizontal', { width: 96 }).width, 96);
  });

  it('ScrollView.Height', () => {
    holdsFixed(new ScrollView(new Stack(), 'vertical', { height: 48 }).height, 48);
  });

  it('Stack.Width', () => {
    holdsFixed(new Stack('topStart', { width: 96 }).width, 96);
  });

  it('Stack.Height', () => {
    holdsFixed(new Stack('topStart', { height: 48 }).height, 48);
  });

  it('TableViewport.Width', () => {
    holdsFixed(new TableViewport({}, {}, null, { width: 96 }).width, 96);
  });

  it('TableViewport.Height', () => {
    holdsFixed(new TableViewport({}, {}, null, { height: 48 }).height, 48);
  });

  it('WebFrame(width)', () => {
    holdsFixed(
      new WebFrame(WebContent.url('https://example.com/map'), 'Map', 1, undefined, null, null, 96)
        .width,
      96,
    );
  });

  it('WebFrame(height)', () => {
    holdsFixed(
      new WebFrame(WebContent.url('https://example.com/map'), 'Map', 1, undefined, null, null, null, 48)
        .height,
      48,
    );
  });
});
