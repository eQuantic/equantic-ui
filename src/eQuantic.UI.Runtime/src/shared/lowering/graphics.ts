/**
 * The lowering of what a node draws: icons, vectors, images, spinners and artwork (C# twin: `WebLoweringVisitor.Graphics.cs`).
 */

import type { EventHandler, HtmlNode } from '../../core/types';
import { num, tokenValue } from '../css-values';
import { drawingRuns, drawingShapes, gradientElement } from '../tile-artwork';
import { artworkAspect } from '../value-types';
import { atomizePseudo } from '../style-atomizer';
import type { ColorTokenValue, DrawingNode, IconGlyphValue, IconNode, ImageNode, SpinnerNode, StyleDiffValue, VectorPaintValue, VectorShapeValue } from '../nodes';
import type { LoweringContext, LoweringStrategy } from './registry';
import { atomicAttrs, px, radiusValue, sizeValue } from './styles';

/** Spec A11 mirror: explicitly sized <img> with object-fit and the rrect clip. */
export function lowerImage(node: ImageNode): HtmlNode {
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
  const sizing = atomicAttrs({
    width: px(node.width),
    height: px(node.height),
    'border-radius': zoomed ? undefined : radiusCss,
    'object-fit': fit,
    'object-position': origin,
    transform: zoomed ? `scale(${num(zoom)})` : undefined,
    'transform-origin': zoomed ? origin : undefined,
  });
  const framed = (picture: HtmlNode): HtmlNode =>
    zoomed
      ? {
          tag: 'span',
          attributes: {
            ...atomicAttrs({
              display: 'inline-block',
              width: px(node.width),
              height: px(node.height),
              overflow: 'hidden',
              'border-radius': radiusCss,
            }),
          },
          events: {},
          children: [picture],
        }
      : picture;
  const light: HtmlNode = {
    tag: 'img',
    attributes: { ...sizing, src: node.source, alt: node.label ?? '' },
    events: {},
    children: [],
  };
  if (!node.darkSource) return framed(light);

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
      src: node.darkSource,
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
        'eq-spinner',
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
    }),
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

const knownGradients = new Set<string>();

let gradientDefs: Element | null = null;

function gradientRegistry(): Element | null {
  if (typeof document === 'undefined') return null;
  // Cached, but only while it is still IN the document: a detached container answers appendChild
  // happily and paints nothing, which is the silent half of this whole class of bug.
  if (gradientDefs?.isConnected) return gradientDefs;
  gradientDefs = null;

  let container = document.getElementById('eq-vectors');
  if (container) {
    for (const declared of container.querySelectorAll('[id]')) knownGradients.add(declared.id);
  } else {
    // Nothing in this document declares anything yet, whatever an older one did.
    knownGradients.clear();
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

  gradientDefs = container.querySelector('defs');
  if (!gradientDefs) {
    // A container with no defs is a container that declares nothing: whatever was believed known
    // is not in this document.
    knownGradients.clear();
    for (const declared of container.querySelectorAll('[id]')) knownGradients.add(declared.id);
    gradientDefs = document.createElementNS(SVG_NS, 'defs');
    container.appendChild(gradientDefs);
  }
  return gradientDefs;
}

/** Declares one run for the document, once. Content-addressed id, so a repeat is a no-op. */
function ensureGradient(id: string, paint: VectorPaintValue): void {
  // The registry is asked FIRST: what is "already known" is only true of the document that holds
  // the container, and this set outlives it. Checking the set first meant a container that had gone
  // away was never rebuilt — every gradient after that was believed declared and was not.
  const defs = gradientRegistry();
  if (!defs) return;
  if (knownGradients.has(id)) return;
  knownGradients.add(id);
  defs.appendChild(domFromNode(gradientElement(id, paint)));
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
        ? px(node.height > 0 ? node.height : width.value / aspect)
        : node.height > 0 ? px(node.height) : undefined,
      'aspect-ratio': !fixed && !(node.height > 0) ? num(aspect) : undefined,
      color: node.tint ? tokenValue(node.tint) : undefined,
    }),
    viewBox: `${num(artwork.minX)} ${num(artwork.minY)} ${num(artwork.width)} ${num(artwork.height)}`,
    preserveAspectRatio: 'none',
    fill: 'none',
  };
  // A drawing whose shapes are inputs is a GROUP of controls, never hidden (C# twin, #674).
  const hasInputs = (artwork.shapes ?? []).some((shape) => shape.onPressed != null);
  if (hasInputs) attributes['role'] = 'group';
  if (node.label) attributes['aria-label'] = node.label;
  else if (!hasInputs) attributes['aria-hidden'] = 'true';

  // Every run the artwork paints with, declared once, in first-use order — the C# realizer keys the
  // same map by the same id, so the two markups match and hydration patches nothing.
  const runs = drawingRuns(artwork);

  // With a document, the runs go to its ONE container; without one — a unit test, a lowering asked
  // for its shape rather than for a page — they stay inline, exactly as the C# realizer does when
  // no sink is armed.
  const inDocument = typeof document !== 'undefined';
  if (inDocument) for (const [id, value] of runs) ensureGradient(id, value);

  const defs: HtmlNode[] =
    runs.size === 0 || inDocument
      ? []
      : [
          {
            tag: 'defs',
            attributes: {},
            events: {},
            children: [...runs].map(([id, value]) => gradientElement(id, value)),
          },
        ];

  return {
    tag: 'svg',
    attributes,
    events: {},
    children: [
      ...defs,
      ...drawingShapes(artwork).map((path, index) => {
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
  // A path is not a button, so the browser presses it on no key of its own: Enter and Space do here,
  // and Space scrolls the page no more than it does on a button.
  path.events['keydown'] = ((event: KeyboardEvent) => {
    if (event.key !== 'Enter' && event.key !== ' ') return;
    event.preventDefault();
    pressed();
  }) as unknown as EventHandler;
  if (shape.hover) {
    const classes = atomizePseudo(':hover', shapeHoverEntries(shape.hover));
    if (classes) path.attributes['class'] = `${path.attributes['class']} ${classes}`;
  }
}

/** The C# `ShapeHoverDeclarations`, in its order: fill, stroke colour and width, opacity. */
function shapeHoverEntries(hover: StyleDiffValue): Record<string, string | undefined> {
  const entries: Record<string, string | undefined> = {};
  if (hover.background) entries['fill'] = tokenValue(hover.background);
  if (hover.borderColor) entries['stroke'] = tokenValue(hover.borderColor);
  if (hover.borderWidth != null) entries['stroke-width'] = num(hover.borderWidth);
  if (hover.opacity != null) entries['opacity'] = num(hover.opacity);
  return entries;
}

/**
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerIcon`.
 */
export const iconStrategy: LoweringStrategy<'icon'> = { lower: (node, context) => lowerIcon(node, context) };

/**
 * C# twin: a vector IS an icon free of the §07 size whitelist, and free of the square box.
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerVector`.
 */
export const vectorStrategy: LoweringStrategy<'vector'> = {
  lower: (node) =>
    lowerGlyph(node.glyph, node.size, node.height ?? node.size, node.color ?? null, node.label ?? null),
};

/**
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerImage`.
 */
export const imageStrategy: LoweringStrategy<'image'> = { lower: (node) => lowerImage(node) };

/**
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerSpinner`.
 */
export const spinnerStrategy: LoweringStrategy<'spinner'> = { lower: (node) => lowerSpinner(node) };

/**
 * C# twin: artwork stays VECTOR in the DOM — one <path> per shape, the paint the file chose.
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerDrawing`.
 */
export const drawingStrategy: LoweringStrategy<'drawing'> = { lower: (node) => lowerDrawing(node) };
