/**
 * A side that is a number holds an image rigid on the line's axis alone (C# `WebLoweringVisitor.ImageBox`, #682): the
 * C# suite states the same table (`ImageRealizerTests.ANumber_HoldsAnImageRigid_OnTheLinesAxisAlone`), and the class
 * names are what both producers mint for those declarations, so an element is styled one way on both sides.
 */
import { describe, expect, it } from 'vitest';
import { lowerVisualNode } from './lowering';
import { atomicAttrs } from './lowering/styles';
import { Column, Image, Row } from './vocabulary';
import { ImageSource, SizeValue } from './value-types';

const context = {} as Parameters<typeof lowerVisualNode>[1];
const photograph = () => new ImageSource('/photo.jpg', 1200, 900);
const wide = (zoom = 1) =>
  new Image(photograph(), SizeValue.fill, SizeValue.fixed(200), 'cover', '', null, null, null, zoom);
const tall = () => new Image(photograph(), SizeValue.fixed(200), SizeValue.fill);

/** The class the atomic sheet gives `flex-shrink: 0`. */
const rigidClass = () => atomicAttrs({ 'flex-shrink': '0' })['class']!;

const classesOf = (node: unknown) => (node as { attributes: Record<string, string> }).attributes['class'].split(' ');
const itemOf = (line: Row | Column, image: unknown) => {
  line.add(image as never);
  return classesOf(lowerVisualNode(line as never, context).children[0]);
};
const inRow = (image: unknown) => itemOf(new Row(0), image);
const inColumn = (image: unknown) => itemOf(new Column(0), image);

describe('an image on a line (C# ImageRealizerTests cross-pin)', () => {
  it('is rigid where the number is along the line', () => {
    expect(inColumn(wide())).toContain(rigidClass());
    expect(inRow(tall())).toContain(rigidClass());
  });

  it('gives room back where the number is across it', () => {
    expect(inRow(wide())).not.toContain(rigidClass());
    expect(inColumn(tall())).not.toContain(rigidClass());
  });

  it('holds a size the ratio derives as it holds a number', () => {
    const filling = () => new Image(photograph(), SizeValue.fill, undefined, 'cover', '', null, null, null, 1, 0.8);
    const tallAlone = () => new Image(photograph(), undefined, SizeValue.fill);

    expect(inColumn(filling())).toContain(rigidClass());
    expect(inRow(filling())).not.toContain(rigidClass());
    expect(inRow(tallAlone())).toContain(rigidClass());
    expect(inColumn(tallAlone())).not.toContain(rigidClass());
  });

  it("answers for the line as the picture would, in a zoomed picture's frame", () => {
    expect(inColumn(wide(1.5))).toContain(rigidClass());
    expect(inRow(wide(1.5))).not.toContain(rigidClass());
  });

  it('is rigid as it was with no line known', () => {
    expect(classesOf(lowerVisualNode(wide(), context))).toContain(rigidClass());
  });
});
