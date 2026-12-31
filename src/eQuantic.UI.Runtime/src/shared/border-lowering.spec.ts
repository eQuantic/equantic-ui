import { describe, expect, it } from 'vitest';
import fixture from './border-lowering.fixture.json';
import { lowerVisualNode, type LoweringContext } from './lowering';
import { photonTheme } from './design-system.generated';
import type { VisualNodeValue } from './nodes';
import { withPatch } from '../utils/with-patch';
import { Border, BorderSide, CornerRadii, EdgeInsets, Space, SpaceScale, StyleChannels, type AppTheme } from './value-types';
import * as vocabulary from './vocabulary';

const ctx: LoweringContext = { textPrimary: photonTheme.textPrimary };

const edge = photonTheme.border;
const strong = photonTheme.borderStrong;
const ring = photonTheme.focusRing;
const all = (value: number | Space) => EdgeInsets.all(value);
const S1 = new Space('s1', 1);
const S4 = new Space('s4', 1);

/** A state's border a step of the scale is too narrow for on the 4dp grid, and wide enough for on a 6dp one. */
const pastAStep = { padding: all(S1), hover: { border: new Border(5, strong) } };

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
  'centred-on-a-step': { padding: all(S4), border: withPatch(new Border(2, strong), { align: 'center' }) },
  'state-takes-a-step': { padding: EdgeInsets.symmetric(S4, 4), border: new Border(1, edge), hover: { border: new Border(3, strong) } },
  'state-past-a-step': pastAStep,
  'outline-glides': {
    border: withPatch(new Border(1, edge), { overlay: true }),
    transition: { channels: StyleChannels.colors, durationMs: 200 },
  },
};

/** A border, the web's two twins: each class names one declaration, so equal classes are equal bytes (#712). */
describe('a border’s lowering (C# cross-pin)', () => {
  /** A pinned header whose scrolled style states a border: a state of a node that is no box. */
  const pinned = 'pinned-scrolled';
  /** The same box in a section on a 6dp grid. */
  const onItsSectionsScale = 'state-fits-a-step-of-its-section';
  const nodeOf = (name: string): unknown => {
    if (name === pinned)
      return {
        nodeKind: 'pinned',
        offset: 0,
        child: { nodeKind: 'box', style: {} },
        scrolledStyle: { border: Border.only(4, 1, edge) },
      };
    if (name === onItsSectionsScale) {
      const six = { ...photonTheme, spacing: SpaceScale.onGrid(6) } as AppTheme;
      return new vocabulary.Theme(six, { nodeKind: 'box', style: pastAStep } as unknown as vocabulary.VisualNode);
    }
    return { nodeKind: 'box', style: cases[name] };
  };

  it('holds every case the server wrote', () => {
    expect([...Object.keys(cases), pinned, onItsSectionsScale].sort()).toEqual(Object.keys(fixture).sort());
  });

  it.each(Object.entries(fixture))('%s', (name, classes) => {
    const node = lowerVisualNode(nodeOf(name) as VisualNodeValue, ctx);

    expect((node.attributes['class'] ?? '').split(' ').sort()).toEqual(classes.split(' ').sort());
  });
});
