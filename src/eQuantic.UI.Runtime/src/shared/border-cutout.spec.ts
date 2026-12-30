import { describe, expect, it } from 'vitest';
import { lowerVisualNode, type LoweringContext } from './lowering';
import { apartLowering } from './lowering/walk';
import { sectionInEffect } from './photon-context';
import './overlay-nodes';
import { photonTheme } from './design-system.generated';
import type { HtmlNode } from '../core/types';
import type { VisualNodeValue } from './nodes';
import { withPatch } from '../eq';
import { Border, BorderSide, CornerRadii, StyleChannels } from './value-types';
import { StyleDiff } from './vocabulary';
import { TransitionSpec } from './transition-spec';
import { effectiveStyle, stateStyle, CONTROL_FOCUS, CONTROL_PRESSED, HEADER_COLLAPSED } from './style-atomizer';

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };

const cut = withPatch(new Border(1, photonTheme.border), { overlay: true, cutout: true });
const field = { cornerRadius: new CornerRadii(4), border: cut };
const label = { nodeKind: 'box', style: { height: { kind: 'fixed', value: 16 } } };
const mark = { nodeKind: 'borderCutout', padding: 4, child: label };

const lower = (node: unknown): HtmlNode => lowerVisualNode(node as VisualNodeValue, ctx);
const classes = (node: HtmlNode): string[] => (node.attributes['class'] ?? '').split(' ');
const all = (node: HtmlNode): HtmlNode[] => [node, ...node.children.flatMap((child) => all(child))];
const having = (node: HtmlNode, name: string) => all(node).filter((each) => classes(each).includes(name));

/** A border's cut-out (#3011), the twin's scenarios beside the classes `border-lowering.spec.ts` pins. */
describe('a border that states a cutout', () => {
  it('draws its line by the pieces around the child it claims', () => {
    const box = lower({ nodeKind: 'box', style: field, child: mark });

    expect(classes(box)).toContain('eq-cut');
    expect(box.children.slice(1).map((piece) => piece.attributes['class'])).toEqual([
      'eq-cut-rest', 'eq-cut-start', 'eq-cut-end', 'eq-cut-top', 'eq-cut-bottom',
    ]);
    expect(having(box, 'eq-cut-mark')).toHaveLength(1);
  });

  it('claims through a box that states none, and leaves a mark no box claims as its child', () => {
    const through = lower({ nodeKind: 'box', style: field, child: { nodeKind: 'box', style: {}, child: mark } });
    const unclaimed = lower({ nodeKind: 'box', style: {}, child: mark });

    expect(having(through, 'eq-cut-mark')).toHaveLength(1);
    expect(having(unclaimed, 'eq-cut-mark')).toHaveLength(0);
    expect(having(unclaimed, 'eq-cut')).toHaveLength(0);
  });

  it.each([
    ['no mark', label],
    ['a mark behind a layer', { nodeKind: 'overlay', open: true, child: mark }],
  ])('refuses a box with %s, naming the member', (_, child) => {
    expect(() => lower({ nodeKind: 'box', style: field, child })).toThrow(/Border\.Cutout.*BorderCutout/);
  });
});

const edge = photonTheme.border;
const strong = photonTheme.borderStrong;
const marked = (style: unknown) => lower({ nodeKind: 'box', style, child: mark });
const written = (style: string): string[] => style.split('; ').filter((declaration) => !!declaration);

/** What the pieces of a cut border glide: each property with its timing. */
const glided = (style: unknown): [property: string, timing: string][] =>
  written(effectiveStyle(marked(style)))
    .filter((declaration) => declaration.startsWith('--eq-cut-glide: '))
    .flatMap((declaration) => declaration.slice('--eq-cut-glide: '.length).split(/, (?=border-)/))
    .map((entry) => [entry.slice(0, entry.indexOf(' ')), entry.slice(entry.indexOf(' ') + 1)]);

/** What the box of a cut border declares, at rest and in its states (C# twin: `ABorderCutoutLoweringTests`). */
describe('the declarations of a cut-out box', () => {
  it('reads no border slot in any shadow list, whatever its states state', () => {
    const box = marked({
      elevation: 1,
      border: new Border(1, edge),
      focus: { border: withPatch(new Border(2, strong), { cutout: true }) },
    });
    const all = [effectiveStyle(box), stateStyle(box, CONTROL_FOCUS)].join('; ');

    expect(all).toContain('box-shadow:');
    expect(all).not.toContain('--eq-border-inset');
  });

  const overlaid = withPatch(new Border(1, edge), { overlay: true, cutout: true });
  const inside = withPatch(new Border(1, edge), { cutout: true });

  it.each([
    ['inside', { border: inside }, true],
    ['inside on focus', { border: overlaid, focus: { border: withPatch(new Border(2, strong), { cutout: true }) } }, true],
    ['overlaid', { border: overlaid }, false],
    ['centred', { border: withPatch(new Border(1, edge), { align: 'center', cutout: true }) }, false],
    ['outside', { border: withPatch(new Border(1, edge), { align: 'outside', cutout: true }) }, false],
  ])('holds its content in itself for a line drawn inside the edge alone: %s', (_, style, holds) => {
    expect(classes(marked(style)).includes('eq-cut-under')).toBe(holds);
  });

  it('writes what a state of the corners alone changes, and nothing else of the line', () => {
    const box = marked({
      ...field,
      focus: { border: withPatch(new Border(2, strong), { align: 'outside', cutout: true }) },
      pressed: { cornerRadius: new CornerRadii(12) },
      transition: { channels: StyleChannels.size, durationMs: 200 },
    });

    expect(written(stateStyle(box, CONTROL_PRESSED))).toEqual([
      '--eq-cut-r: calc(12px + var(--eq-cut-o))',
      '--eq-cut-x: calc(12px + var(--eq-cut-o))',
      'border-radius: 12px',
    ]);
    expect(written(effectiveStyle(box))).toContain('--eq-cut-r: calc(4px + var(--eq-cut-o))');
    expect(stateStyle(box, CONTROL_FOCUS)).toContain('--eq-cut-o: 2px');
    expect(stateStyle(box, CONTROL_FOCUS), 'a state of a border alone leaves the corners').not.toContain('--eq-cut-r');
  });

  it('reads a corner that differs from the one across by the direction, as the box does (#814)', () => {
    const box = marked({ ...field, cornerRadius: new CornerRadii(12, 0, 0, 12) });
    const [round, square] = ['calc(12px + var(--eq-cut-o))', '0px'];

    const mirrored = (ltr: string, rtl: string) => `calc((${ltr} + ${rtl}) / 2 + var(--eq-inline, 1) * (${ltr} - ${rtl}) / 2)`;
    const [left, right] = [mirrored(round, square), mirrored(square, round)];
    expect(written(effectiveStyle(box))).toEqual(
      expect.arrayContaining([`--eq-cut-r: ${left} ${right} ${right} ${left}`, `--eq-cut-x: max(${round}, ${square}, ${square}, ${round})`]),
    );
  });

  it('writes the corners a state of the size alone holds', () => {
    const box = marked({
      width: { kind: 'fixed', value: 200 },
      height: { kind: 'fixed', value: 56 },
      cornerRadius: new CornerRadii(999),
      border: overlaid,
      hover: { height: 24 },
      pressed: { cornerRadius: new CornerRadii(999) },
    });
    // A box a state resizes stands in a slot.
    const face = box.children[0];

    expect(written(effectiveStyle(face))).toContain('--eq-cut-r: calc(28px + var(--eq-cut-o))');
    expect(written(stateStyle(face, ':hover'))).toEqual(
      expect.arrayContaining(['--eq-cut-r: calc(12px + var(--eq-cut-o))', 'border-radius: 12px']),
    );
  });

  it('blends a collapsed colour and corner where the pieces read them', () => {
    const box = marked({
      ...field,
      collapsed: {
        border: withPatch(new Border(1, strong), { overlay: true, cutout: true }),
        cornerRadius: new CornerRadii(8),
      },
    });
    const collapsed = stateStyle(box, HEADER_COLLAPSED);

    expect(collapsed).toContain('--eq-cut-cb: color-mix(');
    expect(collapsed).toContain('--eq-cut-ci: color-mix(');
    expect(collapsed).toContain('--eq-cut-r: calc(calc(4px + 4px * var(--eq-collapse, 0)) + var(--eq-cut-o))');
    expect(collapsed).not.toMatch(/(^|; )(border|outline)-color:/);
    // And the pieces leave out of their transition what the box's collapse moves, as the box itself does.
    const moving = { ...field, transition: new TransitionSpec(StyleChannels.all, 100) };
    const line = withPatch(new Border(1, strong), { overlay: true, cutout: true });
    expect(glided(moving).map(([property]) => property)).toEqual(['border-color', 'border-width', 'border-radius']);
    expect(glided({ ...moving, collapsed: { border: line } }).map(([property]) => property)).toEqual(['border-width', 'border-radius']);
    expect(glided({ ...moving, collapsed: { border: line, cornerRadius: new CornerRadii(8) } }).map(([property]) => property))
      .toEqual(['border-width']);
    // A box that states no motion says nothing of it, and the sheet's `none` stands.
    expect(effectiveStyle(marked(field))).not.toContain('--eq-cut-glide');
  });

  it('times each part of the line by its own channel', () => {
    const line = glided({
      ...field,
      transition: new TransitionSpec(StyleChannels.colors, 15).and(new TransitionSpec(StyleChannels.corners, 400)),
      hover: new StyleDiff({ transition: new TransitionSpec(StyleChannels.colors, 45) }),
    });

    // The colour on the variable a hover writes again, the corners on their own time, and the width on none.
    expect(line).toEqual([
      ['border-color', 'var(--eq-glide-colors)'],
      ['border-radius', expect.stringMatching(/^calc\(400ms/)],
    ]);
  });
});

/** What the pieces draw is what the box declares, and whose mark is whose. */
describe('the line a cut-out box declares', () => {
  const sized = (padding: number, style: unknown = { height: { kind: 'fixed', value: 16 } }) =>
    ({ nodeKind: 'borderCutout', padding, child: { nodeKind: 'box', style } });
  const both = (first: unknown, second: unknown) => ({ nodeKind: 'column', children: [first, second] });
  const cutBoxes = (node: unknown) => having(lower(node), 'eq-cut').map((box) => written(effectiveStyle(box)));
  const stated = (border: unknown) => written(effectiveStyle(marked({ border })));

  it('is by side, a side of no width taking a drawn one’s colour', () => {
    const sides = withPatch(
      new Border(new BorderSide(4, strong), new BorderSide(2, edge, 'dashed'), new BorderSide(6, edge), new BorderSide(3, strong)),
      { cutout: true },
    );
    const bottomAlone = withPatch(Border.only(4, 2, strong), { cutout: true });
    const line = (declarations: string[], name: string) =>
      declarations.find((declaration) => declaration.startsWith(`${name}: `))?.slice(name.length + 2);

    const all = stated(sides);
    expect(['s', 't', 'e', 'b'].map((side) => line(all, `--eq-cut-${side}`))).toEqual(['4px', '2px', '6px', '3px']);
    expect(line(all, '--eq-cut-yb')).toBe('dashed solid');
    expect(line(all, '--eq-cut-yi')).toBe('solid');
    const [top, bottom] = [line(all, '--eq-cut-cb'), line(all, '--eq-cut-ci')];
    const one = stated(bottomAlone);
    expect(['s', 't', 'e', 'b'].map((side) => line(one, `--eq-cut-${side}`))).toEqual(['0px', '0px', '0px', '2px']);
    // The block pair is the top's and the bottom's, the inline pair the start's and the end's, mirrored here.
    const colour = line(one, '--eq-cut-cb')!;
    expect(line(one, '--eq-cut-ci')).toBe(colour);
    expect(bottom).toBe(`${colour} ${top!.slice(0, top!.length - colour.length - 1)}`);
  });

  it('is its own for a cut box inside a cut box, each claiming its own mark', () => {
    const inner = { nodeKind: 'box', style: { border: withPatch(new Border(2, strong), { overlay: true, cutout: true }) }, child: sized(2) };

    const boxes = cutBoxes({ nodeKind: 'box', style: field, child: both(sized(6), inner) });

    expect(boxes).toHaveLength(2);
    expect(boxes[0]).toEqual(expect.arrayContaining(['--eq-cut-t: 1px', '--eq-cut-pad: 6px']));
    expect(boxes[1]).toEqual(expect.arrayContaining(['--eq-cut-t: 2px', '--eq-cut-pad: 2px']));
  });

  it('takes the padding of the last of two marked children', () => {
    const box = lower({ nodeKind: 'box', style: field, child: both(sized(2), sized(6)) });

    expect(having(box, 'eq-cut-mark')).toHaveLength(2);
    expect(written(effectiveStyle(box))).toContain('--eq-cut-pad: 6px');
  });

  it('claims a child of no size with no padding all the same', () => {
    const box = lower({ nodeKind: 'box', style: field, child: sized(0, {}) });

    expect(having(box, 'eq-cut-mark')).toHaveLength(1);
    expect(written(effectiveStyle(box))).toContain('--eq-cut-pad: 0px');
  });

  it('is not claimed by what a flying element draws apart from the page', () => {
    const claim = { claimed: false, padding: 0 };

    const drawn = apartLowering({ context: { ...ctx, cutout: claim }, section: sectionInEffect() }, 'flight').lower(mark as never)!;

    expect(claim.claimed).toBe(false);
    expect(having(drawn, 'eq-cut-mark')).toHaveLength(0);
  });
});
