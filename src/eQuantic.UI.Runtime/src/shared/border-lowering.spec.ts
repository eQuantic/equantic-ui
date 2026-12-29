import { describe, expect, it } from 'vitest';
import fixture from './border-lowering.fixture.json';
import { lowerVisualNode, type LoweringContext } from './lowering';
import { photonTheme } from './design-system.generated';
import type { VisualNodeValue } from './nodes';
import { withPatch } from '../eq';
import { Border, BorderSide, CornerRadii, EdgeInsets, StyleChannels } from './value-types';

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };

const edge = photonTheme.border;
const strong = photonTheme.borderStrong;
const ring = photonTheme.focusRing;
const all = (value: number) => EdgeInsets.all(value);

/** The cases of `BorderLoweringTests` (C#), by the names its fixture holds their classes under. */
const cases: Record<string, unknown> = {
  'sides-alike': { border: new Border(1, edge) },
  'one-colour-apart': {
    cornerRadius: new CornerRadii(4),
    border: new Border(new BorderSide(1, edge), new BorderSide(1, edge), new BorderSide(1, edge), new BorderSide(1, strong)),
  },
  'start-apart-from-end': {
    border: new Border(new BorderSide(4, strong), new BorderSide(1, edge), new BorderSide(2, edge), new BorderSide(1, edge)),
  },
  // BorderSides.Bottom is 4.
  'one-side': { border: Border.only(4, 1, strong) },
  dashed: { border: new Border(1, strong, 'dashed') },
  'dotted-ends': {
    border: new Border(
      new BorderSide(2, strong, 'dotted'),
      new BorderSide(1, edge),
      new BorderSide(2, strong, 'dotted'),
      new BorderSide(1, edge),
    ),
  },
  overlaid: { padding: all(4), border: withPatch(new Border(2, strong), { overlay: true }) },
  centred: { padding: all(4), border: withPatch(new Border(2, strong), { align: 'center' }) },
  outside: { padding: all(4), border: withPatch(new Border(2, strong), { align: 'outside' }) },
  'overlaid-centred': { border: withPatch(new Border(2, strong), { overlay: true, align: 'center' }) },
  'overlaid-outside': { border: withPatch(new Border(2, strong), { overlay: true, align: 'outside' }) },
  'state-takes-padding': { padding: all(4), border: new Border(1, edge), hover: { border: new Border(3, strong) } },
  'state-no-room': { hover: { border: new Border(2, strong) } },
  'state-no-room-one-side': { hover: { border: Border.only(4, 6, strong) } },
  'state-past-the-padding': { padding: all(1), border: new Border(1, edge), hover: { border: new Border(4, strong) } },
  'two-states': { focus: { border: new Border(2, ring) }, pressed: { elevation: 2 } },
  'a-state-that-fits-beside-one-that-does-not': {
    padding: all(2),
    hover: { border: new Border(4, strong) },
    pressed: { border: new Border(1, strong) },
  },
  'outline-over-a-border': { border: new Border(1, edge), hover: { border: withPatch(new Border(2, strong), { overlay: true }) } },
  'border-over-an-outline': {
    padding: all(4),
    border: withPatch(new Border(1, edge), { overlay: true }),
    hover: { border: new Border(2, strong) },
  },
  'state-takes-it-away': { border: new Border(1, edge), hover: { border: new Border(0, edge) } },
  'state-takes-an-outline-away': {
    border: withPatch(new Border(1, edge), { overlay: true }),
    hover: { border: new Border(0, edge) },
  },
  'states-of-both-kinds': {
    padding: all(4),
    border: new Border(1, edge),
    populated: { border: withPatch(new Border(2, strong), { overlay: true }) },
    focus: { border: new Border(2, ring) },
    pressed: { border: new Border(0, edge) },
  },
  'a-state-draws-the-only-border': {
    padding: all(4),
    populated: { border: new Border(2, strong) },
    hover: { border: withPatch(new Border(2, strong), { align: 'outside' }) },
  },
  'outline-glides': {
    border: withPatch(new Border(1, edge), { overlay: true }),
    transition: { channels: StyleChannels.colors, durationMs: 200 },
  },
  'cut-out': { cornerRadius: new CornerRadii(4), border: withPatch(new Border(1, edge), { overlay: true, cutout: true }) },
  'cut-out-inside': {
    padding: all(4),
    cornerRadius: new CornerRadii(8),
    border: withPatch(
      new Border(new BorderSide(2, strong), new BorderSide(1, edge, 'dashed'), new BorderSide(2, strong), new BorderSide(1, edge)),
      { cutout: true },
    ),
  },
  'cut-out-on-focus': {
    border: withPatch(new Border(1, edge), { overlay: true }),
    focus: { border: withPatch(new Border(2, ring), { overlay: true, cutout: true }) },
    transition: { channels: StyleChannels.size, durationMs: 200 },
  },
  'cut-out-states': {
    cornerRadius: new CornerRadii(4),
    border: withPatch(new Border(1, edge), { overlay: true }),
    focus: { border: withPatch(new Border(2, ring), { align: 'outside', cutout: true }) },
    pressed: { cornerRadius: new CornerRadii(12) },
  },
  'cut-out-collapsed': {
    cornerRadius: new CornerRadii(4, 4, 0, 0),
    border: withPatch(new Border(1, edge), { cutout: true }),
    collapsed: { border: withPatch(new Border(1, strong), { cutout: true }), cornerRadius: new CornerRadii(8) },
  },
};

/** A border, the web's two twins: each class names one declaration, so equal classes are equal bytes (#712). */
describe('a border’s lowering (C# cross-pin)', () => {
  /** A pinned header whose scrolled style states a border: a state of a node that is no box. */
  const pinned = 'pinned-scrolled';
  const nodeOf = (name: string): unknown =>
    name === pinned
      ? {
          nodeKind: 'pinned',
          offset: 0,
          child: { nodeKind: 'box', style: {} },
          scrolledStyle: { border: Border.only(4, 1, edge) },
        }
      : { nodeKind: 'box', style: cases[name], child: name.startsWith('cut-out') ? mark : undefined };

  /** The child a cut-out box claims (C# twin). */
  const mark = { nodeKind: 'borderCutout', padding: 4, child: { nodeKind: 'box', style: { height: { kind: 'fixed', value: 16 } } } };

  it('holds every case the server wrote', () => {
    expect([...Object.keys(cases), pinned].sort()).toEqual(Object.keys(fixture).sort());
  });

  it.each(Object.entries(fixture))('%s', (name, classes) => {
    const node = lowerVisualNode(nodeOf(name) as VisualNodeValue, ctx);

    expect((node.attributes['class'] ?? '').split(' ').sort()).toEqual(classes.split(' ').sort());
  });
});
