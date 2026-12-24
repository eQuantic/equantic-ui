import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { NameProbes, hashState } from './style-atomizer';
import { Drawing, VectorDrawing, VectorGradient, VectorPaint, VectorShape, VectorStop } from './vocabulary';
import { gradientId, gradientText } from './lowering';
import type { HtmlNode } from '../core/types';

/**
 * An id names one run (#1947): the registry that holds the document's definitions owns its ids, as the atomic registry
 * owns its classes. Two runs whose texts hash alike are two definitions, each shape names its own, and a container the
 * server declared is adopted run by run, whatever order the browser meets the runs in.
 */
const stops = [new VectorStop(0, { r: 0, g: 0, b: 0, a: 255 }), new VectorStop(1, { r: 255, g: 255, b: 255, a: 255 })];
// Two runs whose text hashes to one id, measured by the first test.
const ONE = new VectorGradient(0, 46, 3494, 916, 0, true, stops);
const TWO = new VectorGradient(0, 8, 3929, 199, 0, true, stops);

const drawing = (...runs: VectorGradient[]) =>
  new Drawing(
    new VectorDrawing(
      0,
      0,
      10,
      10,
      runs.map((run, i) => new VectorShape(`M${i} 0H${i + 1}V10H${i}Z`, VectorPaint.gradients('linearGradient', run))),
    ),
    100,
    100,
  );

const walk = (node: HtmlNode): HtmlNode[] => [node, ...node.children.flatMap((child) => walk(child as HtmlNode))];

const definitions = () => [...document.querySelectorAll('#eq-vectors linearGradient, #eq-vectors radialGradient')];

describe('a gradient id names one run (#1947)', () => {
  beforeEach(() => {
    document.body.innerHTML = '';
    document.head.innerHTML = '';
  });

  it('measures the runs against the hash', () => {
    expect(gradientId(hashState(gradientText(ONE)), 0)).toBe(gradientId(hashState(gradientText(TWO)), 0));
  });

  it.each([false, true])('declares two runs that share an id twice, each shape naming its own (reversed: %s)', (reversed) => {
    const [first, second] = reversed ? [TWO, ONE] : [ONE, TWO];
    const svg = drawing(first, second).render() as HtmlNode;

    const declared = definitions();
    expect(declared.map((definition) => definition.id)).toHaveLength(2);
    expect(new Set(declared.map((definition) => definition.id)).size).toBe(2);
    expect(declared.map((definition) => definition.getAttribute('x2'))).toEqual([String(first.x2), String(second.x2)]);
    const fills = walk(svg)
      .filter((node) => node.tag === 'path')
      .map((path) => path.attributes['fill']);
    expect(fills).toEqual(declared.map((definition) => `url(#${definition.id})`));
  });

  it('walks a hash once for the runs that share it, whose names the document already holds or not', () => {
    const take = vi.spyOn(NameProbes.prototype, 'take');
    try {
      drawing(ONE, TWO, ONE).render();
      expect(take.mock.results.map((result) => result.value)).toEqual(definitions().map((definition) => definition.id));
      expect(new Set(take.mock.contexts).size, 'one walk for the document').toBe(1);
    } finally {
      take.mockRestore();
    }
  });

  it('keeps the id a run was given when it is painted again', () => {
    drawing(ONE, TWO).render();
    const before = definitions().map((definition) => definition.id);
    const svg = drawing(TWO, ONE).render() as HtmlNode;

    expect(definitions().map((definition) => definition.id)).toEqual(before);
    const fills = walk(svg).filter((node) => node.tag === 'path').map((path) => path.attributes['fill']);
    expect(fills).toEqual([`url(#${before[1]})`, `url(#${before[0]})`]);
  });
});

interface ServedNode {
  tag: string;
  attributes: Record<string, string>;
  children: ServedNode[];
}

interface ServedRun {
  kind: 'linearGradient' | 'radialGradient';
  id: string;
  gradient: {
    userSpace: boolean;
    x1: number;
    y1: number;
    x2: number;
    y2: number;
    radius: number;
    stops: { offset: number; color: { r: number; g: number; b: number; a: number } }[];
  };
}

describe('a container the server declared is adopted run by run (#1947)', () => {
  // What the C# `GradientSink` wrote for these runs (VectorGradientTests, EQ_UPDATE_GRADIENT_FIXTURE=1): the container's
  // elements as the server wrote them, and the id it gave each run.
  const served = JSON.parse(
    readFileSync(join(__dirname, '__fixtures__', 'vector-gradient-served.json'), 'utf8'),
  ) as { runs: ServedRun[]; container: ServedNode };

  const SVG_NS = 'http://www.w3.org/2000/svg';
  const build = (node: ServedNode): Element => {
    const element = document.createElementNS(SVG_NS, node.tag);
    for (const [name, value] of Object.entries(node.attributes)) element.setAttribute(name, value);
    for (const child of node.children) element.appendChild(build(child));
    return element;
  };

  beforeEach(() => {
    document.body.innerHTML = '';
    document.head.innerHTML = '';
    document.body.appendChild(build(served.container));
  });

  it('has the runs the server declared', () => {
    expect(served.runs.length).toBeGreaterThan(2);
    expect(definitions()).toHaveLength(served.runs.length);
  });

  it('names each run by the id the server gave it, in the order opposite to the server, and declares nothing again', () => {
    const before = definitions();
    const paints = [...served.runs].reverse().map((run) => {
      const g = run.gradient;
      return VectorPaint.gradients(
        run.kind,
        new VectorGradient(g.x1, g.y1, g.x2, g.y2, g.radius, g.userSpace, g.stops.map((stop) => new VectorStop(stop.offset, stop.color))),
      );
    });
    const svg = new Drawing(
      new VectorDrawing(0, 0, 10, 10, paints.map((paint, i) => new VectorShape(`M${i} 0H${i + 1}V10H${i}Z`, paint))),
      100,
      100,
    ).render() as HtmlNode;

    const fills = walk(svg).filter((node) => node.tag === 'path').map((path) => path.attributes['fill']);
    expect(fills).toEqual([...served.runs].reverse().map((run) => `url(#${run.id})`));
    expect(definitions(), 'every run was the server\'s, so none was declared again').toEqual(before);
  });

  it('gives a run the server did not declare an id no served run holds', () => {
    const [first, second] = served.runs;
    expect(second.id, 'the fixture starts with the two runs that share a hash').not.toBe(first.id);
    const paint = (run: ServedRun) =>
      VectorPaint.gradients(
        run.kind,
        new VectorGradient(run.gradient.x1, run.gradient.y1, run.gradient.x2, run.gradient.y2, run.gradient.radius, run.gradient.userSpace,
          run.gradient.stops.map((stop) => new VectorStop(stop.offset, stop.color))),
      );
    document.getElementById(second.id)!.remove();
    const paths = [second, first].map((run, i) => new VectorShape(`M${i} 0H${i + 1}V10H${i}Z`, paint(run)));
    const svg = new Drawing(new VectorDrawing(0, 0, 10, 10, paths), 100, 100).render() as HtmlNode;

    const fills = walk(svg).filter((node) => node.tag === 'path').map((path) => path.attributes['fill']);
    expect(fills).toEqual([`url(#${second.id})`, `url(#${first.id})`]);
    expect(document.getElementById(second.id)!.getAttribute('x2')).toBe(String(second.gradient.x2));
    expect(document.getElementById(first.id)!.getAttribute('x2')).toBe(String(first.gradient.x2));
  });
});
