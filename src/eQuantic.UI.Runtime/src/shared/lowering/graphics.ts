/**
 * The lowering of what a node draws: icons, vectors, images, spinners and artwork (C# twin: `WebLoweringVisitor.Graphics.cs`).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { installPressKeys } from '../../dom/press-keys';
import { num, tokenValue } from '../css-values';
import { GradientRegistry, drawingShapes, gradientElement } from '../tile-artwork';
import { artworkAspect } from '../value-types';
import { atomizePseudo } from '../style-atomizer';
import type { ColorTokenValue, DrawingNode, IconGlyphValue, IconNode, ImageNode, SizeValueValue, SpinnerNode, StyleDiffValue, VectorPaintValue, VectorShapeValue } from '../nodes';
import type { LoweringContext, LoweringStrategy } from './registry';
import { FILLS_WIDTH, INK, atomicAttrs, px, radiusValue, rigid, sizeValue, solidColor, type StyleEntries } from './styles';

/** Whether a side says its own extent: every one but a fill and one left out (C# `Stated`). */
const stated = (size: SizeValueValue): boolean => size.kind !== 'fill' && size.kind !== 'hug';

/**
 * The declarations an image's box is laid out by before its file is read (C# twin: `ImageBox`, #682), and whether both
 * sizes are pixels. A size the box does not give is computed from the other where that one is a number, and otherwise
 * left to `fit-content` and the ratio, so no line stretches the axis the aspect decides. The ratio is a bare number,
 * never `auto`; an image whose sizes say nothing of its shape, or whose height fills with its width left out, takes no
 * extent from its picture (`contain: size`).
 */
function imageBox(node: ImageNode, horizontalAxis: boolean | null): { box: StyleEntries; inPixels: boolean } {
  const aspect = node.aspect;
  let width: SizeValueValue = node.width;
  let height: SizeValueValue = node.height;
  let fitWidth = false;
  let fitHeight = false;
  if (width.kind === 'hug' && height.kind === 'hug') {
    width = fixedSize(node.source.width);
    height = fixedSize(node.heightAt(node.source.width));
  } else if (height.kind === 'hug') {
    if (width.kind === 'fixed') height = fixedSize(node.heightAt(width.value));
    else fitHeight = true;
  } else if (width.kind === 'hug') {
    if (height.kind === 'fixed') width = fixedSize(node.widthAt(height.value));
    else fitWidth = true;
  }

  const inPixels = width.kind === 'fixed' && height.kind === 'fixed';
  // A height that fills with the width left out takes nothing from the picture that might arrive (C# twin).
  const filledHeight = fitWidth && height.kind === 'fill';
  return {
    inPixels,
    box: {
      // Every image is a block, as a drawing is: an inline one leaves the text line's descent under it.
      display: 'block',
      width: fitWidth ? 'fit-content' : sizeValue(width),
      height: fitHeight ? 'fit-content' : sizeValue(height, true),
      'aspect-ratio': !inPixels && aspect > 0 ? num(aspect) : undefined,
      contain: !inPixels && (aspect <= 0 || filledHeight) ? 'size' : undefined,
      'contain-intrinsic-size':
        filledHeight && node.source.width > 0
          ? `${px(node.source.width)} ${px(node.heightAt(node.source.width))}`
          : undefined,
      // A filling one may shrink, as every filling box may.
      'min-width': width.kind === 'fill' ? '0' : undefined,
      'min-height': height.kind === 'fill' ? '0' : undefined,
      // A size along the line that is stated or that the ratio derives is not squeezed; one across it says nothing
      // of what the line may take (C# twin). With no line known it is as a box.
      'flex-shrink':
        horizontalAxis === null
          ? rigid(width, height)
          : (horizontalAxis ? stated(width) || fitWidth : stated(height) || fitHeight)
            ? '0'
            : undefined,
    },
  };
}

const fixedSize = (value: number): SizeValueValue => ({ kind: 'fixed', value }) as SizeValueValue;

/** Spec A11 mirror: an <img> whose box is written before its file arrives (`imageBox`), with object-fit and the rrect
 * clip. */
export function lowerImage(node: ImageNode, horizontalAxis: boolean | null): HtmlNode {
  const fit = node.fit === 'contain' ? 'contain' : node.fit === 'stretch' ? 'fill' : 'cover';
  const radius = node.cornerRadius;
  const hasRadius =
    !!radius &&
    (radius.topLeft > 0 || radius.topRight > 0 || radius.bottomRight > 0 || radius.bottomLeft > 0);
  // The focal point and the zoom (C# twin, #1785): `object-position` holds the picture's point at the
  // same fraction of the box, a scale around it zooms, and a zoomed picture is clipped by a frame of the
  // box's size that carries the radius. Each fraction is the single product the server writes.
  const focal = node.focalPoint ?? { x: 0.5, y: 0.5 };
  const zoom = node.zoom ?? 1;
  const zoomed = zoom !== 1;
  const held = Math.fround(focal.x) !== 0.5 || Math.fround(focal.y) !== 0.5 || zoomed;
  const origin = held ? `${num(Math.fround(focal.x) * 100)}% ${num(Math.fround(focal.y) * 100)}%` : undefined;
  const radiusCss = hasRadius && radius ? radiusValue(radius) : undefined;
  const { box, inPixels } = imageBox(node, horizontalAxis);
  // Inside a zoom's frame the picture is the box's pixels where both are known, and the frame's whole otherwise.
  const sizing = atomicAttrs({
    ...(zoomed
      ? { display: 'block', width: inPixels ? box['width'] : '100%', height: inPixels ? box['height'] : '100%' }
      : { ...box, 'border-radius': radiusCss }),
    'object-fit': fit,
    'object-position': origin,
    transform: zoomed ? `scale(${num(zoom)})` : undefined,
    'transform-origin': zoomed ? origin : undefined,
  }, node.width.kind === 'fill' ? `${INK} ${FILLS_WIDTH}` : INK);
  const framed = (picture: HtmlNode): HtmlNode =>
    zoomed
      ? {
          tag: 'span',
          attributes: { ...atomicAttrs({ ...box, overflow: 'hidden', 'border-radius': radiusCss }) },
          events: {},
          children: [picture],
        }
      : picture;
  const light: HtmlNode = {
    tag: 'img',
    attributes: { ...sizing, src: node.source.location, alt: node.label ?? '' },
    events: {},
    children: [],
  };
  if (!node.darkSource?.location) return framed(light);

  // A PAIR of artworks (C# twin): both ship, the generated .eq-themed-* rules show one — the OS
  // preference by default, the app's forced data-theme when it set one.
  light.attributes['class'] = light.attributes['class']
    ? `${light.attributes['class']} eq-themed-light`
    : 'eq-themed-light';
  // The dark artwork takes the light one's SIZING as well as its own class (C# twin: one Style for
  // both). Spread first and then replaced, the class lost the sizing, so on a client-rendered page in
  // dark mode the artwork drew at its natural size.
  const dark: HtmlNode = {
    tag: 'img',
    attributes: {
      ...sizing,
      class: sizing.class ? `${sizing.class} eq-themed-dark` : 'eq-themed-dark',
      src: node.darkSource.location,
      alt: node.label ?? '',
    },
    events: {},
    children: [],
  };
  return framed({
    tag: 'span',
    attributes: { ...atomicAttrs({ display: 'contents' }) },
    events: {},
    children: [light, dark],
  });
}

/** The one revolution the eight bars stagger over — the C# `Spinner.RevolutionMs`, which divides by
 * eight into each bar's delay. A hand copy, and it may be one: the delays decide the atomic class
 * NAMES, and both suites pin those literally, so a value that drifts from the C# one fails on both
 * sides rather than quietly staggering by a different amount. */
const RevolutionMs = 800;

/** Spec B15 mirror: 8 rrect bars in the 16 viewBox, phase stagger via per-bar negative
 * animation-delays over the generated 800ms fade — byte parity with the C# SSR realizer. */
export function lowerSpinner(node: SpinnerNode): HtmlNode {
  const svg: HtmlNode = {
    tag: 'svg',
    attributes: {
      ...atomicAttrs(
        {
          width: px(node.size),
          height: px(node.size),
          color: node.color ? tokenValue(node.color) : undefined,
        },
        `${INK} eq-spinner`,
      ),
      viewBox: '0 0 16 16',
      fill: 'currentColor',
      'aria-hidden': 'true',
    },
    events: {},
    children: [],
  };
  for (let i = 0; i < 8; i++) {
    svg.children.push({
      tag: 'rect',
      attributes: {
        // DECLARATIONS, not a string: the C# twin sets `AnimationDelay` on an HtmlStyle, which the
        // atomizer turns into a shared class, and a hand-built style here made the same bar carry a
        // class from the server and an inline style from the browser. Eight delays means eight
        // classes, reused by every spinner on the page rather than repeated per element.
        //
        // A class only holds this delay because the stylesheet lets it. An inline style outranks
        // every selector, so the string here used to win by accident, while the SERVER's class lost
        // to `.eq-spinner rect` and the bars fell into phase. That rule is longhands now, and a
        // guard in the C# suite keeps anything else from setting a bar's delay.
        ...atomicAttrs({ 'animation-delay': `-${(i * RevolutionMs) / 8}ms` }),
        x: '7',
        y: '0',
        width: '2',
        height: '5',
        rx: '1',
        transform: `rotate(${i * 45} 8 8)`,
      },
      events: {},
      children: [],
    });
  }
  return svg;
}

/** Spec A10 mirror: inline SVG, registry path, fill=currentColor riding the color token. */
export function lowerIcon(node: IconNode, context: LoweringContext): HtmlNode {
  // Its own size, else the box's, else 24 (C# `Icon.SizeUnder`, #1577).
  const size = node.size ?? context.content?.iconSize ?? 24;
  return lowerGlyph(node.glyph, size, size, node.color ?? null, node.label ?? null);
}

/** The shape both an icon and a vector draw as — the C# `LowerGlyph`, box included. */
export function lowerGlyph(
  glyph: IconGlyphValue,
  width: number,
  height: number,
  color: ColorTokenValue | null,
  label: string | null,
): HtmlNode {
  const attributes: Record<string, string | undefined> = {
    ...atomicAttrs({
      // Block, not inline — the C# realizer says why; the two lowerings must agree byte-for-byte.
      display: 'block',
      width: px(width),
      height: px(height),
      color: color ? tokenValue(color) : undefined,
      // A glyph that points along the reading turns where its element reads right to left (C# twin,
      // #1569): the sign is `--eq-inline`, inherited from the nearest [dir], so it stays put inside a
      // dir="ltr" surface and follows a culture switch with no new build. The individual `scale`
      // property composes with any `transform` the glyph's author or parent writes.
      scale: glyph.matchTextDirection ? 'var(--eq-inline, 1) 1' : undefined,
    }, INK),
    viewBox: glyph.viewBox ?? '0 0 24 24',
  };
  // Fill glyphs are alpha masks; stroke glyphs are the outline family (2dp round — spec §07).
  if (glyph.style === 'stroke') {
    attributes['fill'] = 'none';
    attributes['stroke'] = 'currentColor';
    attributes['stroke-width'] = String(glyph.strokeWidth ?? 2);
    attributes['stroke-linecap'] = 'round';
    attributes['stroke-linejoin'] = 'round';
  } else {
    attributes['fill'] = 'currentColor';
  }
  // A10 (C# twin): a labelled glyph announces as an IMAGE — a name with no role is a name the
  // accessibility tree cannot place.
  if (label) {
    attributes['aria-label'] = label;
    attributes['role'] = 'img';
  } else attributes['aria-hidden'] = 'true';

  return {
    tag: 'svg',
    attributes,
    events: {},
    children: [
      {
        tag: 'path',
        // The fill's rule, as the C# twin writes it (#1210).
        attributes: glyph.evenOdd ? { d: glyph.path, 'fill-rule': 'evenodd' } : { d: glyph.path },
        events: {},
        children: [],
      },
    ],
  };
}

/**
 * Mirror of the C# `LowerDrawing`. The shapes the file left as `currentColor` stay the WORD, so the
 * `color` on the wrapper answers them — that is what makes a monochrome mark follow the theme.
 */
/**
 * Every gradient the DOCUMENT paints with, in one container — the twin of the C# GradientSink, and
 * the same shape the atomic styles use: adopt what the server left, add only what is missing.
 *
 * A `<defs>` inside each drawing deduplicates within that drawing and nowhere else, and an
 * AdaptiveNode puts every arm in the page: `url(#id)` binds to the FIRST in document order, which
 * is the arm the media query hides, and a paint server that is not rendered paints nothing.
 *
 * Creating a SECOND container would bring the bug back through the other door — two defs with one
 * id — so the server's is adopted when it is there, and its ids are seeded as already-known.
 */
const SVG_NS = 'http://www.w3.org/2000/svg';

let gradientDefs: Element | null = null;

/** The document's own definitions, which own their ids: rebuilt with the container they were adopted from. */
let documentGradients: GradientRegistry | null = null;

/**
 * The document's registry of paint servers, adopting the container the server left (or making the one container there
 * is) the first time it is asked, and again when the one it adopted is gone.
 */
function gradientRegistry(): GradientRegistry | null {
  if (typeof document === 'undefined') return null;
  // Cached, but only while the container is still IN the document: a detached container answers appendChild
  // happily and paints nothing, which is the silent half of this whole class of bug.
  if (gradientDefs?.isConnected && documentGradients) return documentGradients;
  gradientDefs = null;
  // What is known is what the container adopted NOW holds, never what an older one did (#2218): the registry is
  // rebuilt from it, whichever of the three ways it comes by one.
  const served = new Map<string, Element>();

  let container = document.getElementById('eq-vectors');
  if (container) {
    for (const declared of container.querySelectorAll('[id]')) served.set(declared.id, declared);
  } else {
    // Nothing in this document declares anything yet.
    container = document.createElementNS(SVG_NS, 'svg') as unknown as HTMLElement;
    // setAttribute, not `.id =`: an SVG element's id is an attribute like any other, and assigning
    // the property is not the same thing everywhere.
    container.setAttribute('id', 'eq-vectors');
    container.setAttribute('width', '0');
    container.setAttribute('height', '0');
    container.setAttribute('aria-hidden', 'true');
    // Out of flow and zero-sized, NEVER display:none — see above. Through the CSSOM, which a
    // Content-Security-Policy does not govern, rather than a style attribute, which it does (#1268).
    container.style.cssText = 'position:absolute;overflow:hidden';
    document.body.appendChild(container);
  }

  const defs = container.querySelector('defs') ?? container.appendChild(document.createElementNS(SVG_NS, 'defs'));
  gradientDefs = defs;
  // A run the server did not declare is declared here, once, under the id the registry gave it.
  documentGradients = new GradientRegistry(served, (id, paint) =>
    defs.appendChild(domFromNode(gradientElement(id, paint))),
  );
  return documentGradients;
}

/** The HtmlNode the twin already builds, as real SVG DOM — namespaced, or the browser treats a
 * `<linearGradient>` as an unknown HTML element and the paint never resolves. */
function domFromNode(node: HtmlNode): Element {
  const element = document.createElementNS(SVG_NS, node.tag);
  for (const [name, value] of Object.entries(node.attributes))
    if (value !== undefined) element.setAttribute(name, value);
  for (const child of node.children) element.appendChild(domFromNode(child as HtmlNode));
  return element;
}

export function lowerDrawing(node: DrawingNode): HtmlNode {
  const artwork = node.artwork;
  // The C# LowerDrawing twin: a dp width is the box, both axes in px; a fill width is `100%`, and
  // the artwork's own aspect decides the height unless the author did.
  const width = typeof node.width === 'number' ? { kind: 'fixed' as const, value: node.width } : node.width;
  const aspect = artworkAspect(artwork);
  const fixed = width.kind === 'fixed';
  const attributes: Record<string, string | undefined> = {
    ...atomicAttrs({
      display: 'block',
      width: fixed ? px(width.value) : sizeValue(width),
      height: fixed
        ? px(node.height > 0 ? node.height : Math.fround(width.value / aspect))
        : node.height > 0 ? px(node.height) : undefined,
      'aspect-ratio': !fixed && !(node.height > 0) ? num(aspect) : undefined,
      color: node.tint ? tokenValue(node.tint) : undefined,
    }, width.kind === 'fill' ? `${INK} ${FILLS_WIDTH}` : INK),
    viewBox: `${num(artwork.minX)} ${num(artwork.minY)} ${num(artwork.width)} ${num(artwork.height)}`,
    preserveAspectRatio: 'none',
    fill: 'none',
  };
  // A drawing whose shapes are inputs is a GROUP of controls, never hidden (C# twin, #674).
  const hasInputs = (artwork.shapes ?? []).some((shape) => shape.onPressed != null);
  if (hasInputs) attributes['role'] = 'group';
  if (node.label) attributes['aria-label'] = node.label;
  else if (!hasInputs) attributes['aria-hidden'] = 'true';

  // Every run the artwork paints with, declared once, in first-use order — the C# realizer owns its ids the same way,
  // so the two markups match and hydration patches nothing.
  //
  // With a document, the runs go to its ONE container; without one — a unit test, a lowering asked
  // for its shape rather than for a page — they stay inline, exactly as the C# realizer does when
  // no sink is armed.
  const inline = new Map<string, VectorPaintValue>();
  const gradients = gradientRegistry() ?? new GradientRegistry(new Map(), (id, paint) => inline.set(id, paint));
  const paths = drawingShapes(artwork, gradients);

  const defs: HtmlNode[] =
    inline.size === 0
      ? []
      : [
          {
            tag: 'defs',
            attributes: {},
            events: {},
            children: [...inline].map(([id, value]) => gradientElement(id, value)),
          },
        ];

  return {
    tag: 'svg',
    attributes,
    events: {},
    children: [
      ...defs,
      ...paths.map((path, index) => {
        const shape = (artwork.shapes ?? [])[index];
        if (shape.onPressed != null) makeShapeInput(path, shape);
        return path;
      }),
    ],
  };
}

/**
 * Mirror of the C# `MakeInput` (#674): an input shape is a button the browser tests by its path
 * (`visibleFill`, Photon's `Path.contains`), a Tab stop Enter and Space press, named by its label and
 * stating its toggle state as pressed-ness; `eq-shape` is the class the theme's focus ring strokes, and
 * the hover is the shape's own diff under `:hover`, through the members a path has.
 */
function makeShapeInput(path: HtmlNode, shape: VectorShapeValue): void {
  Object.assign(path.attributes, atomicAttrs({ 'pointer-events': 'visibleFill', cursor: 'pointer' }, 'eq-shape'));
  path.attributes['role'] = 'button';
  path.attributes['tabindex'] = '0';
  if (shape.label) path.attributes['aria-label'] = shape.label;
  if (shape.selected != null) path.attributes['aria-pressed'] = shape.selected ? 'true' : 'false';
  const pressed = shape.onPressed!;
  path.events['click'] = (() => pressed()) as unknown as EventHandler;
  // A path is not a button, so the browser presses it on no key of its own.
  installPressKeys();
  if (shape.hover) {
    const classes = atomizePseudo(':hover', shapeHoverEntries(shape.hover));
    if (classes) path.attributes['class'] = `${path.attributes['class']} ${classes}`;
  }
}

/** The C# `ShapeHoverDeclarations`, in its order: fill, stroke colour and width, opacity. */
function shapeHoverEntries(hover: StyleDiffValue): Record<string, string | undefined> {
  const entries: Record<string, string | undefined> = {};
  const fill = hover.background ? solidColor(hover.background) : undefined;
  if (fill) entries['fill'] = tokenValue(fill);
  // A shape's stroke is one line, so its border is one side for all (VectorShape refuses any other).
  if (hover.border != null) {
    entries['stroke'] = tokenValue(hover.border.start.color);
    entries['stroke-width'] = num(hover.border.start.width);
  }
  if (hover.opacity != null) entries['opacity'] = num(hover.opacity);
  return entries;
}

/**
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerIcon`.
 */
export const iconStrategy: LoweringStrategy<'icon'> = { stands: true, lower: (node, context) => lowerIcon(node, context) };

/**
 * C# twin: a vector IS an icon free of the square box.
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerVector`.
 */
export const vectorStrategy: LoweringStrategy<'vector'> = {
  stands: true,
  lower: (node) =>
    lowerGlyph(node.glyph, node.size, node.height ?? node.size, node.color ?? null, node.label ?? null),
};

/**
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerImage`.
 */
export const imageStrategy: LoweringStrategy<'image'> = {
  stands: true,
  lower: (node, _context, horizontalAxis) => lowerImage(node, horizontalAxis),
};

/**
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerSpinner`.
 */
export const spinnerStrategy: LoweringStrategy<'spinner'> = { stands: true, lower: (node) => lowerSpinner(node) };

/**
 * C# twin: artwork stays VECTOR in the DOM — one <path> per shape, the paint the file chose.
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerDrawing`.
 */
export const drawingStrategy: LoweringStrategy<'drawing'> = { stands: true, lower: (node) => lowerDrawing(node) };
