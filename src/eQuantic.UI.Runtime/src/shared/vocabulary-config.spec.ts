/**
 * THE TRAILING-CONFIG CONTRACT (eqc cross-pin).
 *
 * eqc lowers a C# object initializer on a vocabulary type — `new Positioned(child) { Top = 8 }` —
 * to `new Positioned(child, null, null, null, null, { top: 8 })`: positional parameters first, then
 * ONE config object carrying whatever the initializer set. A twin whose constructor forgets that
 * trailing parameter silently drops it: the server renders the member (WebRealizer reads the C#
 * node) and the hydrated client renders it at its default. That is invisible in a unit test of
 * either side and shows up as a page that quietly loses a rule, an offset or a z-index the moment
 * it hydrates.
 *
 * This spec walks EVERY exported vocabulary class and proves the last parameter takes a config —
 * so a class added tomorrow cannot forget it.
 *
 * A record or a struct with a primary constructor is the exception, because its C# constructor is its
 * whole construction: eqc builds it from its arguments and lays what the initializer set over the copy
 * (`$eq.withPatch(new ShadowSpec(…), { blur: 4 })`), so its twin takes no config. Which C# types those
 * are is asked of the types themselves by `VocabularyConfigShapeTests`, both ways.
 */

import { describe, expect, it } from 'vitest';
import * as vocabulary from './vocabulary';
import { ImageSource } from './value-types';
import * as cameraPreviewNode from './camera-preview-node';
import * as canvasNode from './canvas-node';
import * as codeSurfaceNode from './code-surface-node';
import * as customLayoutNodes from './custom-layout-nodes';
import * as focusNodes from './focus-nodes';
import * as layoutBuilderNode from './layout-builder-node';
import * as listenerNode from './listener-node';
import * as measuredNode from './measured-node';
import * as rawGestureDetectorNode from './raw-gesture-detector-node';
import * as sheetSurfaceNode from './sheet-surface-node';
import * as sortableNodes from './sortable-nodes';
import * as tableNodes from './table-nodes';
import * as transitionSpec from './transition-spec';
import * as webFrameNode from './web-frame-node';
import * as zoneNodes from './zone-nodes';

/** Enough arguments to reach the config slot: the declared arity, then the probe. */
function construct(Klass: new (...args: unknown[]) => unknown, arity: number, probe: object) {
  const args = new Array(arity).fill(undefined);
  return Reflect.construct(Klass, [...args, probe]) as Record<string, unknown>;
}

/**
 * How many parameters the constructor declares. `Function.length` stops at the first default, so
 * the source is read for the real count — the config always rides the LAST slot. A class that declares no
 * constructor takes the one it inherits, so the count is read from the nearest class above that declares one.
 */
function declaredArity(Klass: { toString(): string }): number {
  const source = Klass.toString();
  const open = source.indexOf('constructor(');
  if (open === -1) {
    const base = Object.getPrototypeOf(Klass) as { toString(): string } | null;
    return base && /^class/.test(String(base)) ? declaredArity(base) : 0;
  }
  let depth = 1;
  let i = open + 'constructor('.length;
  const start = i;
  while (depth > 0 && i < source.length) {
    const ch = source[i];
    if (ch === '(' || ch === '[' || ch === '{') depth++;
    else if (ch === ')' || ch === ']' || ch === '}') depth--;
    i++;
  }
  const header = source.slice(start, i - 1);
  if (header.trim().length === 0) return 0;
  // Split on top-level commas only — a config parameter's own type literal has commas inside.
  let level = 0;
  let count = 1;
  for (const ch of header) {
    if (ch === '(' || ch === '[' || ch === '{' || ch === '<') level++;
    else if (ch === ')' || ch === ']' || ch === '}' || ch === '>') level--;
    else if (ch === ',' && level === 0) count++;
  }
  // The config is the last declared parameter; the probe goes in its place.
  return count - 1;
}

/** Abstract bases are never constructed by transpiled code — only their concrete subclasses are. */
const abstractBases = new Set([
  'VisualNode',
  'FlexNode',
  'InheritedComponent',
  'TableSpans',
  'Brush',
  'Gradient',
  'Pattern',
  'ArtworkPattern',
  'OpacityGradient',
  'MultiChildLayoutDelegate',
  'SingleChildLayoutDelegate',
]);

/** The values eqc builds from their arguments alone. One added here is one `VocabularyConfigShapeTests` agrees with. */
const builtFromTheirArguments = new Set([
  'Border',
  'BorderSide',
  'CanvasPointer',
  'DrawingPattern',
  'GradientStop',
  'GridPattern',
  'GridTrack',
  'IconGlyph',
  'ImagePattern',
  'KeyChord',
  'LayeredBrush',
  'LinearGradient',
  'LinearOpacityGradient',
  'OpacityStop',
  'RadialGradient',
  'RadialOpacityGradient',
  'RangeValue',
  'ShadowSpec',
  'SolidBrush',
  'TextRun',
  'TransitionSpec',
  'VectorDrawing',
  'VectorGradient',
  'VectorPaint',
  'VectorShape',
  'VectorStop',
]);

/** A child for the nodes that refuse none. */
const leaf = new vocabulary.Text('a');

/**
 * The positional arguments of a twin whose constructor refuses what the C# one refuses before any
 * initializer runs, so `undefined` cannot reach its config. The probe still rides the last slot.
 */
const requiredArguments: Record<string, unknown[]> = {
  // An image refuses a box it cannot lay out before its file arrives (#682): a source that states its size.
  Image: [new ImageSource('a', 1, 1), undefined, undefined, undefined, undefined, undefined, undefined, undefined, undefined, undefined],
  // A node refuses no mask, before any initializer runs (#1938).
  OpacityMask: [
    new vocabulary.LinearOpacityGradient(90, [new vocabulary.OpacityStop(0, 1)]),
    undefined,
  ],
  // A node that needs what it is given refuses nothing in its place (#2359).
  Grid: [[vocabulary.GridTrack.flex()], 0, null],
  LayoutId: ['a', leaf],
  Theme: [{}, leaf],
  Directionality: ['leftToRight', leaf],
  LayoutBuilder: [() => leaf],
  CustomMultiChildLayout: [{}],
  CustomSingleChildLayout: [{}, leaf],
  // A vector refuses a size that is no size, `undefined` included (#2571).
  Vector: [undefined, 13, undefined, undefined, undefined],
};

/**
 * The vocabulary is `vocabulary.ts` and, beside it, the modules of the classes whose lowering rides them (a node only
 * some pages show), so the walk reads them all and a class moved there stays proved.
 */
const deferredOwners = {
  ...cameraPreviewNode,
  ...canvasNode,
  ...codeSurfaceNode,
  ...customLayoutNodes,
  ...focusNodes,
  ...layoutBuilderNode,
  ...listenerNode,
  ...measuredNode,
  ...rawGestureDetectorNode,
  ...sheetSurfaceNode,
  ...sortableNodes,
  ...tableNodes,
  ...transitionSpec,
  ...webFrameNode,
  ...zoneNodes,
};

const classes = (Object.entries({ ...vocabulary, ...deferredOwners }) as [string, unknown][])
  .filter(
    ([name, value]) =>
      typeof value === 'function' && /^class/.test(String(value)) && !abstractBases.has(name),
  )
  .map(([name, value]) => [name, value as new (...args: unknown[]) => unknown] as const);

describe('vocabulary twins accept the trailing config eqc emits', () => {
  it('finds the vocabulary', () => {
    expect(classes.length).toBeGreaterThan(20);
  });

  it('reaches the classes that live beside the vocabulary', () => {
    expect(classes.map(([name]) => name)).toEqual(
      expect.arrayContaining([
        'CodeSurface',
        'SheetSurface',
        'TableViewport',
        'TableViewCell',
        'Sortable',
        'SortableItem',
        'DropZone',
        'DragItem',
        'Canvas',
        'WebFrame',
        'CameraPreview',
        'Listener',
        'RawGestureDetector',
        'LayoutBuilder',
        'CustomMultiChildLayout',
        'CustomSingleChildLayout',
      ]),
    );
  });

  it('names no value that is gone', () => {
    const names = new Set(classes.map(([name]) => name));
    expect([...builtFromTheirArguments].filter((name) => !names.has(name))).toEqual([]);
  });

  for (const [name, Klass] of classes.filter(([name]) => !builtFromTheirArguments.has(name))) {
    it(`${name} keeps what an object initializer sets`, () => {
      const arity = declaredArity(Klass);
      const probe = { eqProbe: 'kept' };
      let built: Record<string, unknown>;
      try {
        built = requiredArguments[name]
          ? (Reflect.construct(Klass, [...requiredArguments[name], probe]) as Record<
              string,
              unknown
            >)
          : construct(Klass, arity, probe);
      } catch (error) {
        // A constructor that throws on undefined arguments (a guard) is not what this proves.
        expect.soft(String(error)).toBe('');
        return;
      }
      expect(built.eqProbe, `${name} dropped the trailing config — add it to its constructor`).toBe(
        'kept',
      );
    });
  }
});
