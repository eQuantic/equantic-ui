/**
 * EVERY STYLE MEMBER REACHES THE TWIN AS IT REACHES THE SERVER (#2527).
 *
 * The .NET suite asks every realizer about every member of the style vocabulary, each drawn twice on one stage: as
 * the stage has it, and at a sample. Its web leg reads the server's lowering; this is the twin's half. Hydration
 * adopts the server's markup by its classes, so the twin must lower each probe to the tree the server lowers it to,
 * member by member.
 *
 * The fixture is written by the C# `StyleCoverageFixtureTests` (EQ_UPDATE_STYLE_COVERAGE=1): the stage's box and the
 * arguments of each staged node, and for each probe the member it changes and the value it gives it, each in the form
 * the browser receives it (what EqJson writes, rebuilt by the hydration spec eqc writes for its type, a token as its
 * legs), with the
 * server's lowered tree. Here the stage is built from the twin's own types, each value is laid over it by its member,
 * and the result is lowered and compared. A probe present on one side only fails.
 */

import { describe, expect, it } from 'vitest';
import fixture from './style-coverage.fixture.json';
import { photonTheme } from './design-system.generated';
import { lowerVisualNode } from './lowering';
import { measurePhotonText, setPhotonTheme } from './photon-context';
import * as runtime from './runtime-exports';
import { hydrate, type HydrationSpec } from '../utils/hydrate';
import type { HtmlNode } from '../core/types';
import { ColorToken, TypeScale } from './value-types';
import { Box, BorderCutout, BoxStyle, Column, Icon, IconGlyph, Positioned, Row, Stack, Text, type VisualNode } from './vocabulary';

setPhotonTheme(photonTheme);

/** The C# `StyleStage.StripeB`, the bar's colour. */
const STRIPE_B = new ColorToken({ r: 0xf0, g: 0xd0, b: 0x40, a: 255 }, { r: 0x40, g: 0x60, b: 0xf0, a: 255 });

interface Wired {
  spec: string;
  value: unknown;
}

interface Probe {
  root: string;
  member: string;
  index?: number;
  spec: string;
  value: unknown;
  /** The box the probe is asked of, where it is not the stage's. */
  box?: unknown;
  tree: unknown;
  /** What the wire drops of the value, when it reaches the browser short: a defect of the web its baseline lists. */
  lost?: string;
}

const pinned = fixture as unknown as {
  stage: { box: Wired; nodes: Record<string, Wired[]> };
  specs: Record<string, string>;
  probes: Record<string, Probe>;
};

/** The runtime's exports by name, which the hydration specs eqc writes name their twins by. */
const scope = Object.entries(runtime as Record<string, unknown>).filter(([name]) => /^[A-Za-z_$][\w$]*$/.test(name));

/** A spec literal eqc wrote, evaluated against the twins it names, as a transpiled module imports them. */
const specOf = (() => {
  const evaluated = new Map<string, HydrationSpec | null>();
  return (key: string): HydrationSpec | null => {
    if (!evaluated.has(key)) {
      const literal = pinned.specs[key];
      expect(literal, `the fixture holds the spec ${key}`).toBeDefined();
      const build = new Function(...scope.map(([name]) => name), `return (${literal});`) as (...twins: unknown[]) => HydrationSpec | null;
      evaluated.set(key, build(...scope.map(([, twin]) => twin)));
    }
    return evaluated.get(key)!;
  };
})();

/**
 * A token as its legs, built through the twin's constructor as a transpiled component builds one: the wire writes every
 * leg, the More pair included where it equals the standard one, and the constructor keeps that pair only where it
 * differs, which is what the lowering reads to write a contrast variant.
 */
function asBuilt(value: unknown): unknown {
  if (value instanceof ColorToken) return new ColorToken(value.light, value.dark, value.moreLight, value.moreDark);
  if (Array.isArray(value)) return value.map(asBuilt);
  if (value !== null && typeof value === 'object') {
    for (const key of Object.keys(value)) {
      const held = (value as Record<string, unknown>)[key];
      const built = asBuilt(held);
      if (built !== held) (value as Record<string, unknown>)[key] = built;
    }
  }
  return value;
}

/** A value from the wire, rebuilt as the browser rebuilds it, its tokens as their legs. */
const received = (value: unknown, key: string): unknown => {
  const spec = specOf(key);
  return spec === null || value === null ? value : asBuilt(hydrate(value, spec));
};

/** The C# `StyleStage.Staged`: the box holding, with nothing named of their own, a line of an icon and a text, a bar
 * wider than the box, and a paragraph that wraps; keyed. */
function staged(style: BoxStyle): VisualNode {
  const line = new Row(4);
  line.add(new Icon(new IconGlyph('square', 'M4 4h16v16H4z')));
  line.add(new Text('A line'));
  // A child on the top edge, which a border that states a cutout makes way for (C# twin, #3011).
  const straddling = new Stack();
  straddling.height = runtime.SizeValue.fixed(0);
  straddling.add(new Positioned(new BorderCutout(new Box(new BoxStyle({ width: 40, height: 16 }))), -16, null, null, 8));
  const content = new Column(2);
  content.add(straddling);
  content.add(line);
  content.add(new Box(new BoxStyle({ width: 220, height: 6, background: STRIPE_B })));
  content.add(new Text('A paragraph that wraps onto lines'));
  const box = new Box(style, content);
  box.key = 'style-stage';
  return box;
}

/** The stage with the probe's member at its value: the staged box, or the staged node. */
function subject(probe: Probe): VisualNode {
  if (probe.root === 'BoxStyle') {
    const style = received(probe.box ?? pinned.stage.box.value, pinned.stage.box.spec) as BoxStyle;
    const changed = Object.assign(Object.create(Object.getPrototypeOf(style)) as BoxStyle, style, {
      [probe.member]: received(probe.value, probe.spec),
    });
    return staged(changed);
  }
  const args = pinned.stage.nodes[probe.root].map(({ spec, value }) => received(value, spec));
  args[probe.index!] = received(probe.value, probe.spec);
  const Twin = (runtime as Record<string, unknown>)[probe.root] as new (...args: unknown[]) => VisualNode;
  expect(Twin, `the twin exports ${probe.root}`).toBeDefined();
  // A trailing undefined is an omitted argument, which the twin's own default fills as the C# one does.
  while (args.length > 0 && args[args.length - 1] === undefined) args.pop();
  return new Twin(...args);
}

const lower = (node: VisualNode): HtmlNode =>
  lowerVisualNode(node as never, {
    textPrimary: photonTheme.textPrimary,
    componentContext: { theme: photonTheme, typeScale: TypeScale.none, measureText: measurePhotonText },
  });

/** A lowered node as the C# half writes it: attributes and event names sorted, the class list a sorted set. */
function canonical(node: HtmlNode): unknown {
  const attrs: Record<string, string> = {};
  for (const key of Object.keys(node.attributes ?? {}).sort()) {
    const value = node.attributes[key];
    if (value === undefined || value === null) continue;
    attrs[key] = key === 'class' ? value.split(' ').filter(Boolean).sort().join(' ') : value;
  }
  const result: Record<string, unknown> = { tag: node.tag };
  if (node.key !== undefined && node.key !== null) result.key = node.key;
  if (node.textContent !== undefined && node.textContent !== null) result.text = node.textContent;
  result.attrs = attrs;
  result.events = Object.keys(node.events ?? {}).sort();
  result.children = (node.children ?? []).map(canonical);
  return result;
}

describe('style coverage: the twin lowers every style probe as the server does', () => {
  const probes = Object.entries(pinned.probes);

  it('replays the probes the server pins', () => {
    expect(probes.length).toBeGreaterThan(100);
  });

  for (const [name, probe] of probes) {
    if (probe.lost) {
      // A value the browser receives short is a line of the web's baseline, and its probe still runs inverted: the day
      // the twin lowers it as the server does, this fails and the line comes out.
      it(`${name} reaches the browser short (${probe.lost}), as the web's baseline says`, () => {
        let actual: unknown;
        try {
          actual = canonical(lower(subject(probe)));
        } catch {
          actual = undefined;
        }
        expect(JSON.stringify(actual), `${name} now lowers as the server does: remove its line from the web's baseline`)
          .not.toEqual(JSON.stringify(probe.tree));
      });
      continue;
    }
    it(`${name} lowers identically`, () => {
      const actual = canonical(lower(subject(probe)));
      if (process.env.EQ_PARITY_DIFF && JSON.stringify(actual) !== JSON.stringify(probe.tree)) {
        console.log(`\n=== ${name}\n--- C#\n${JSON.stringify(probe.tree, null, 1)}\n--- twin\n${JSON.stringify(actual, null, 1)}`);
      }
      expect(actual, `${name}: the twin lowers the probe otherwise than the server`).toEqual(probe.tree);
    });
  }
});
