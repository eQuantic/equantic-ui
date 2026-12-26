/**
 * The SVG a drawing's shapes are written with, and the tile a `DrawingPattern` repeats as a data URL
 * (#1937) — the twins of the C# `DrawingElements`, `TileArtwork`, `SvgMarkup` and `DataUrl`, which
 * write the same bytes, so a tile's layer hashes to the same atomic class on both producers.
 *
 * A leaf beside `lowering`: it imports the CSS spellings and the hash and nothing that imports it.
 */

import type { HtmlNode } from '../core/types';
import { hex, num } from './css-values';
import { NameProbes, hashName, hashState } from './style-atomizer';
import type { ColorValue, VectorDrawingValue, VectorGradientValue, VectorPaintValue } from './nodes';

/** Whether a paint is a run of colours rather than one — the twin of `VectorPaint.IsGradient`. */
export function isGradient(value: { readonly kind: string; readonly gradient?: VectorGradientValue | null }): boolean {
  return (value.kind === 'linearGradient' || value.kind === 'radialGradient') && !!value.gradient;
}

/**
 * What makes a gradient run what it is, as text — byte for byte with the C# realizer's `WebRealizer.GradientText`: the
 * key a registry owns an id by, and what the id's first proposal hashes.
 */
export function gradientText(run: VectorGradientValue): string {
  let text = `${run.userSpace ? 'u' : 'o'}|${num(run.x1)},${num(run.y1)},${num(run.x2)},${num(run.y2)},${num(run.radius)}`;
  for (const stop of run.stops) text += `|${num(stop.offset)}:${hex(stop.color)}`;
  return text;
}

/**
 * The id a run PROPOSES on `probe`, from the hash's `state` over its text, byte for byte with the C#
 * `WebRealizer.GradientId`: the FNV hash of everything that makes the run what it is. Content-addressed rather than
 * counted — SSR and this twin do not agree about how many drawings came before, and a mismatched id repaints every path
 * that names it. Probe 0 is the hash of the text, probe n
 * the hash of the text, `\u0004` and n. A hash only proposes: the registry that holds the definitions owns the ids
 * ({@link GradientRegistry}, #1947).
 */
export function gradientId(state: number, probe: number): string {
  return `eq-g-${hashName(state, probe)}`;
}

/**
 * The paint servers one document declares, which OWN their ids — the twin of the C# `GradientSink` and the same rule the
 * atomic registry follows: a run's id is the first of its probe sequence that is free or already its own, so two runs
 * that share a hash are two definitions and each shape names its own.
 *
 * `served` holds the definitions the server declared, by id: a served id is the run's when the definition the run would
 * be written as is the served one, attribute by attribute, and another run's for good when it is not. They are asked for
 * by content, once a run. The browser then takes the id the server gave the run, whatever order either side met the runs
 * in, and the page carries no byte for it. `onMint` is told each definition this registry mints, the ones the document
 * does not hold yet.
 */
export class GradientRegistry {
  private readonly ids = new Map<string, string>();
  private readonly taken: Set<string>;
  private readonly adopted = new Map<string, string>();
  private readonly probes = new NameProbes();

  constructor(
    served: ReadonlyMap<string, Element>,
    private readonly onMint: (id: string, paint: VectorPaintValue) => void,
  ) {
    this.taken = new Set(served.keys());
    for (const [id, held] of served) this.adopted.set(heldText(held), id);
  }

  /** Declares the paint's run for the document, once, and answers the id its shapes name. */
  add(paint: VectorPaintValue): string {
    const text = gradientText(paint.gradient!);
    // The kind is part of what a definition is: a linear and a radial run of one text are two elements.
    const identity = `${paint.kind}|${text}`;
    let id = this.ids.get(identity);
    if (id !== undefined) return id;
    id = this.adopted.get(writtenText(gradientElement('', paint)));
    if (id === undefined) {
      id = this.probes.take(hashState(text), gradientId, this.taken);
      this.onMint(id, paint);
    }
    this.ids.set(identity, id);
    return id;
  }
}

/** What a definition says, whatever id it is declared under: its tag, its attributes in one order and its children. */
function definitionText(tag: string, attributes: [string, string | undefined][], children: string[]): string {
  const said = attributes.filter(([name, value]) => name !== 'id' && value !== undefined).sort(([a], [b]) => (a < b ? -1 : 1));
  return JSON.stringify([tag.toLowerCase(), said, children]);
}

/** A definition the document holds. */
function heldText(held: Element): string {
  return definitionText(
    held.localName,
    Array.from(held.attributes, (attribute) => [attribute.name, attribute.value]),
    Array.from(held.children, heldText),
  );
}

/** The definition a run is written as. */
function writtenText(node: HtmlNode): string {
  return definitionText(node.tag, Object.entries(node.attributes), node.children.map((child) => writtenText(child as HtmlNode)));
}

/** The C# `WebRealizer.PaintCss`: a paint as an SVG paint. A gradient names the id `gradients` owns for its run. */
function paintCss(value: VectorPaintValue, gradients: GradientRegistry): string {
  return value.kind === 'inherit'
    ? 'currentColor'
    : value.kind === 'solid'
      ? hex(value.color)
      : isGradient(value)
        ? `url(#${gradients.add(value)})`
        : 'none';
}

/** One paint server, in SVG's own words — the twin of the C# GradientElement. */
export function gradientElement(id: string, paint: VectorPaintValue): HtmlNode {
  const run = paint.gradient!;
  const radial = paint.kind === 'radialGradient';
  const attributes: Record<string, string | undefined> = { id };
  if (radial) {
    attributes['cx'] = num(run.x1);
    attributes['cy'] = num(run.y1);
    attributes['r'] = num(run.radius);
  } else {
    attributes['x1'] = num(run.x1);
    attributes['y1'] = num(run.y1);
    attributes['x2'] = num(run.x2);
    attributes['y2'] = num(run.y2);
  }
  if (run.userSpace) attributes['gradientUnits'] = 'userSpaceOnUse';

  return {
    tag: radial ? 'radialGradient' : 'linearGradient',
    attributes,
    events: {},
    children: run.stops.map((stop) => {
      const stopAttributes: Record<string, string | undefined> = {
        offset: num(stop.offset),
        'stop-color': hex({ ...stop.color, a: 255 }),
      };
      if (stop.color.a < 255) stopAttributes['stop-opacity'] = num(stop.color.a / 255);
      return { tag: 'stop', attributes: stopAttributes, events: {}, children: [] };
    }),
  };
}

/**
 * The C# `DrawingElements.Shapes`: one `<path>` per shape, with the paint the artwork chose — the
 * picture alone, shared by the inline drawing and the tile. `currentColor` stays the WORD, so the
 * colour of whatever holds the shapes answers it. A gradient names the id `gradients` owns for its run, and the run is
 * declared there as the shape is painted.
 */
export function drawingShapes(artwork: VectorDrawingValue, gradients: GradientRegistry): HtmlNode[] {
  // `currentColor` has no alpha of its own — the C# realizer says why, and the two must agree.
  const alpha = (value: VectorPaintValue): number => (value.kind === 'none' ? 0 : value.color.a / 255);
  return (artwork.shapes ?? []).map((shape) => {
    const attributes: Record<string, string | undefined> = { d: shape.path, fill: paintCss(shape.fill, gradients) };
    if (shape.fill.kind === 'inherit' && alpha(shape.fill) < 1) attributes['fill-opacity'] = num(alpha(shape.fill));
    if (shape.stroke.kind !== 'none') {
      attributes['stroke'] = paintCss(shape.stroke, gradients);
      if (shape.stroke.kind === 'inherit' && alpha(shape.stroke) < 1)
        attributes['stroke-opacity'] = num(alpha(shape.stroke));
      attributes['stroke-width'] = num(shape.strokeWidth);
      attributes['stroke-linecap'] = 'round';
      attributes['stroke-linejoin'] = 'round';
    }
    if (shape.evenOdd) attributes['fill-rule'] = 'evenodd';
    if (shape.opacity < 1) attributes['opacity'] = num(shape.opacity);
    return { tag: 'path', attributes, events: {}, children: [] };
  });
}

/** The C# `DrawingElements.Inherits`: whether a shape is painted in the colour that holds it. */
export function drawingInherits(artwork: VectorDrawingValue): boolean {
  return (artwork.shapes ?? []).some((shape) => shape.fill.kind === 'inherit' || shape.stroke.kind === 'inherit');
}

/**
 * The C# `TileArtwork.Document`: the tile's standalone SVG, the artwork on its own grid, its shapes in
 * one group below an opacity of 1, and `color` stated only when a shape inherits it.
 */
export function tileArtwork(artwork: VectorDrawingValue, opacity: number, tint: ColorValue): HtmlNode {
  const attributes: Record<string, string | undefined> = {
    xmlns: 'http://www.w3.org/2000/svg',
    viewBox: `${num(artwork.minX)} ${num(artwork.minY)} ${num(artwork.width)} ${num(artwork.height)}`,
    width: num(artwork.width),
    height: num(artwork.height),
    preserveAspectRatio: 'none',
    fill: 'none',
  };
  if (drawingInherits(artwork)) attributes['color'] = hex(tint);
  const children: HtmlNode[] = [];
  // The tile is a document of its own, so its gradients are declared in a registry of its own.
  const runs = new Map<string, VectorPaintValue>();
  const shapes = drawingShapes(artwork, new GradientRegistry(new Map(), (id, value) => runs.set(id, value)));
  if (runs.size > 0)
    children.push({
      tag: 'defs',
      attributes: {},
      events: {},
      children: [...runs].map(([id, value]) => gradientElement(id, value)),
    });
  if (opacity < 1) children.push({ tag: 'g', attributes: { opacity: num(opacity) }, events: {}, children: shapes });
  else children.push(...shapes);
  return { tag: 'svg', attributes, events: {}, children };
}

/**
 * The C# `SvgMarkup`: attributes single-quoted in the order they were set, `&`, `'` and `<` as
 * entities, an element with no child closed on itself, and no whitespace between elements.
 */
export function svgMarkup(node: HtmlNode): string {
  let text = `<${node.tag}`;
  for (const [name, value] of Object.entries(node.attributes)) {
    if (value === undefined) continue;
    text += ` ${name}='${value.replace(/[&'<]/g, (c) => (c === '&' ? '&amp;' : c === "'" ? '&apos;' : '&lt;'))}'`;
  }
  if (node.children.length === 0) return `${text}/>`;
  return `${text}>${node.children.map((child) => svgMarkup(child as HtmlNode)).join('')}</${node.tag}>`;
}

const UTF8 = new TextEncoder();

/**
 * The C# `DataUrl.Encode`, by its table: `%`, `#`, `"`, `<`, `>`, every control character (0 to 31,
 * and 127) and every character past ASCII, as its UTF-8 bytes, become `%XX` with uppercase digits,
 * and everything else stays as it is. Not `encodeURIComponent`, which leaves `'()*!` where .NET's
 * own escaping does not, and escapes far more than this needs.
 */
export function dataUrlText(text: string): string {
  let out = '';
  for (const character of text) {
    const code = character.codePointAt(0)!;
    if (code < 0x80) {
      out += code < 0x20 || code === 0x7f || '%#"<>'.includes(character) ? escapeByte(code) : character;
    } else {
      for (const byte of UTF8.encode(character)) out += escapeByte(byte);
    }
  }
  return out;
}

function escapeByte(byte: number): string {
  return `%${byte.toString(16).toUpperCase().padStart(2, '0')}`;
}

/**
 * The C# `DataUrl.Css`: a URL as a CSS `url("…")`, a CSS string where `\` and `"` are escaped with a
 * backslash, and every control character (0 to 31, and 127), `{` and `}` as its code point in
 * hexadecimal and a space (`\A `, `\1 `, `\7B `). A raw control or brace was read as part of the
 * sheet's structure when its text was read again (the server's state marker, this registry's
 * adoption of `.class{`), not as part of the URL.
 */
export function cssUrl(url: string): string {
  let out = 'url("';
  for (const c of url) {
    const code = c.codePointAt(0)!;
    out +=
      c === '\\' || c === '"' ? `\\${c}`
        : code < 0x20 || code === 0x7f || c === '{' || c === '}' ? `\\${code.toString(16).toUpperCase()} `
          : c;
  }
  return `${out}")`;
}

/** The C# data URL of a tile's document: `data:image/svg+xml,` and its markup through the table. */
export function svgDataUrl(document: HtmlNode): string {
  return `data:image/svg+xml,${dataUrlText(svgMarkup(document))}`;
}
