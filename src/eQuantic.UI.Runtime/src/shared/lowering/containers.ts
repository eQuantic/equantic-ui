/**
 * The lowering of the nodes that hold and lay out others: boxes, flex, stacks, grids, adaptive arms, layers, scroll
 * views and the layout questions a parent asks of a child (C# twin: `WebLoweringVisitor.Containers.cs`).
 */

import { GlideTimings, transitionList } from './glide-timings';
import { COLLAPSE_MARKER, PINNED_MARKER } from '../markers';
import type { EventHandler, HtmlNode } from '../../core/types';
import { holdsFocusable, keepTheKeyboard } from './focusables';
import { num, tokenValue, BORDER_INSET_VARIABLE } from '../css-values';
import type { ComponentPosition } from '../element-frame';
import type { Element as Position } from '../components/Element';
import { noteThreshold } from '../adaptive-window';
import { beginParts, boundaryLowered, containerLowered, controlLowered, otherLowered } from '../naming-parts';
import { CONTROL_FOCUS, CONTROL_HOVER, CONTROL_PRESSED, HEADER_COLLAPSED, HEADER_SCROLLED, NODE_FOCUS, NODE_HOVER, NODE_POPULATED, NODE_PRESSED, atomicDeclaration, atomizeScrolled, ensureAdaptiveGate, gateCompactUntil, gateExpandedFrom, gateMediumFrom, hashDeclaration, isAdaptiveGate, mergeAtomicDeclaration, replaceAtomicDeclaration } from '../style-atomizer';
import type { AdaptiveNodeValue, AdjustableNode, AnchoredNode, AnimatedBuilderValue, BoxNode, BoxStyleValue, CodeSurfaceNode, ContextTargetNode, ControlNode, DragDismissNode, DraggableNode, DragItemNode, DrawingNode, DropTargetNode, DropZoneNode, EdgeInsetsValue, ExcludeSemanticsNode, FlexibleNode, FlexNodeValue, FocusWrapperNode, GridNode, GroupNode, HeroNode, HoverableNode, ImageNode, InFlowNode, InheritedNode, InViewNode, LabelPartNode, LayoutIdValue, LinkNode, ListenerNode, LiveRegionNode, LoopMotionNode, MeasuredNode, MergeSemanticsNode, OpacityMaskNode, PinnedNode, PositionedNode, PresenceNode, PressableNode, ProgressNode, RawGestureDetectorNode, SafeAreaNode, ScrollViewNode, SheetSurfaceNode, ShortcutNode, SimulatedNode, SizeValueValue, SortableItemNode, SortableNode, SpacerNode, StackNode, StyleDiffValue, TableViewportNode, VisualNodeValue } from '../nodes';
import { declareShortcut } from '../../dom/shortcuts';
import { requireStatedSize } from '../stated-size';
import { StateCorners } from '../state-corners';
import { collapsedDeclarations, collapsedProperties } from '../collapsed-look';
import { CssBorder, NO_BORDER, requireCollapsedShape, StateBorders } from './borders';
import { installScrolledController } from '../scrolled-pinned';
import { declareScrollViewport, scrollOffsetOf } from '../scroll-viewports';
import { ContentStyle } from '../content-style';
import { LAYOUT_BOX, STATE_SLOT } from '../layout-box';
import { positionOf } from '../node-states';
import { openRecord, reachedFrom, reachedInto, writesBelow, writesInto } from '../lowered-records';
import type { LoweringContext, LoweringStrategy } from './registry';
import { SIMULATED_FOCUSED, SIMULATED_HOVERED, SIMULATED_PRESSED, appendAtomic, appendEntries, applyDiff, asSize, atomicAttrs, backgroundEntries, borderSlotEntry, changesType, chordId, comboboxOf, cssCursor, cutoutTransition, diffEntries, drawsBorder, edge, element, handsItsInk, isZeroRadii, laidOver, lentControlOf, motionTransition, outlineColorTransition, paddingEntries, prependClass, px, radiusValue, rigid, saysNone, shadowList, shift, sizeTransition, sizeValue, solidColor, stateFills, textControlOf, transformValue, typeEntries, typeTransition, variantsOf, wholeList, type StyleEntries } from './styles';
import { CUTOUT_BOX, CUTOUT_UNDER, cutLength, cutoutCorners, cutoutDeclarations, cutoutGlide, cutoutPadding, cutoutPieces, holdsALineUnder, requireClaim, statesCutout } from './cutout';
import type { CutoutClaim } from './registry';
import { CELL, lowerArm, lowerSlotted, outsideTheSlot, standsInForItsWidth } from './slot';
import { buildsItsOwnNode, carryKey, decorate, frameOf, liveInEnclosingArms, lowerNode, pathScope, showLayer, walkState, type PlaceRule } from './walk';

/** The C# `Anchored.MotionLiftDp` twin — the open/close nudge toward the anchor. */
const ANCHOR_MOTION_LIFT = 8;

/**
 * The stacking PLANES, because CSS gives you one number and a page needs three (the C#
 * `PinnedLayer` / `FloatingChromeLayer` twins).
 *
 * CONTENT is elevation 1–5 — the design system's own scale, and the only one an author names.
 * CHROME is above all of it: a pinned header is not a raised card. Photon draws the same planes by paint
 * order instead of a number (#2160): a node's other children first, then its pinned ones, then its floating ones.
 *
 * Chrome is TWO bands: a floating header and a pinned rail would otherwise tie on one number and
 * let document order decide, which is how a rail painted over an open mega menu.
 *
 * Two PINNED headers are ordered among themselves once the page is written (`pinned-layers.ts`, #2337).
 */
const PINNED_LAYER = '100';

const FLOATING_CHROME_LAYER = '110';

/**
 * An item of a scroller's line that fills its viewport (C# twin: FillsViewport): it never shrinks under its
 * content, and it grows to the viewport on the scroll axis unless it states a length there, a fixed size or
 * the window's (`px`, `100vh` or `calc`), which stands, as it does on Photon and across under the line's stretch. So does
 * a `Pinned`'s height, its content's (#2590); a WIDTH of the content's is a wrapper's, whose child may fill.
 * Through a wrapper that draws no box, the items are the first descendants that draw one (#1158).
 * The shrink is REPLACED, not added: a rigid child already says `flex-shrink: 0`, and two classes for one
 * property would leave the winner to the stylesheet's order and write a class set the C# side does not.
 */
function fillsViewport(lowered: HtmlNode | null, horizontal: boolean): HtmlNode | null {
  if (!lowered) return null;
  // A wrapper that draws no box (an InView, an arm's gate) is not the line's item: its children are.
  if (drawsNoBox(lowered)) {
    writesBelow(lowered);
    for (const inner of lowered.children) fillsViewport(inner, horizontal);
    return lowered;
  }
  const own = atomicDeclaration(lowered, horizontal ? 'width' : 'height')?.trim();
  const states = own && (/(px|vh|vw)$|^calc\(/.test(own) || (!horizontal && own === 'fit-content'));
  if (!states) mergeAtomicDeclaration(lowered, 'flex-grow', '1');
  replaceAtomicDeclaration(lowered, 'flex-shrink', '0');
  return lowered;
}

/** Spec A6 mirror: native browser scrolling — overflow auto on the axis, hidden on the cross. */
export function lowerScrollView(
  node: ScrollViewNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode {
  const horizontal = node.axis === 'horizontal';
  const children: HtmlNode[] = [];
  // Content that fills the viewport is the item of the scroller's flex line, and so is each ARM of an
  // adaptive child, whose gates are `display: contents` (C# twin: Place).
  const child = node.fillViewport
    ? placeChild(node.child, path + '/0', context, (arm, armPath) =>
        fillsViewport(lowerNode(arm, context, null, armPath), horizontal),
      )
    : lowerNode(node.child, context, null, path + '/0');
  if (child) children.push(child);
  // A scroll view nothing inside of which takes the keyboard is a Tab stop itself, so a person without a pointer can
  // scroll it with the keys a focused scroller takes, as a browser's own scrollers now are (#2433, C# twin).
  const reachable = child !== null && !holdsFocusable(child);
  const view = element(
    'div',
    {
      // The C# twin: a scroller takes the wheel, the drag and the touch, so it declares itself a
      // target — `pointer-events: none` inherits from any transparent row above it, and a
      // scroller that is not a target does not scroll.
      'pointer-events': 'auto',
      width: sizeValue(node.width),
      // A scroll view IS the window its parent gives it — never its content (native parity: the
      // realizer hands it layout bounds and clips always). Auto height would grow with content
      // and scroll nothing.
      height: sizeValue(node.height, true) ?? '100%',
      // …and never PUSHED wider than it either: a flex item's min-width defaults to auto, so one
      // long line grew the scroller and every ancestor instead of scrolling (C# twin).
      'min-width': '0',
      'min-height': '0',
      'max-width': '100%',
      // A size the app fixed on the line's axis is not squeezed (C# twin, #1186).
      'flex-shrink':
        (horizontalAxis === true && node.width?.kind === 'fixed') ||
        (horizontalAxis === false && node.height?.kind === 'fixed')
          ? '0'
          : undefined,
      'overflow-y': horizontal ? 'hidden' : 'auto',
      'overflow-x': node.axis === 'vertical' ? 'hidden' : 'auto',
      // The offset is the app's and the reader's, never the browser's guess: scroll anchoring moved
      // it whenever a windowed list swapped the rows above what was on screen (C# twin; Photon
      // anchors nothing).
      'overflow-anchor': 'none',
      // Content that FILLS the viewport is a flex line on the axis (C# twin): it grows to the content
      // box, which a scrollbar that takes space is outside of, so it never makes a scroller around it
      // scroll, and needs no percentage to resolve. Across, the line's stretch gives it the breadth.
      display: node.fillViewport ? 'flex' : undefined,
      'flex-direction': node.fillViewport ? (horizontal ? 'row' : 'column') : undefined,
    },
    children,
  );
  if (reachable) view.attributes['tabindex'] = '0';
  // The out-channels a WINDOWED LIST lives on (the native realizer has carried them all along):
  // the scroll event reports where the view is; the after-pass sweep reports how tall the
  // viewport turned out to be, and applies the offset the view is opened at — the browser
  // owns the position after that.
  if (node.onScrolled) {
    const onScrolled = node.onScrolled;
    view.events['scroll'] = ((event: Event) => {
      const target = event.target as HTMLElement;
      // C# declares the offset a float, and a HiDPI scroll offset is fractional: it enters as a
      // single, as every float-typed seam does (float-seams.spec.ts).
      // Counted from the reading start, so a horizontal view that reads right to left reports the distance
      // toward its end as a positive number, where its `scrollLeft` is negative (scrollOffsetOf).
      onScrolled(Math.fround(scrollOffsetOf(target, horizontal)));
    }) as EventHandler;
  }
  view.attributes['data-eq-scroll'] = declareScrollViewport(positionOf(context.frame, node), {
    horizontal,
    offset: node.offset,
    request: node.request ?? undefined,
    onScrolled: node.onScrolled ?? undefined,
    onViewportChanged: node.onViewportChanged ?? undefined,
    correction: node.offsetCorrection ?? undefined,
  });
  return view;
}

/** Spec A3 mirror of the C# WebRealizer: single-cell grid stack + absolute Positioned anchors. */
export function lowerStack(node: StackNode, context: LoweringContext, path: string): HtmlNode {
  const alignIndex: Record<string, number> = {
    topStart: 0,
    topCenter: 1,
    topEnd: 2,
    centerStart: 3,
    center: 4,
    centerEnd: 5,
    bottomStart: 6,
    bottomCenter: 7,
    bottomEnd: 8,
  };
  const index = alignIndex[node.align] ?? 0;
  const flexWord = (part: number) =>
    part === 1 ? 'center' : part === 2 ? 'flex-end' : 'flex-start';
  const cellJustify = flexWord(index % 3);
  const cellAlign = flexWord(Math.trunc(index / 3));

  const children: HtmlNode[] = [];
  const stackChildren = node.children ?? [];
  for (let i = 0; i < stackChildren.length; i++) {
    const layer = lowerLayer(
      stackChildren[i],
      i + 1,
      context,
      path + '/' + i,
      cellJustify,
      cellAlign,
    );
    if (layer) children.push(layer);
  }

  return element(
    'div',
    {
      display: 'grid',
      position: 'relative',
      top: undefined,
      width: sizeValue(node.width),
      height: sizeValue(node.height, true),
      'flex-shrink': rigid(node.width, node.height),
    },
    children,
  );
}

/**
 * One LAYER of a stack at `depth` (the C# `LowerLayer` twin): a Positioned child anchored at its
 * offsets, anything else in the single cell. An AdaptiveNode is no layer of its own — its gates are
 * display:contents, so each ARM is a layer, placed by this same rule inside its gate at the node's
 * depth (#671).
 */
function lowerLayer(
  raw: VisualNodeValue,
  depth: number,
  context: LoweringContext,
  path: string,
  cellJustify: string,
  cellAlign: string,
): HtmlNode | null {
  // Through the COMPONENT to what it builds, exactly as the C# realizer does — `Positioned` is a
  // contract with the parent, and one returned by a component was not recognised. Read from the
  // frame, so what lowers here is what the instance its position keeps built.
  const resolved = resolveStackChild(raw, context);
  if (!resolved) return null;
  // What the component built is lowered inside its position, as its own lowering lowers it.
  return frameOf(context).within(resolved.position, () =>
    lowerResolvedLayer(raw, resolved.node, depth, context, path, cellJustify, cellAlign),
  );
}

/** A stack layer once its component, if it is one, is read through to what its position built. */
function lowerResolvedLayer(
  raw: VisualNodeValue,
  child: VisualNodeValue,
  depth: number,
  context: LoweringContext,
  path: string,
  cellJustify: string,
  cellAlign: string,
): HtmlNode | null {
  // A component the stack expanded is decorated as the funnel decorates one, on the element of what
  // it built, after that node's own (C# twin, #940).
  const asComponent = (lowered: HtmlNode | null): HtmlNode | null =>
    raw === child ? lowered : decorate(raw, lowered);
  if (child.nodeKind === 'adaptive') {
    // Checked AFTER the component is resolved, because a component may build one: the arms are
    // then the layers of the stack the component stands in.
    return asComponent(
      placeChild(child, path, context, (arm, armPath) =>
        lowerLayer(arm, depth, context, armPath, cellJustify, cellAlign),
      ),
    );
  }
  if (child.nodeKind === 'positioned') {
    const positioned = child as PositionedNode;
    const lowered = lowerNode(positioned.child, context, null, path + '/0');
    if (!lowered) return null;
    // An absolutely-positioned box with ONE edge shrink-wraps; with two it spans between them.
    // Native measures a positioned child against the stack's full extent, so a child that FILLS is
    // the stack's width there and its own content's width here — the same tree, two geometries
    // (C# twin).
    const filling = fills(positioned.child);
    const has = (point: number | null | undefined, fraction: number | null | undefined) =>
      point != null || fraction != null;
    const spanX = filling.width && has(positioned.start, positioned.startFraction) !== has(positioned.end, positioned.endFraction);
    const spanY = filling.height && has(positioned.top, positioned.topFraction) !== has(positioned.bottom, positioned.bottomFraction);
    // A translate is of the element's own box: when both edges of an axis stretch the anchor around
    // a child that does not fill, the shift goes on a child-sized wrapper (C# twin).
    const stretched =
      (has(positioned.start, positioned.startFraction) && has(positioned.end, positioned.endFraction) && !filling.width) ||
      (has(positioned.top, positioned.topFraction) && has(positioned.bottom, positioned.bottomFraction) && !filling.height);
    const shifted = shift(positioned.shiftX ?? 0, positioned.shiftY ?? 0);
    const anchor = element(
      'div',
      {
        position: 'absolute',
        // Spec S7 (C# twin): explicit stacking WINS; otherwise the child's own depth.
        'z-index': `${(positioned.layer ?? 0) !== 0 ? positioned.layer : depth}`,
        // A point, a fraction of the stack, or both (C# TokenCss.Edge twin).
        top: edge(positioned.top, positioned.topFraction) ?? (spanY ? '0' : undefined),
        // The start and the end from the side the text starts and ends on, so they mirror (C# twin, #1568).
        'inset-inline-end': edge(positioned.end, positioned.endFraction) ?? (spanX ? '0' : undefined),
        bottom: edge(positioned.bottom, positioned.bottomFraction) ?? (spanY ? '0' : undefined),
        'inset-inline-start': edge(positioned.start, positioned.startFraction) ?? (spanX ? '0' : undefined),
        transform: stretched ? undefined : shifted,
      },
      [
        stretched && shifted
          ? element('div', { width: filling.width ? undefined : 'fit-content', transform: shifted }, [lowered])
          : lowered,
      ],
      LAYER,
    );
    // The ANCHOR is the Positioned's element, so it carries what the funnel writes on every node's
    // element: its key, its bookmark and its origin (C# twin, #940).
    return asComponent(decorate(positioned, anchor));
  }
  const lowered = asComponent(lowerNode(child, context, null, path));
  if (!lowered) return null;
  const caps = cappedByTheStack(child);
  // The cell IS the stack's available space (native MeasureStack contract): stretched to the grid
  // cell, aligning its child via flex — Fill children cover, hug children anchor.
  const cell = element(
    'div',
    {
      'grid-area': '1 / 1',
      display: 'flex',
      'justify-content': cellJustify,
      'align-items': cellAlign,
      width: '100%',
      height: '100%',
      // …and may not grow PAST it, on an axis the stack caps its layer: a grid item's automatic
      // minimum size is min-content, so a layer holding a scroller would size the track to the
      // scroller's CONTENT and swell the stack to the widest line in the file. On any other axis the
      // layer's size counts toward the stack's own minimum, as it does natively (C# twin, #698).
      'min-width': caps.width ? '0' : undefined,
      'min-height': caps.height ? '0' : undefined,
      // Spec A3 (C# twin): paint order IS child order — a child with backdrop-filter/filter/opacity
      // creates a stacking context that CSS would otherwise paint above every plain sibling drawn
      // after it (a blurred scrim covering its own dialog).
      'z-index': `${depth}`,
    },
    [lowered],
    LAYER,
  );
  // The cell is the sibling a reorder of the layers matches, so it carries the layer's key (C# twin, #2566).
  carryKey(raw, cell);
  return cell;
}

/**
 * The axes a Stack caps a layer on (C# `CappedByTheStack`): one its child fills, one a scroller hugs,
 * since a scroller is as wide as the smaller of its content and the room it has, and either axis of
 * a layer that holds a scroller further down, whose content would size the track the same way.
 */
function cappedByTheStack(child: VisualNodeValue): { width: boolean; height: boolean } {
  const filling = fills(child);
  if (child.nodeKind === 'scrollView') {
    const scroller = child as ScrollViewNode;
    const hugs = (size: { kind?: string } | null | undefined) => (size?.kind ?? 'hug') === 'hug';
    return {
      width: filling.width || hugs(scroller.width),
      height: filling.height || hugs(scroller.height),
    };
  }
  // A size the layer fixed bounds the track already, and counts toward the stack's minimum.
  const fixed = fixedSize(child);
  return holdsAScroller(child) ? { width: !fixed.width, height: !fixed.height } : filling;
}

/** Whether a layer declares a fixed size on each axis, through what takes its child's size (C# `FixedSize`). */
export function fixedSize(node: VisualNodeValue): { width: boolean; height: boolean } {
  const { nodeKind, child, style, width, height } = node as VisualNodeValue & {
    child?: VisualNodeValue | null;
    style?: { width?: { kind?: string }; height?: { kind?: string } };
    width?: { kind?: string };
    height?: { kind?: string };
  };
  switch (nodeKind) {
    case 'box':
      return { width: style?.width?.kind === 'fixed', height: style?.height?.kind === 'fixed' };
    case 'row':
    case 'column':
      return { width: width?.kind === 'fixed', height: height?.kind === 'fixed' };
    case 'overlay':
    case 'positioned':
    case 'tableViewCell':
    case 'scrollView':
      return { width: false, height: false };
    default:
      return child ? fixedSize(child) : { width: false, height: false };
  }
}

/**
 * Whether a scroller stands in this layer, down through what takes its children's size (C#
 * `HoldsAScroller`). What a component builds is its own: a stack resolves the layer's component, and
 * the ones further down have not built yet, on either side.
 */
function holdsAScroller(node: VisualNodeValue): boolean {
  const { nodeKind, child, children } = node as VisualNodeValue & {
    child?: VisualNodeValue | null;
    children?: VisualNodeValue[];
  };
  switch (nodeKind) {
    case 'scrollView':
    case 'tableViewport':
      return true;
    case 'row':
    case 'column':
      return (children ?? []).some(holdsAScroller);
    // A wrapper with geometry of its own: the C# `IsLayoutTransparent` exceptions.
    case 'overlay':
    case 'positioned':
    case 'tableViewCell':
      return false;
    default:
      return child ? holdsAScroller(child) : false;
  }
}

/**
 * The box's `transition` (C# `BoxTransition`). What its collapsed look names is left out (#1558), and, where the box can
 * show a fill that is not one colour, at rest or in a state, `background-color` is too, so that change applies at once,
 * entering the state and leaving it (#2528). Where that leaves nothing and a state sets the fill, it says
 * `background-color 0s`, over the glide the theme's sheet gives the first child of a pressable.
 */
function boxTransition(style: BoxStyleValue, glides: GlideTimings): string | undefined {
  const states = stateFills(style);
  const oneColor = (fill: BoxStyleValue['background']): boolean => fill == null || solidColor(fill) !== undefined;
  const layered = !oneColor(style.background) || !states.every(oneColor);
  // A border drawn with an outline has its colour glide with the colours too (C# twin, #712).
  const outline =
    new StateBorders(style).hasOutline && !(style.collapsed && collapsedProperties(style.collapsed).has('outline-color'))
      ? outlineColorTransition(glides)
      : undefined;
  // The type a state changes glides with the geometry (#3010), where the motion names it (C# twin).
  const glided = changesType(style) ? typeTransition(glides) : undefined;
  // A gap a state opens glides on the geometry channel (C# twin, #3011).
  const opening = statesCutout(style) ? cutoutTransition(glides) : undefined;
  const extra = [outline, opening, glided].filter((list): list is string => !!list).join(', ') || undefined;
  const joined = (list: string | undefined): string | undefined =>
    list && extra ? `${list}, ${extra}` : (list ?? extra);
  if (!layered && !style.collapsed) return joined(wholeList(glides));

  const left = style.collapsed ? collapsedProperties(style.collapsed) : new Set<string>();
  if (layered) left.add('background-color');
  const kept = transitionList(glides, undefined, left);
  const swaps = layered && (glides.moves || states.some((fill) => fill != null));
  return joined(kept) ?? (swaps ? 'background-color 0s' : saysNone(glides));
}

/** The twin of C# `WebRealizer.PaintsNothing`: a box with no content and nothing painted. */
function paintsNothing(box: BoxNode): boolean {
  const style = box.style ?? ({} as BoxStyleValue);
  return (
    !box.child &&
    !style.background &&
    (style.border ?? NO_BORDER).isNone &&
    !(style.elevation && style.elevation > 0)
  );
}

/** Whether a state's look paints a surface, a fill, a border or a shadow, on a box that has none (C# `Paints`). */
function paints(diff: StyleDiffValue): boolean {
  return !!(diff.background || (diff.border && !diff.border.isNone) || (diff.elevation ?? 0) > 0 || diff.shadows?.length);
}

/** A builder's box: one that fills on both axes and holds nothing else (C# `UnbuiltBuilder`). */
export const BUILDER_BOX_STYLE = { width: { kind: 'fill', value: 0 }, height: { kind: 'fill', value: 0 } } as BoxStyleValue;

/** The class of the element a stack puts around each of its layers, whose rule in the theme's stylesheet makes it no
 * target beside what the layer holds (#2865); the C# twin is `WebLoweringVisitor.Layer`. */
const LAYER = 'eq-layer';

export function lowerBox(box: BoxNode, context: LoweringContext, path: string, extra?: StyleEntries): HtmlNode {
  const style = box.style ?? ({} as BoxStyleValue);
  // A box inside a disabled control shows none of its control's states (C# twin, #508, #2602).
  const hover = walkState.inDisabledControl ? null : style.hover;
  const focus = walkState.inDisabledControl ? null : style.focus;
  const pressed = walkState.inDisabledControl ? null : style.pressed;
  // A foreground at rest, its own or that of a state a picture shows, is what the box hands down. One only a state says
  // reaches a section below through the cascade (C# twin, #2310).
  const says = [
    style,
    walkState.simulatedState & SIMULATED_HOVERED ? hover : null,
    walkState.simulatedState & SIMULATED_FOCUSED ? focus : null,
    walkState.simulatedState & SIMULATED_PRESSED ? pressed : null,
  ].some((look) => look?.foreground);
  // A box whose border states a cutout draws its line by the pieces around the child it claims (C# twin, #3011).
  const claim: CutoutClaim | null = statesCutout(style) ? { claimed: false, padding: 0 } : null;
  const claiming = claim ? { ...context, cutout: claim } : context;
  // The child first, under this box's look laid over the one around it (C# twin, #1577) and its foreground at rest: how
  // the box lays it out is read off what it lowered to.
  let inside = style.content ? { ...claiming, content: ContentStyle.merge(context.content, style.content) } : claiming;
  if (says && !context.underForeground) inside = { ...inside, underForeground: true };
  const child = box.child ? lowerUnderItsType(box.child, style, inside, path + '/0') : null;
  // The C# `LayOutAFillingChild`: a box whose height is only bounded is a cell too, one row that shares it, which is a height
  // to the child that fills it and to what fills that one, where CSS reads neither bound as one (#3108).
  const filled = child && boundsItsHeight(style) && anArmFillsTheHeight(child) ? CELL : null;
  if (child && filled) keepItsOwnSize(child, capsItsChild(box) ? roomUnderItsCap(style) : undefined);
  // A CAP with no decided height bounds the child (the C# twin, CapsItsChild): as a flex column, a
  // child that may shrink takes the capped height, and any other keeps the content height a block gave it.
  const caps = !filled && capsItsChild(box);
  // A state's size needs both of the box's own (C# twin, #2569): the box then stands in a slot of its resting size.
  const sized = requireStatedSize(style);
  // What each channel glides on: the box's own transition, and the states it lowers that state a motion (C# `GlidesOf`).
  const glides = new GlideTimings(
    style.transition,
    GlideTimings.namedBy([
      walkState.inDisabledControl ? null : style.hover,
      walkState.inDisabledControl ? null : style.focus,
      walkState.inDisabledControl ? null : style.pressed,
      walkState.controlDepth > 0 ? style.populated : null,
      style.scrolled,
    ]),
  );
  // The states written as rules, which the slot of a box a state resizes takes its motion from too.
  const ruled: [pseudo: string, diff: StyleDiffValue][] = [];
  const corners = new StateCorners(style).resting;
  // The border (C# twin, CssBorder, #712): CSS's own where it keeps room inside, an outline where it takes none.
  const border = new CssBorder(style.border ?? NO_BORDER);
  const entries: Record<string, string | undefined> = {
    display: caps ? 'flex' : undefined,
    'flex-direction': caps ? 'column' : undefined,
    ...filled,
    // A box in a slot takes the slot's size at rest, so whatever the parent does to the slot it does to the box.
    width: sized ? '100%' : sizeValue(style.width),
    height: sized ? '100%' : sizeValue(style.height, true),
    'flex-shrink': rigid(style.width, style.height),
    // FILL is a CEILING (C# twin): an item's automatic minimum size overrides width, so a Fill
    // box grew past its parent to fit its longest content. An explicit minWidth still wins.
    'min-width':
      style.minWidth && style.minWidth > 0
        ? px(style.minWidth)
        : style.width?.kind === 'fill'
          ? '0'
          : undefined,
    'min-height':
      style.minHeight && style.minHeight > 0
        ? px(style.minHeight)
        : style.height?.kind === 'fill'
          ? '0'
          : undefined,
    // The caps go through the same axis-aware translation as the sizes, and tolerate a bare
    // number: a hydration payload written before the cap became a SizeValue still says `620`.
    // In a slot, a Fill cap is the slot's to hold: here it would hold a state's size to the resting one (C# twin).
    'max-width': sized && asSize(style.maxWidth)?.kind === 'fill' ? undefined : sizeValue(asSize(style.maxWidth)),
    'max-height': sized && asSize(style.maxHeight)?.kind === 'fill' ? undefined : sizeValue(asSize(style.maxHeight), true),
    // The room a border keeps that CSS's border does not take is padding too (#712).
    ...paddingEntries(claim
      ? cutoutPadding(style.border ?? NO_BORDER, style.padding ?? { start: 0, top: 0, end: 0, bottom: 0 })
      : border.padding(style.padding ?? { start: 0, top: 0, end: 0, bottom: 0 })),
    // The foreground the text and icons inside inherit (C# twin, #614).
    color: style.foreground ? tokenValue(style.foreground) : undefined,
    // The fill (C# twin): its bottom colour, and the layers over it as background images, the first on top.
    ...backgroundEntries(style.background, drawsBorder(style)),
    'border-radius': corners && !isZeroRadii(corners) ? radiusValue(corners) : undefined,
    // Depth (elevation), the custom shadows and the inset highlight compose as one list — the C#
    // twin's ShadowList, in its order.
    'box-shadow': shadowList(style),
    // The slot a state's inset border is drawn in, blank at rest so that a box around this one does not hand it down.
    ...(claim ? {} : borderSlotEntry(style)),
    ...(claim
      ? { ...cutoutDeclarations(style.border ?? NO_BORDER), ...cutoutCorners(corners), ...cutoutGlide(glides, style.collapsed ? collapsedProperties(style.collapsed) : undefined) }
      : border.entries()),
    // A channel a state states a motion for is a custom property, declared at rest and by the state's rule (#3012).
    ...glides.declarations(),
    // The container side of loop motion: children clip to the rrect (native PushClip twin).
    overflow: style.clip ? 'hidden' : undefined,
    // Spec S1 — group opacity, center-anchored static transform, one-axis-derives aspect ratio.
    opacity: style.opacity != null && style.opacity < 1 ? num(style.opacity) : undefined,
    // ELEMENT blur (blur-3xl glow washes) — this box's own pixels (C# twin).
    filter: style.blur && style.blur > 0 ? `blur(${px(style.blur)})` : undefined,
    // Spec S3 frosted glass (native BackdropBlur pass-split twin); Safari still needs the prefix.
    'backdrop-filter':
      style.backdropBlur && style.backdropBlur > 0 ? `blur(${px(style.backdropBlur)})` : undefined,
    '-webkit-backdrop-filter':
      style.backdropBlur && style.backdropBlur > 0 ? `blur(${px(style.backdropBlur)})` : undefined,
    transform: style.transform ? transformValue(style.transform) : undefined,
    'aspect-ratio': style.aspectRatio && style.aspectRatio > 0 ? num(style.aspectRatio) : undefined,
    // Spec S6 — changes to the covered channels glide instead of snapping (C# twin).
    transition: boxTransition(style, glides),
    // The CSS cursor mirror — the C# enum's camelCase member names lower to the CSS keywords.
    cursor: style.cursor && style.cursor !== 'default' ? cssCursor(style.cursor) : undefined,
    // "Draw nothing" has to mean "intercept nothing" (C# twin: WebRealizer.PaintsNothing). A closed
    // Drawer returns a bare Box, and inside a Stack that box is stretched to the whole cell and
    // given the layer's z-index: it covered the viewport with an invisible, fully interactive
    // rectangle, so on a phone the shell's own menu button could not be tapped. The element stays
    // (child counts feed `> :first-child` mechanics); only its ability to be a target goes.
    // The other half the rule above makes necessary: a box that DOES paint says it is a target,
    // because `none` inherits and any row above it may now be carrying it.
    // A box that paints is a target by its layout box class; one that paints nothing outranks it (#2283).
    'pointer-events': paintsNothing(box) ? 'none' : undefined,
  };

  // ELEVATION DECIDES WHAT IS ON TOP, not just how deep the shadow is (C# twin). A raised surface
  // that anything drawn after it covers is not raised — which is what chrome pinned over a
  // scrolling page kept discovering. z-index needs a positioned box, and `relative` is the one that
  // changes nothing else; a box that already positions itself keeps its own.
  if (style.elevation && style.elevation > 0) {
    entries['z-index'] = `${style.elevation}`;
    if (entries['position'] === undefined) entries['position'] = 'relative';
  }

  // The colour of the caret of an entry inside, which CSS hands down (C# twin, #3010).
  if (style.content?.caret) entries['caret-color'] = tokenValue(style.content.caret);
  // A box whose states change the type it hands down says its resting one on itself (C# `StateRestingType`, #3010).
  const typed = changesType(style);
  let restingClass: string | undefined;
  if (typed && (!walkState.typeInherited || style.content?.role != null || style.content?.type != null)) {
    const handed = style.content ? ContentStyle.merge(context.content, style.content) : context.content;
    if (handed?.type) Object.assign(entries, typeEntries(handed.type));
    else restingClass = `eq-type-${(handed?.role ?? 'bodyL').toLowerCase()}`;
  }

  // A SIMULATED state REPLACES the base declarations, before they are atomized. Adding a second
  // class for the same property instead would leave the winner to stylesheet insertion order —
  // every atomic class has equal specificity — and would emit a class set the C# side does not.
  // Hover, then the control's focus, then its press: the order a real one wins by specificity (C#).
  if (hover && walkState.simulatedState & SIMULATED_HOVERED) applyDiff(entries, hover, style);
  if (focus && walkState.simulatedState & SIMULATED_FOCUSED) applyDiff(entries, focus, style);
  if (pressed && walkState.simulatedState & SIMULATED_PRESSED) applyDiff(entries, pressed, style);

  // What a caller places the box with beside its look: a custom layout's room and its children's boxes (#1556).
  if (extra) Object.assign(entries, extra);
  if (claim) {
    requireClaim(claim);
    reachedFrom(claim.within ?? null, openRecord());
    if (entries['position'] === undefined) entries['position'] = 'relative';
    entries['--eq-cut-pad'] = cutLength(claim.padding);
  }
  const result = element('div', entries);
  // border-box and a target, by the class every layout box carries (C# twin, WebLoweringVisitor.LayoutBox, #2283).
  prependClass(result, restingClass ? `${LAYOUT_BOX} ${restingClass}` : LAYOUT_BOX);
  if (claim) {
    const under = holdsALineUnder(style) ? ` ${CUTOUT_UNDER}` : '';
    result.attributes['class'] = `${result.attributes['class']} ${CUTOUT_BOX}${under}`;
  }

  // Inside a control the hover is the control's (C# twin, #614); a control of several nodes has families of its
  // own for all three (#2602).
  const severalNodes = walkState.inControlNode;
  const rule = (pseudo: string, diff: StyleDiffValue): void => {
    appendEntries(result, pseudo, diffEntries(diff, style, variantsOf(pseudo)), !says);
    ruled.push([pseudo, diff]);
  };
  if (hover && !(walkState.simulatedState & SIMULATED_HOVERED))
    rule(severalNodes ? NODE_HOVER : walkState.inEnabledControl ? CONTROL_HOVER : ':hover', hover);
  if (focus && !(walkState.simulatedState & SIMULATED_FOCUSED))
    rule(severalNodes ? NODE_FOCUS : CONTROL_FOCUS, focus);
  if (pressed && !(walkState.simulatedState & SIMULATED_PRESSED))
    rule(severalNodes ? NODE_PRESSED : CONTROL_PRESSED, pressed);
  // The control's POPULATED state (C# twin, #3010): a rule on the control, outside every one of which it never
  // applies. A simulated state is laid over it, as over the header's scroll below.
  if (style.populated && walkState.controlDepth > 0) {
    let populated: StyleDiffValue = style.populated;
    if (hover && walkState.simulatedState & SIMULATED_HOVERED) populated = laidOver(populated, hover);
    if (focus && walkState.simulatedState & SIMULATED_FOCUSED) populated = laidOver(populated, focus);
    if (pressed && walkState.simulatedState & SIMULATED_PRESSED) populated = laidOver(populated, pressed);
    rule(NODE_POPULATED + walkState.controlDepth, populated);
  }
  // The HEADER's scroll (C# twin, #1769): a rule on the nearest header's attribute, which the
  // controller sets, so a header with no scrolled style of its own is tracked as soon as a box asks.
  // A simulated state was written into the resting declarations, which the scrolled rule outweighs,
  // so the state it pictures is laid over the scroll, in the order a real one wins (C# twin).
  if (style.scrolled) {
    let scrolled: StyleDiffValue = style.scrolled;
    if (hover && walkState.simulatedState & SIMULATED_HOVERED) scrolled = laidOver(scrolled, hover);
    if (focus && walkState.simulatedState & SIMULATED_FOCUSED) scrolled = laidOver(scrolled, focus);
    if (pressed && walkState.simulatedState & SIMULATED_PRESSED) scrolled = laidOver(scrolled, pressed);
    rule(HEADER_SCROLLED, scrolled);
    installScrolledController();
  }
  // The HEADER's collapse (C# twin, #1558), over its scroll and under the states above: ordinary rules that blend the
  // box into its collapsed look as the header around it publishes how far it has collapsed. A state a picture shows
  // is written into the resting declarations, which the collapse outweighs, so a member one of them sets is the state's.
  if (style.collapsed) {
    // A collapsed border blends colours alone, so its widths and lines are the box's own (C# twin, #712).
    if (style.collapsed.border != null) requireCollapsedShape(style.border ?? NO_BORDER, style.collapsed.border);
    const shown: StyleDiffValue[] = [];
    if (hover && walkState.simulatedState & SIMULATED_HOVERED) shown.push(hover);
    if (focus && walkState.simulatedState & SIMULATED_FOCUSED) shown.push(focus);
    if (pressed && walkState.simulatedState & SIMULATED_PRESSED) shown.push(pressed);
    appendEntries(result, HEADER_COLLAPSED, collapsedDeclarations(style, style.collapsed, shown), !says);
    installScrolledController();
  }

  if (child) {
    // A box with a DECIDED height hands it to an auto-sized CONTAINER child — the C# twin, and
    // the web half of the layout engine's block stretch. `100%` rather than a number so CSS
    // answers the indeterminate case the same way the layout does: inside an auto-height parent
    // a percentage height computes to auto, and the child hugs exactly as before.
    if (stretchesChildHeight(box)) appendAtomic(child, { height: '100%' });
    result.children.push(child);
  }
  if (claim) result.children.push(...cutoutPieces());
  return sized ? sizedSlot(result, style, glides, ruled) : result;
}

/** The custom property the slot of a box a state resizes reads (C# `GlideTimings.Channels`). */
const SIZE_GLIDE = '--eq-glide-size';

/** C# `Slot`: a slot of the box's resting size, which takes its place in layout and what a parent sets on its child,
 * holding the box centred on it, so a state's size moves nothing around it (#2569). */
function sizedSlot(
  box: HtmlNode,
  style: BoxStyleValue,
  glides: GlideTimings,
  ruled: readonly (readonly [string, StyleDiffValue])[],
): HtmlNode {
  const slot = element('div', {
    width: sizeValue(style.width),
    height: sizeValue(style.height, true),
    'flex-shrink': rigid(style.width, style.height),
    'min-width': style.minWidth && style.minWidth > 0 ? px(style.minWidth) : undefined,
    'min-height': style.minHeight && style.minHeight > 0 ? px(style.minHeight) : undefined,
    'max-width': sizeValue(asSize(style.maxWidth)),
    'max-height': sizeValue(asSize(style.maxHeight), true),
    // A resting size that changes glides here, where it is: the box fills the slot and follows.
    transition: sizeTransition(glides),
    // The slot reads the size's motion as the box does, and takes it from the same states' rules (C# twin, #3012).
    [SIZE_GLIDE]: glides.declarations()[SIZE_GLIDE],
  });
  prependClass(slot, STATE_SLOT);
  for (const [pseudo, diff] of ruled) {
    const value = diff.transition ? GlideTimings.stateDeclarations(diff.transition)[SIZE_GLIDE] : undefined;
    if (value !== undefined) appendEntries(slot, pseudo, { [SIZE_GLIDE]: value });
  }
  slot.children.push(box);
  return slot;
}

/** What a box holds, lowered knowing whether a box around it already writes the type (the C# `LowerUnderItsLook`, #3010). */
function lowerUnderItsType(child: VisualNodeValue, style: BoxStyleValue, context: LoweringContext, path: string): HtmlNode | null {
  const inherited = walkState.typeInherited;
  if (changesType(style)) walkState.typeInherited = true;
  else if (style.content?.role != null || style.content?.type != null) walkState.typeInherited = false;
  try {
    return lowerNode(child, context, null, path);
  } finally {
    walkState.typeInherited = inherited;
  }
}

/** The C# `BoundsItsHeight`: a least or a greatest height, on a box that hugs or that fills what may state none. */
function boundsItsHeight(style: BoxStyleValue): boolean {
  const kind = style.height?.kind ?? 'hug';
  if (kind !== 'hug' && kind !== 'fill') return false;
  return (style.minHeight ?? 0) > 0 || sizeValue(asSize(style.maxHeight), true) !== undefined;
}

/**
 * The C# `AnArmFillsTheHeight`: whether a box's child fills its height, or an arm of the adaptive node it is does. While the
 * page holds every arm the box cannot know which one shows, so one that fills is enough, and the others keep their own.
 */
function anArmFillsTheHeight(node: HtmlNode): boolean {
  return drawsNoBox(node) ? elementsIn(node).some(anArmFillsTheHeight) : atomicDeclaration(node, 'height') === '100%';
}

/**
 * The C# `KeepItsOwnSize`: gives an item of the grid the size the box gives it when it holds it alone. What fills is laid out
 * by this grid then too, and it stretches over the column, where a block leaves a button as wide as what it holds, and a
 * link, which is a block, as wide as the box. What does not fill is laid out by a block, or by the column a capped box is
 * (`room` says the height that box leaves it): it is as tall as what it holds, and a column stretches it over its width and
 * shrinks what states a height or cuts what it holds. A layer is held to the window, so none of this is said to it.
 */
function keepItsOwnSize(node: HtmlNode, room: string | undefined): void {
  if (drawsNoBox(node)) {
    writesBelow(node);
    return elementsIn(node).forEach((inner) => keepItsOwnSize(inner, room));
  }
  if (standsOutOfTheFlow(node)) return;
  const says = (prop: string) => atomicDeclaration(node, prop);
  const height = says('height');
  const inAColumn = room !== undefined && height !== '100%';
  if (!inAColumn && !says('width') && !takesTheWidthItIsGiven(node) && node.tag !== 'a')
    mergeAtomicDeclaration(node, 'justify-self', 'start');
  if (!height) mergeAtomicDeclaration(node, 'align-self', 'start');
  if (!inAColumn || says('flex-shrink') || !(height ?? says('overflow'))) return;
  const own = says('max-height');
  replaceAtomicDeclaration(node, 'max-height', own ? `min(${own}, ${room})` : '100%');
}

/** The C# `StandsOutOfTheFlow`: an overlay's layer, whose class holds it to the window, or what states its position. */
function standsOutOfTheFlow(node: HtmlNode): boolean {
  const position = atomicDeclaration(node, 'position');
  return position === 'fixed' || position === 'absolute' || (node.attributes['class'] ?? '').split(' ').includes('eq-overlay');
}

/** The C# `RoomUnderItsCap`: the height a capped box leaves what it holds, as a term of a CSS sum. */
function roomUnderItsCap(style: BoxStyleValue): string {
  const kept = (style.border ?? NO_BORDER).room;
  const edges = (style.padding?.top ?? 0) + (style.padding?.bottom ?? 0) + kept.top + kept.bottom;
  const cap = sizeValue(asSize(style.maxHeight), true)!;
  return edges > 0 && cap !== '100%' ? `${cap} - ${px(edges)}` : cap;
}

/** The elements a node holds, its texts left out. */
function elementsIn(node: HtmlNode): HtmlNode[] {
  return node.children.filter((child) => child.textContent === undefined);
}

/** The C# `CapsItsChild`: a height cap, no decided height, and a child to bound. */
function capsItsChild(box: BoxNode): boolean {
  const style = box.style;
  if (!box.child || !style) return false;
  if (style.height && style.height.kind !== 'hug') return false;
  return sizeValue(asSize(style.maxHeight), true) !== undefined;
}

/** The C# `StretchesChildHeight`: the box decided a height, and the child is an auto-sized
 * container. Text, images and icons size themselves; a control hugs (the inline-block fence). */
function stretchesChildHeight(box: BoxNode): boolean {
  const height = box.style?.height?.kind;
  if (!height || height === 'hug') return false;
  const child = box.child as VisualNodeValue | undefined;
  if (!child) return false;
  if (child.nodeKind === 'box') return ((child as BoxNode).style?.height?.kind ?? 'hug') === 'hug';
  if (child.nodeKind === 'row' || child.nodeKind === 'column')
    return ((child as FlexNodeValue).height?.kind ?? 'hug') === 'hug';
  return false;
}

export function lowerFlex(flex: FlexNodeValue, context: LoweringContext, path: string): HtmlNode {
  const horizontal = flex.nodeKind === 'row';
  // A gap below zero overlaps the children (#814), and CSS takes no negative gap (C# `LowerFlex`): a start margin
  // on each child, and the container's start padding gives back the one before the first child of each line.
  const overlap = Math.min(flex.gap, 0);
  const lineOverlap = flex.wrap ? Math.min(flex.runGap ?? flex.gap, 0) : 0;
  const result = element('div', {
    display: 'flex',
    'flex-direction': horizontal ? 'row' : 'column',
    // Spec S3 wrap mirror: "row-gap column-gap" in the stacking order of the container's axis.
    'flex-wrap': flex.wrap ? 'wrap' : undefined,
    gap: gapValue(flex, horizontal),
    'justify-content': mainAlign(flex.main),
    'align-items': crossAlign(flex.cross),
    width: sizeValue(flex.width),
    height: sizeValue(flex.height, true),
    'flex-shrink': rigid(flex.width, flex.height),
    // FILL means "the parent's extent, never more" — and a flex item's automatic minimum size
    // OVERRIDES width, so long content grew a Fill row past its parent (C# twin).
    'min-width': flex.width?.kind === 'fill' ? '0' : undefined,
    'min-height': flex.height?.kind === 'fill' ? '0' : undefined,
    ...paddingEntries(overlapPadding(flex.padding, horizontal, overlap, lineOverlap)),
    // A layout node that PAINTS NOTHING is not a hit target — the C# twin, and the framework's
    // inspiration deciding it: Flutter's RenderBox.hitTestSelf answers false, so a Row is
    // invisible to a tap and only its children register. Every DOM element is a target whether it
    // draws or not, which is why a transparent full-width band swallowed clicks meant for what
    // was behind it. Verified in a browser, not only in a fixture: the same empty point in the
    // same row hits the row before this and passes through after.
    ...backgroundEntries(flex.background),
    'pointer-events': flex.background ? undefined : 'none',
    'border-radius':
      flex.cornerRadius && !isZeroRadii(flex.cornerRadius)
        ? radiusValue(flex.cornerRadius)
        : undefined,
  });
  // border-box, and a target when it paints, by the layout box's class, as a Box (C# twin, #2283).
  prependClass(result, LAYOUT_BOX);

  const item = (child: VisualNodeValue, childPath: string) =>
    lowerFlexItem(child, context, horizontal, childPath, overlap, lineOverlap);
  for (let i = 0; i < flex.children.length; i++) {
    const lowered = placeChild(flex.children[i], path + '/' + i, context, item);
    if (lowered) result.children.push(lowered);
  }
  return result;
}

/** The container's padding with what gives back the margin before the first child of each line, for a gap below zero. */
function overlapPadding(
  padding: EdgeInsetsValue | null | undefined,
  horizontal: boolean,
  overlap: number,
  lineOverlap: number,
): EdgeInsetsValue | null | undefined {
  if (overlap === 0 && lineOverlap === 0) return padding;
  const around = padding ?? { start: 0, top: 0, end: 0, bottom: 0 };
  return {
    start: around.start - (horizontal ? overlap : lineOverlap),
    top: around.top - (horizontal ? lineOverlap : overlap),
    end: around.end,
    bottom: around.bottom,
  } as EdgeInsetsValue;
}

/** One item of a flex line (the C# `LowerFlexItem` twin): lowered on the line's axis, aligned
 * on its own when it says so (spec S1 align-self), and started early by the overlap of a gap below zero. */
function lowerFlexItem(
  child: VisualNodeValue,
  context: LoweringContext,
  horizontal: boolean,
  path: string,
  overlap: number,
  lineOverlap: number,
): HtmlNode | null {
  const lowered = lowerNode(child, context, horizontal, path);
  if (!lowered) return null;
  // A floating Pinned is out of the flow (#2161), so it overlaps nothing.
  const floating = (child as { nodeKind?: string; float?: boolean }).float === true;
  if ((overlap < 0 || lineOverlap < 0) && !floating) {
    const [start, top] = horizontal ? [overlap, lineOverlap] : [lineOverlap, overlap];
    if (start < 0) mergeAtomicDeclaration(lowered, 'margin-inline-start', px(start));
    if (top < 0) mergeAtomicDeclaration(lowered, 'margin-top', px(top));
  }
  const self = child.alignSelf;
  if (self) mergeAtomicDeclaration(lowered, 'align-self', crossAlign(self));
  return lowered;
}

export function placeChild(
  child: VisualNodeValue,
  path: string,
  context: LoweringContext,
  rule: PlaceRule,
): HtmlNode | null {
  if ((child as { nodeKind?: string }).nodeKind === 'adaptive') {
    return decorate(
      child,
      lowerAdaptive(
        child as unknown as AdaptiveNodeValue,
        path,
        (arm, armPath) => placeChild(arm, armPath, context, rule),
        context,
      ),
    );
  }
  if (!buildsItsOwnNode(child)) return rule(child, path);

  // A component builds in its own turn, once, so the rule waits for what it builds (C# twin, #738).
  const outer = walkState.placing;
  walkState.placing = rule;
  try {
    return rule(child, path);
  } finally {
    walkState.placing = outer;
  }
}

/** The line's `justify-content`. Safe, because CSS's own center and flex-end push the start of what overflows
 * out of any scroller's reach (#2596; C# twin: `LowerFlex`). */
function mainAlign(value: FlexNodeValue['main']): string {
  switch (value) {
    case 'center':
      return 'safe center';
    case 'end':
      return 'safe flex-end';
    case 'spaceBetween':
      return 'space-between';
    default:
      return 'flex-start';
  }
}

function gapValue(flex: FlexNodeValue, horizontal: boolean): string | undefined {
  // Below zero is written as margins (lowerFlex), and as nothing here.
  const run = Math.max(flex.runGap ?? flex.gap, 0);
  const gap = Math.max(flex.gap, 0);
  if (flex.wrap && run !== gap) {
    return horizontal ? `${px(run)} ${px(gap)}` : `${px(gap)} ${px(run)}`;
  }
  return flex.gap > 0 ? px(flex.gap) : undefined;
}

function crossAlign(value: FlexNodeValue['cross']): string {
  switch (value) {
    case 'start':
      return 'flex-start';
    case 'center':
      return 'center';
    case 'end':
      return 'flex-end';
    default:
      return 'stretch';
  }
}

/**
 * The cap a FILL child puts on itself — the C# `CapsAt` twin, and it walks the SAME chain by NAME
 * rather than by "anything with a child". A structural walk would pull a max-width through node
 * kinds the C# side does not traverse, and the two would disagree about a layout on a page where
 * nothing else is wrong.
 *
 * A wrapper stands in for its child in the parent's layout, so it carries the WHOLE width
 * contract: taking the 100% and dropping the max-width leaves a full-width wrapper holding a
 * narrower block, the child pinned to the start edge, and a centring row with nothing to centre.
 */
export function capsAt(node: unknown): SizeValueValue | undefined {
  const value = node as
    { nodeKind?: string; style?: { maxWidth?: SizeValueValue | number }; child?: unknown } | null;
  if (!value) return undefined;
  switch (value.nodeKind) {
    case 'box':
      return asSize(value.style?.maxWidth);
    case 'inherited':
      return capsAt(value.child);
    // The cap of what it built for the value it appears at, as `fills` reads it (C# twin).
    case 'animatedBuilder': {
      const animated = value as unknown as AnimatedBuilderValue;
      return capsAt(animated.builder(animated.arrivalValue));
    }
    default:
      return standsInForItsWidth(value.nodeKind) ? capsAt(value.child) : undefined;
  }
}

/** Whether a node requests Fill per axis — wrappers must stretch for the 100% chain to reach it. */
export function fills(node: VisualNodeValue): { width: boolean; height: boolean } {
  switch (node.nodeKind) {
    // A builder's box fills on both axes, whatever it built inside it (C# twin), and a custom layout takes its
    // room as a builder does.
    case 'layoutBuilder':
    case 'customMultiChildLayout':
    case 'customSingleChildLayout':
    // A Hero's picture covers the room it is given.
    case 'heroPicture':
      return { width: true, height: true };
    // A value that moves draws no box of its own and takes what it built, which the browser reads as the server
    // does, for the value the node appears at (C# twin).
    case 'animatedBuilder': {
      const animated = node as AnimatedBuilderValue;
      return fills(animated.builder(animated.arrivalValue));
    }
    case 'box': {
      const style = (node as BoxNode).style ?? ({} as BoxStyleValue);
      return { width: style.width?.kind === 'fill', height: style.height?.kind === 'fill' };
    }
    case 'row':
    case 'column': {
      const flex = node as FlexNodeValue;
      return { width: flex.width?.kind === 'fill', height: flex.height?.kind === 'fill' };
    }
    case 'stack': {
      const stack = node as StackNode;
      return { width: stack.width?.kind === 'fill', height: stack.height?.kind === 'fill' };
    }
    case 'scrollView': {
      const scroll = node as ScrollViewNode;
      return { width: scroll.width?.kind === 'fill', height: scroll.height?.kind === 'fill' };
    }
    case 'tableViewport': {
      // A table viewport's hug is a fill: it takes the room it is given unless it says how large (C# twin).
      const table = node as unknown as TableViewportNode;
      const sized = (kind?: string) => kind === 'fixed' || kind === 'windowMinus';
      return { width: !sized(table.width?.kind), height: !sized(table.height?.kind) };
    }
    case 'image': {
      // An image fills each axis it was given a fill on; the other follows from its aspect (C# twin).
      const image = node as unknown as ImageNode;
      return { width: image.width.kind === 'fill', height: image.height.kind === 'fill' };
    }
    case 'drawing': {
      // A drawing at its parent's width fills across; its height follows from its aspect (C# twin).
      const width = (node as DrawingNode).width as unknown;
      return { width: typeof width === 'object' && (width as { kind?: string } | null)?.kind === 'fill', height: false };
    }
    case 'pressable':
      return fills((node as PressableNode).child);
    case 'adjustable':
      return fills((node as AdjustableNode).child as VisualNodeValue);
    case 'progress':
      return fills((node as unknown as ProgressNode).child as VisualNodeValue);
    case 'liveRegion':
      return fills((node as unknown as LiveRegionNode).child as VisualNodeValue);
    case 'group':
      return fills((node as unknown as GroupNode).child as VisualNodeValue);
    case 'control':
      return fills((node as unknown as ControlNode).child as VisualNodeValue);
    case 'layoutId':
      return fills((node as unknown as LayoutIdValue).child as VisualNodeValue);
    case 'mergeSemantics':
      return fills((node as unknown as MergeSemanticsNode).child as VisualNodeValue);
    case 'excludeSemantics':
      return fills((node as unknown as ExcludeSemanticsNode).child as VisualNodeValue);
    case 'labelPart':
    case 'descriptionPart':
    case 'borderCutout':
    case 'semantics':
      return fills((node as unknown as LabelPartNode).child as VisualNodeValue);
    case 'navigable':
      // A grid host has ROWS, not one child: nothing to inherit a fill from.
      return { width: false, height: false };
    case 'hoverable':
      return fills((node as HoverableNode).child);
    case 'dropTarget':
      return fills((node as DropTargetNode).child);
    case 'contextTarget':
      return fills((node as ContextTargetNode).child);
    case 'listener':
      return fills((node as unknown as ListenerNode).child);
    case 'rawGestureDetector':
      return fills((node as unknown as RawGestureDetectorNode).child);
    case 'focus':
    case 'focusScope':
      return fills((node as unknown as FocusWrapperNode).child);
    case 'sortable':
      return fills((node as unknown as SortableNode).child);
    case 'sortableItem':
      return fills((node as unknown as SortableItemNode).child);
    case 'dropZone':
      return fills((node as unknown as DropZoneNode).child);
    case 'dragItem':
      return fills((node as unknown as DragItemNode).child);
    case 'simulated':
      return fills((node as SimulatedNode).child);
    case 'opacityMask':
      return fills((node as unknown as OpacityMaskNode).child);
    case 'inFlow':
      return fills((node as InFlowNode).child);
    case 'hero':
      return fills((node as unknown as HeroNode).child);
    case 'inherited':
      return fills((node as unknown as InheritedNode).child);
    case 'inView':
      return fills((node as InViewNode).child);
    case 'measured':
      return fills((node as MeasuredNode).child);
    case 'flexible':
      return fills((node as FlexibleNode).child);
    case 'loopMotion':
      return fills((node as LoopMotionNode).child);
    // The rest of the wrappers the vocabulary calls layout-transparent (C# `IsLayoutTransparent`,
    // which the C# `Fills` reads): a kind missing here answers "does not fill", silently.
    case 'safeArea':
      return fills((node as unknown as SafeAreaNode).child as VisualNodeValue);
    case 'draggable':
      return fills((node as unknown as DraggableNode).child as VisualNodeValue);
    case 'dragDismiss':
      return fills((node as unknown as DragDismissNode).child as VisualNodeValue);
    case 'link':
      return fills((node as unknown as LinkNode).child as VisualNodeValue);
    case 'pinned':
      // As tall as its content whatever holds it, so it fills no height (#2590).
      return { width: fills((node as unknown as PinnedNode).child as VisualNodeValue).width, height: false };
    case 'presence':
      return fills((node as unknown as PresenceNode).child as VisualNodeValue);
    case 'shortcut':
      return fills((node as unknown as ShortcutNode).child as VisualNodeValue);
    case 'codeSurface':
      return fills((node as unknown as CodeSurfaceNode).child as VisualNodeValue);
    case 'sheetSurface':
      return fills((node as unknown as SheetSurfaceNode).child as VisualNodeValue);
    default:
      return { width: false, height: false };
  }
}

/** An element that lays out as its children and draws no box: `display: contents`, or an Adaptive
 * arm's gate, whose rules make it contents in its range and nothing outside it (C# twin). */
export function drawsNoBox(node: HtmlNode): boolean {
  if (atomicDeclaration(node, 'display') === 'contents') return true;
  return (node.attributes['class'] ?? '').split(' ').some((cls) => isAdaptiveGate(cls));
}

export function lowerFlexible(
  flexible: FlexibleNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode {
  // flex: grow shrink basis. A basis of 0 stays `0%` — the historical output, and the one that
  // matches the native leftover-by-weight distribution. A non-zero basis is the size the line
  // breaker measures against in a WRAPPING container, which is what lets two panes sit side by
  // side while there is room and take a line each when there is not. min-size 0 lets text shrink to
  // ellipsis instead of pushing siblings (the truncation contract). A ZERO weight takes no share
  // (#680): it keeps its basis, and without one starts from its content, `auto`, as the C# twin
  // writes it — `0%` would size an item that never grows at nothing. The basis is a length like any
  // other, so it goes through `px`, the twin of TokenCss.Px: written raw, a basis of 540.125 was
  // `540.125px` here and `540.13px` on the server, two classes for one style (#692).
  //
  // The item is a grid of one cell, so a child without a size of its own fills it on both axes and a fixed one keeps
  // its size (#2590); slot.ts carries it through the wrappers around the child.
  const basis =
    flexible.basis !== undefined && flexible.basis > 0
      ? px(flexible.basis)
      : flexible.flex === 0
        ? 'auto'
        : '0%';
  const shrink = flexible.shrink ?? 1;
  const floor = flexible.keepsContent === true ? 'max-content' : '0';
  const node = element('div', {
    ...CELL,
    flex: `${flexible.flex} ${shrink} ${basis}`,
    // Spec B14: weight changes animate; the component omits the flag on a regression (snap).
    transition:
      flexible.animateChanges === true
        ? 'flex-grow var(--eq-motion-base) var(--eq-curve-standard)'
        : undefined,
    'min-width': horizontalAxis !== false ? floor : undefined,
    'min-height': horizontalAxis === false ? floor : undefined,
  });
  const child = lowerSlotted(() => lowerNode(flexible.child, context, horizontalAxis, path + '/0'));
  if (child) node.children.push(child);
  return node;
}

/** The words a lowered element says, in reading order — the C# WordsOf twin (the tooltip id hashes them). */
function wordsOf(node: HtmlNode): string {
  return (node.textContent ?? '') + node.children.map(wordsOf).join('');
}

/**
 * Wave 3 mirror of the C# LowerAnchored: position:relative host (generated .eq-anchorhost),
 * invisible fixed scrim as a REAL pressable while dismissible, and the absolute panel positioned
 * by the generated placement classes, with the gap riding the margin as an atomic declaration, until
 * `dom/anchor-panels.ts` draws it over the page and places it in the window.
 */
export function lowerAnchored(node: AnchoredNode, context: LoweringContext, path: string): HtmlNode {
  const host: HtmlNode = {
    tag: 'div',
    attributes: {
      class: node.openOnHover === true ? 'eq-anchorhost eq-hoverreveal' : 'eq-anchorhost',
    },
    events: {},
    children: [],
  };
  // C# twin: the tooltip id hashes the words of the LOWERED panel, which is lowered first, once — a component
  // in the panel says its words only once it is built — and, a panel with none, its place in the tree. SSR and
  // hydration agree because both read the same words of the same lowered panel.
  let describedBy: string | null = null;
  let hoverPanel: HtmlNode | null = null;
  if (node.describesAnchor === true && node.openOnHover === true) {
    hoverPanel = outsideTheSlot(() => buildAnchorPanel(node, context, path));
    const words = wordsOf(hoverPanel);
    describedBy = words.length > 0 ? `eq-tip-${hashDeclaration(words)}` : `eq-tip-at-${pathScope(path)}`;
  }

  // The menu/listbox contract: the id is the panel's place in the tree, not a hash of its text — an adaptive shell
  // mounts the same menu twice (desktop and compact layouts), and two open clones hashing their
  // text would collide, sending aria-activedescendant to whichever came first in the document. The C# producer writes
  // the same one: a panel with a motion is in the server's page while it is closed, so hydration compares it (#2913).
  const panelRole =
    node.panelRole === 'menu' || node.panelRole === 'listbox' || node.panelRole === 'dialog'
      ? node.panelRole
      : null;
  const panelId = panelRole ? `eq-panel-${pathScope(path)}` : null;

  // The name a listbox takes from the textarea it completes (C# twin): a combobox names the list it controls, and a
  // textbox does not, so the list is named after the field, as a web autocomplete labels its listbox by its input.
  let listName: string | undefined;
  const anchor = lowerNode(node.anchor, context, null, path + '/0');
  if (anchor) {
    // What is written below lands on the control inside, whichever component drew it.
    if (describedBy || panelId) writesInto(anchor);
    // C# twin: a painted scrim dims the page, never its own anchor. Motion panels keep the class
    // in BOTH states — the scrim is still fading out after close.
    if (node.scrimStyle && node.onDismiss && (node.open === true || node.motion))
      prependClass(anchor, 'eq-anchor-above');
    // On the control a pressable lent itself to, when the anchor is one (#2319): the wrapper is no stop, the control is.
    if (describedBy) (lentControlOf(anchor) ?? anchor).attributes['aria-describedby'] = describedBy;
    // The anchor's half of the menu/listbox pattern (C# twin), on the element the keyboard is in while
    // the panel shows: the trigger button at the anchor's root, or the text control of a field the anchor
    // holds, which keeps the focus while the arrows walk the list (#1083). A screen reader follows an
    // aria-activedescendant only on the focused element, and the field's shell is not it.
    if (panelId) {
      // A trigger a pressable made of a control (a Menu's icon button) is that control, which carries it (#2319).
      const keyed = textControlOf(anchor) ?? lentControlOf(anchor) ?? anchor;
      keyed.attributes['aria-haspopup'] =
        panelRole === 'listbox' ? 'listbox' : panelRole === 'dialog' ? 'dialog' : 'menu';
      // A textarea stays the textbox it is: HTML allows it no other role, so neither the combobox role nor the
      // aria-expanded only a combobox takes. The list it controls and the option it points at say one is showing, as
      // a code surface's own options make its door say (C# twin).
      const textarea = keyed.tag === 'textarea';
      if (panelRole === 'listbox' && !textarea) keyed.attributes['role'] = 'combobox';
      if (panelRole === 'listbox' && textarea) listName = keyed.attributes['aria-label'];
      // A text control has no Pressable to say whether its list shows, so it says so here (C# twin).
      if (panelRole === 'listbox' && keyed !== anchor && !textarea)
        keyed.attributes['aria-expanded'] = node.open === true ? 'true' : 'false';
      if (node.open === true) {
        keyed.attributes['aria-controls'] = panelId;
        const active = node.activeIndex ?? -1;
        if (active >= 0) keyed.attributes['aria-activedescendant'] = `${panelId}-${active}`;
      }
      // A code surface's door a listbox hangs from (a formula bar's field, whose list stands outside its clip, #989):
      // while its list shows, a field that completes from it (C# twin).
      if (panelRole === 'listbox' && keyed !== anchor && keyed.attributes['class'] === 'eq-code-input' && node.open === true)
        keyed.attributes['aria-autocomplete'] = 'list';
    }
    host.children.push(anchor);
  }
  if (node.openOnHover === true) {
    hoverPanel ??= outsideTheSlot(() => buildAnchorPanel(node, context, path));
    if (describedBy) {
      hoverPanel.attributes['role'] = 'tooltip';
      hoverPanel.attributes['id'] = describedBy;
    }
    host.children.push(hoverPanel);
    return host;
  }
  // C# twin: open/close MOTION keeps panel + scrim mounted in both states (element identity is
  // what lets the CSS transitions glide); without it, closed renders nothing.
  if (node.open !== true && !node.motion) return host;

  if (node.onDismiss) {
    // Escape closes an open panel — a menu you opened with the keyboard has to be closable with it.
    // Declared through the same channel a Shortcut node uses, so the stacking comes for free: the
    // dispatcher runs the LAST declared match, which is the panel on top. C# twin: the Photon
    // realizer registers the identical binding while the panel is open. A closed panel with motion
    // stays mounted for its transition and holds no binding: it would take Escape from an open panel
    // earlier in the tree, and call its own onDismiss while closed (#2215).
    if (node.open === true)
      declareShortcut({
        chord: chordId({ key: 'Escape' }),
        handler: node.onDismiss,
        live: liveInEnclosingArms(),
      });

    // Mega-menu dimming (C# twin): scrimStyle paints the outside-tap scrim as a full Box.
    const veil = {
      nodeKind: 'pressable',
      child: {
        nodeKind: 'box',
        style: {
          ...(node.scrimStyle ?? {}),
          width: { kind: 'fill', value: 0 },
          height: { kind: 'fill', value: 0 },
        },
      },
      onPressed: node.onDismiss,
      label: 'Dismiss',
    } as unknown as VisualNodeValue;
    const scrim = outsideTheSlot(() => lowerNode(veil, context, null, path + '/s'));
    if (scrim) {
      const existing = scrim.attributes['class'];
      scrim.attributes['class'] = existing ? `${existing} eq-anchor-scrim` : 'eq-anchor-scrim';
      if (node.motion) {
        // C# twin: the scrim cross-fades with the panel and, closed, is hidden — out of
        // hit-testing and the focus order — and inert.
        if (node.open !== true) scrim.attributes['inert'] = '';
        appendDeclarations(scrim, {
          transition: motionTransition(node.motion, false, node.open === true),
          ...(node.open === true
            ? {}
            : { opacity: '0', visibility: 'hidden', 'pointer-events': 'none' }),
        });
      }
      host.children.push(scrim);
    }
  }

  const openPanel = outsideTheSlot(() => buildAnchorPanel(node, context, path));
  if (panelId) {
    // A panel holding a COMPOSITE (C15's calendar) is a dialog: focus moves INTO it, so its rows
    // are not items the trigger's activedescendant can point at.
    openPanel.attributes['role'] =
      panelRole === 'listbox' ? 'listbox' : panelRole === 'dialog' ? 'dialog' : 'menu';
    openPanel.attributes['id'] = panelId;
    if (listName) openPanel.attributes['aria-label'] = listName;
    writesInto(openPanel);
    // Number the item rows in TREE ORDER — the ids aria-activedescendant points at (C# twin).
    numberItemRows(openPanel, panelId, { next: 0 });
  }
  host.children.push(openPanel);
  return host;
}

/** Walks the lowered panel and ids every menuitem/option row — the C# NumberItemRows twin. */
export function numberItemRows(node: HtmlNode, panelId: string, counter: { next: number }): void {
  const role = node.attributes['role'];
  if (role === 'menuitem' || role === 'option') {
    node.attributes['id'] = `${panelId}-${counter.next}`;
    counter.next++;
  }
  for (const child of node.children) numberItemRows(child, panelId, counter);
}

/** Atomizes extra declarations onto an ALREADY-lowered node (the C# realizer's equivalent of
 * assigning more members on `element.Style` before the atomizer runs). */
export function appendDeclarations(node: HtmlNode, entries: Record<string, string | undefined>): void {
  const extra = atomicAttrs(entries);
  if (extra['class']) {
    const existing = node.attributes['class'];
    node.attributes['class'] = existing ? `${existing} ${extra['class']}` : extra['class'];
  }
  if (extra['style']) {
    const existing = node.attributes['style'];
    node.attributes['style'] = existing ? `${existing}; ${extra['style']}` : extra['style'];
  }
}

/**
 * A Stack child as the STACK sees it: a component is read through to what its position built, so a
 * `Positioned` it returns still positions (the C# `ResolveForPositioning` with a frame). Anything
 * else passes through untouched, and a component that built nothing is no layer at all.
 *
 * The lowering of the result happens where it always did — this only decides which branch the child
 * takes, which is the decision `child.nodeKind === 'positioned'` was getting wrong. The frame built
 * every component already, through the owner's boundary and its bound, so the walk ends wherever
 * the chain of components does.
 */
function resolveStackChild(
  child: VisualNodeValue,
  context: LoweringContext,
): { node: VisualNodeValue; position: Position | null } | null {
  // Each step of a chain of components is read inside the position the step before it found, as a
  // component's own lowering reads it, so the chain descends to where its engine stopped it, and what
  // the last one built is lowered inside that last position (C# twin, #1544).
  const frame = frameOf(context);
  let node = child;
  let position: Position | null = null;
  while (buildsItsOwnNode(node)) {
    const at: VisualNodeValue = node;
    const step: ComponentPosition = frame.within(position, () => frame.at(at));
    if (!step.built) return null;
    node = step.built as unknown as VisualNodeValue;
    position = step.position;
  }
  return { node, position };
}

/** The C# BuildAnchorPanel twin. */
function buildAnchorPanel(node: AnchoredNode, context: LoweringContext, path: string): HtmlNode {
  // A panel at a point of the anchor (#1531) takes no edge's class: its corner stands at the point, plus the gap
  // on both axes (C# twin).
  const at = node.at ?? null;
  const top =
    at === null &&
    (node.placement === 'topStart' || node.placement === 'topEnd' || node.placement === 'topCenter');
  const gap = node.gap ?? 4;
  // HOVER BRIDGE (C# twin): hover-open panels carry the gap as PADDING — part of the hoverable
  // area — so crossing it never drops the host's :hover. Click-open panels keep the margin.
  const gapProp = node.openOnHover === true ? 'padding' : 'margin';
  const motion = node.openOnHover === true ? null : node.motion;
  const closed = motion && node.open !== true;
  // C# twin: open/close glide — fade + a MotionLiftDp nudge toward the anchor; closed ends
  // visibility:hidden (gone from hit-testing and the Tab order once the exit completes).
  const panel = element('div', {
    top: at ? px(at.y) : undefined,
    left: at ? px(at.x) : undefined,
    'margin-left': at && node.openOnHover !== true ? px(gap) : undefined,
    ...(top ? { [`${gapProp}-bottom`]: px(gap) } : { [`${gapProp}-top`]: px(gap) }),
    transition: motion ? motionTransition(motion, true, node.open === true) : undefined,
    opacity: closed ? '0' : undefined,
    transform: closed
      ? `translateY(${px(top ? ANCHOR_MOTION_LIFT : -ANCHOR_MOTION_LIFT)})`
      : undefined,
    // C# twin: a hover panel at rest is hidden, not only transparent, or a reader meets a closed
    // tooltip as a line of its own (#1329); the theme's reveal rules show it.
    visibility: closed || node.openOnHover === true ? 'hidden' : undefined,
    'pointer-events': closed ? 'none' : undefined,
  });
  // C# twin: a closed panel kept mounted is inert, as a closed overlay is, so an autofocus in it asks each time the
  // panel opens (#2913).
  if (closed) panel.attributes['inert'] = '';
  // A press on an open panel that lands on no control of it is the panel's, as on Photon, and moves no keyboard (C# twin:
  // the declared OnMouseDown). The browser would move it to nothing, ending the editing of the field behind the panel: a
  // formula bar holding `=SUM(` loses its caret, and with it the hint standing under it, to a press on the hint's text.
  panel.events['mousedown'] = keepTheKeyboard as unknown as EventHandler;
  if (node.matchAnchorWidth === true) prependClass(panel, 'eq-anchor-match');
  if (!at) prependClass(panel, anchorPlacementClass(node.placement));
  prependClass(panel, 'eq-anchor-panel');
  // Shown before it lowers, as an overlay's child is (C# twin). A panel is a layer of its own on Photon, so it is a
  // scope here too: a dialog panel takes the parts inside it, as a modal layer does, and any other panel drops them
  // (#1916, C# twin).
  const mark = beginParts();
  // The panel is a layer of its own: no box outside it claims a mark inside it (C# twin, #3011).
  const room = { ...context, cutout: null };
  // A hover panel is shown by the page's rules alone, which tell nobody: what is in it is never on a screen.
  const stage = closed || node.openOnHover === true ? { ...room, offstage: true } : room;
  const content = lowerNode(showLayer(node, node.panel, context), stage, null, path + '/1');
  if (content) panel.children.push(content);
  if (node.panelRole === 'dialog') containerLowered(mark, panel);
  else boundaryLowered(mark);
  return panel;
}

/** The C# PlacementClass twin. */
function anchorPlacementClass(placement: AnchoredNode['placement']): string {
  switch (placement) {
    case 'bottomEnd':
      return 'eq-anchor-b-end';
    case 'topStart':
      return 'eq-anchor-t-start';
    case 'topEnd':
      return 'eq-anchor-t-end';
    case 'bottomCenter':
      return 'eq-anchor-b-center';
    case 'topCenter':
      return 'eq-anchor-t-center';
    default:
      return 'eq-anchor-b-start';
  }
}

/**
 * C# twin of the SafeArea lowering: the browser fills `env(safe-area-inset-*)` — zero where there is
 * no cutout, the real number where there is. An edge the caller left out keeps only its own padding.
 */
export function lowerSafeArea(node: SafeAreaNode, context: LoweringContext, path: string): HtmlNode {
  const extra = node.extra;
  const inset = (flag: number, name: string, own: number): string => {
    const env = `env(safe-area-inset-${name}, 0px)`;
    if ((node.edges & flag) === 0) return px(own);
    return own === 0 ? env : `calc(${env} + ${px(own)})`;
  };

  const wrapper = element('div', {
    'padding-top': inset(1, 'top', extra?.top ?? 0),
    'padding-bottom': inset(2, 'bottom', extra?.bottom ?? 0),
    'padding-left': inset(4, 'left', extra?.start ?? 0),
    'padding-right': inset(8, 'right', extra?.end ?? 0),
  });

  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) {
    // C# twin: transparent to its child's size, read off what the child lowered to (a component's
    // fill is only known once it has built), with the insets inside the box it takes.
    if (takeAllItAsksFor(wrapper, child)) mergeAtomicDeclaration(wrapper, 'box-sizing', 'border-box');
    wrapper.children.push(child);
  }
  return wrapper;
}

/**
 * C# `TakeAllItAsksFor`: gives a wrapper the axes the child it holds asks its parent for all of, with the child's cap,
 * and answers whether it asked for any.
 */
export function takeAllItAsksFor(wrapper: HtmlNode, child: HtmlNode): boolean {
  const asked = asksForAll(child);
  // FILL means the parent's extent, never more (C# twin, as lowerFlex writes it).
  if (asked.width) {
    mergeAtomicDeclaration(wrapper, 'width', '100%');
    if (asked.cap !== undefined) mergeAtomicDeclaration(wrapper, 'max-width', asked.cap);
    mergeAtomicDeclaration(wrapper, 'min-width', '0');
  }
  if (asked.height) {
    mergeAtomicDeclaration(wrapper, 'height', '100%');
    mergeAtomicDeclaration(wrapper, 'min-height', '0');
  }
  return asked.width || asked.height;
}

/**
 * C# `AsksForAll`: the axes a lowered element asks its parent for all of, and its width cap, read
 * through every element that draws no box (a display:contents wrapper, an adaptive node's gate),
 * where every arm has to ask it — the page's media rules show one arm at a time, and the parent
 * cannot know which.
 */
export function asksForAll(node: HtmlNode): { width: boolean; height: boolean; cap?: string } {
  reachedInto(node);
  const gate = (node.attributes['class'] ?? '').split(' ').some(isAdaptiveGate);
  if (gate || atomicDeclaration(node, 'display') === 'contents') {
    const inner = elementsIn(node).map(asksForAll);
    if (inner.length === 0) return { width: false, height: false };
    if (inner.length === 1) return inner[0];
    return { width: inner.every((arm) => arm.width), height: inner.every((arm) => arm.height) };
  }
  return {
    width: atomicDeclaration(node, 'width') === '100%',
    height: atomicDeclaration(node, 'height') === '100%',
    cap: atomicDeclaration(node, 'max-width'),
  };
}

/**
 * C# `TakesTheWidthItIsGiven`: whether a lowered element takes the width its parent gives it, as a block with no
 * width of its own does: a `div`, or a text, which is a block whatever its tag. A button, a link, a picture and a
 * drawing are as wide as what they hold. Read through every element that draws no box, as `asksForAll` reads it.
 */
export function takesTheWidthItIsGiven(node: HtmlNode): boolean {
  reachedInto(node);
  if (drawsNoBox(node)) {
    const inner = elementsIn(node);
    return inner.length > 0 && inner.every(takesTheWidthItIsGiven);
  }
  if (atomicDeclaration(node, 'width') !== undefined) return false;
  const display = atomicDeclaration(node, 'display');
  return node.tag === 'div' || display === 'block' || display === '-webkit-box';
}

/** Spec S7 mirror of the C# LowerPinned: CSS `position: sticky` at `offset` from the viewport start. */
export function lowerPinned(node: PinnedNode, context: LoweringContext, path: string): HtmlNode {
  const float = node.float === true;
  // A COLLAPSING header scrolls away by its collapse range before it sticks, so it pins that much above its offset
  // (C# twin, #1558). A floating header is fixed to the viewport and scrolls nowhere, so it has nothing to give up.
  const collapseExtent = float ? 0 : (node.collapseExtent ?? 0);
  // The header's chrome, as a box's: its scrolled state over no resting style, which is where its border finds no
  // room and draws inside the header's edge (C# twin, #712).
  const chrome = { transition: node.transition, scrolled: node.scrolledStyle } as BoxStyleValue;
  const glides = new GlideTimings(node.transition, GlideTimings.namedBy([node.scrolledStyle]));
  // A scrolled border is drawn in the border's slot, which the header declares and reads as a box does.
  const slot = borderSlotEntry(chrome);
  const wrapper = element('div', {
    // Floating chrome (the fixed header) paints above the page; plain pinned stays in flow.
    position: float ? 'fixed' : 'sticky',
    top: px(collapseExtent > 0 ? Math.fround(node.offset - collapseExtent) : node.offset),
    left: float ? '0' : undefined,
    right: float ? '0' : undefined,
    // CHROME, above anything the CONTENT can reach (C# twin's PinnedLayer). Plain pinned sat at 1,
    // one step above nothing, which is a number competing with other numbers: a raised card
    // (elevation carries 1–5) would out-stack the pinned header and scroll straight over it.
    // FLOATING chrome is a band above PINNED chrome, so two of them on one page do not tie.
    'z-index': float ? FLOATING_CHROME_LAYER : PINNED_LAYER,
    // As tall as its content whatever holds it, since it travels inside its parent (C# twin, #2590).
    height: float ? undefined : 'fit-content',
    // Spec S6 (C# twin): the scrolled swap GLIDES instead of flipping in one frame.
    transition: wholeList(glides),
    ...glides.declarations(),
    'box-shadow': BORDER_INSET_VARIABLE in slot ? shadowList(chrome) : undefined,
    ...slot,
  });

  // SCROLL-LINKED diff (C# twin, #506): every member of it, through the builder a box's states
  // use, over the header's own base. The variant applies while the runtime marks the header
  // scrolled, from the surface the header pins to (scrolled-pinned.ts).
  // A header's chrome is no box and states no size, so a scrolled style that sets one is refused (C# twin, #2569).
  requireStatedSize(chrome);
  if (node.scrolledStyle) {
    const entries = diffEntries(node.scrolledStyle, chrome);
    // And a header that paints is in the way of what scrolls under it, where the stack it is a layer of is not (#2865).
    if (paints(node.scrolledStyle)) entries['pointer-events'] = 'auto';
    const classes = atomizeScrolled(handsItsInk(entries));
    if (classes) mergeScrolledClasses(wrapper, classes);
    installScrolledController();
  }

  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) wrapper.children.push(child);

  // A header that collapses is tracked as soon as it is lowered: the runtime's pass publishes its fraction (C# twin).
  if (collapseExtent > 0) installScrolledController();

  // Marked so the offset publisher can MEASURE it — the C# realizer emits the identical attribute,
  // because a bookmark's room above itself is the height of the chrome covering it, and that
  // height is not knowable before layout.
  wrapper.attributes[PINNED_MARKER] = '1';
  // And how far it collapses, for the runtime to publish the fraction the boxes inside blend by (C# twin, #1558).
  if (collapseExtent > 0) wrapper.attributes[COLLAPSE_MARKER] = num(collapseExtent);
  return wrapper;
}

/** Append variant classes to an element's class attribute (sorted upstream). */
function mergeScrolledClasses(node: HtmlNode, classes: string): void {
  const existing = node.attributes['class'];
  node.attributes['class'] = existing ? `${existing} ${classes}` : classes;
}

/**
 * Spec S6 mirror of the C# LowerAdaptive: every declared variant gated by the fixed media rules,
 * each arm lowered by `place` — the rule of the parent that lays it out.
 *
 * WHERE THE DOCUMENT HOLDS ONE ARM (#1783), the node's position holds the arm the window resolves and
 * no other, and that arm is lowered alone, with no gate: the engine chose it for the window's width,
 * and a gate whose media query disagreed by a fraction of a pixel would show nothing. Each arm's box is
 * keyed by its index, the same in both cases, so the render after hydration keeps the shown arm's DOM
 * and takes the others out, and a window crossing a threshold swaps one box for the other.
 */
export function lowerAdaptive(
  node: AdaptiveNodeValue,
  path: string,
  placeArm: (arm: VisualNodeValue, path: string) => HtmlNode | null,
  context: LoweringContext,
): HtmlNode {
  const place = (arm: VisualNodeValue, armPath: string) => lowerArm(() => placeArm(arm, armPath));
  if (!node.medium && !node.expanded) {
    return place(node.compact, path + '/0') ?? element('div', { display: 'contents' });
  }
  const mediumFrom = node.mediumFrom ?? 600;
  const expandedFrom = node.expandedFrom ?? 840;
  if (node.medium) noteThreshold(mediumFrom);
  if (node.expanded) noteThreshold(expandedFrom);
  const wrapper = element('div', { display: 'contents' });
  const position = context.frame?.elementAt(node) ?? null;
  // Where every arm is held, each declared arm is lowered, and one the frame has no position for fails
  // as any component the frame did not build does; only an owner holding one arm leaves arms out.
  const holds = (index: number): boolean =>
    position === null || position.owner.holdsEveryArm || position.childAt(index) !== null;
  if (position !== null && !position.owner.holdsEveryArm) {
    const arms = [node.compact, node.medium, node.expanded];
    const held = [0, 1, 2].filter((index) => arms[index] && holds(index));
    if (held.length === 1) {
      const shown = held[0];
      const lowered = place(arms[shown]!, `${path}/${shown}`);
      if (lowered) {
        const box = element('div', { display: 'contents' });
        box.key = `arm${shown}`;
        box.children.push(lowered);
        wrapper.children.push(box);
      }
      return wrapper;
    }
  }
  const addVariant = (variant: VisualNodeValue, gate: string, index: number) => {
    // A position that holds its arms one at a time is lowered above; one that still holds more (a render
    // that rebuilt only what was marked, right after the document stopped holding every arm) draws the
    // ones it holds, gated, until the page renders whole.
    if (!holds(index)) return;
    // Every declared arm is MOUNTED and only one is shown, so what an arm subscribes to has to know
    // which gate it sits behind — Photon lays out the one arm, and nothing in the others exists.
    const outer = walkState.enclosingGates;
    walkState.enclosingGates = [...outer, gate];
    let lowered: HtmlNode | null;
    try {
      lowered = place(variant, `${path}/${index}`);
    } finally {
      walkState.enclosingGates = outer;
    }
    if (!lowered) return;
    ensureAdaptiveGate(gate);
    wrapper.children.push({
      tag: 'div',
      key: `arm${index}`,
      attributes: { class: gate },
      events: {},
      children: [lowered],
    });
  };
  // Ranges chain off the DECLARED variants and this node's thresholds (C# twin) — a design that
  // switches at 1024 gets 1024 gates, not the spec's 600/840.
  addVariant(node.compact, gateCompactUntil(node.medium ? mediumFrom : expandedFrom), 0);
  if (node.medium)
    addVariant(node.medium, gateMediumFrom(mediumFrom, node.expanded ? expandedFrom : 0), 1);
  if (node.expanded) addVariant(node.expanded, gateExpandedFrom(expandedFrom), 2);
  return wrapper;
}

/**
 * What a grid's weights are divided by, so that the least of them is written as `1fr` at least (C# twin: WeightUnit): CSS
 * counts weights that add up to less than 1 as 1, and once a track is held at its minimum the ones left can, so a part of
 * the width went to no column, where Photon shares it all (#2722).
 */
function weightUnit(tracks: GridNode['columns']): number {
  return tracks.reduce((unit, t) => (t.kind === 'fill' && t.value > 0 ? Math.min(unit, Math.fround(t.value)) : unit), 1);
}

/** Spec S4 mirror: CSS Grid — identical track/gap/span strings to the C# LowerGrid. */
export function lowerGrid(grid: GridNode, context: LoweringContext, path: string): HtmlNode {
  const unit = weightUnit(grid.columns);
  const tracks = grid.columns
    .map((t) =>
      t.repeats
        ? `repeat(auto-fill, minmax(min(${px(t.min ?? 0)}, 100%), ${num(t.value)}fr))` // C# twin: shrinks in a narrow grid
        : t.kind === 'fixed'
          ? px(t.value)
          : t.kind === 'fill'
            ? `minmax(${t.min ? px(t.min) : 0}, ${num(Math.fround(Math.fround(t.value) / unit))}fr)` // C# twin: a bare fr widens for a wide child, Photon holds the share (#2554)
            : 'auto',
    )
    .join(' ');
  const rowGap = grid.rowGap ?? grid.gap;
  const result = element('div', {
    'box-sizing': 'border-box',
    display: 'grid',
    'grid-template-columns': tracks,
    gap:
      rowGap !== grid.gap
        ? `${px(rowGap)} ${px(grid.gap)}`
        : grid.gap > 0
          ? px(grid.gap)
          : undefined,
    width: sizeValue(grid.width),
    height: sizeValue(grid.height, true),
    'flex-shrink': rigid(grid.width, grid.height),
    ...paddingEntries(grid.padding),
  });
  const item = (child: VisualNodeValue, childPath: string) =>
    lowerGridItem(child, context, childPath);
  for (let i = 0; i < grid.children.length; i++) {
    const lowered = placeChild(grid.children[i], path + '/' + i, context, item);
    if (lowered) result.children.push(lowered);
  }
  return result;
}

/** One cell of a grid (the C# `LowerGridItem` twin): the child, spanning the columns it asks for. */
function lowerGridItem(
  child: VisualNodeValue,
  context: LoweringContext,
  path: string,
): HtmlNode | null {
  const lowered = lowerNode(child, context, null, path);
  if (!lowered) return null;
  const span = child.gridSpan;
  if (span && span > 1) mergeAtomicDeclaration(lowered, 'grid-column', `span ${span}`);
  return lowered;
}

export function lowerSpacer(spacer: SpacerNode, horizontalAxis: boolean | null): HtmlNode | null {
  if (horizontalAxis === null) return null; // layout-only outside a flex container

  const style: StyleEntries =
    spacer.flex > 0
      ? {
          flex: `${spacer.flex} 1 0%`,
          transition: spacer.animateChanges
            ? 'flex-grow var(--eq-motion-base) var(--eq-curve-standard)'
            : undefined,
        }
      : horizontalAxis
        ? { width: px(spacer.fixedLength), 'flex-shrink': '0' }
        : { height: px(spacer.fixedLength), 'flex-shrink': '0' };

  const node = element('div', style);
  node.attributes['aria-hidden'] = 'true';
  return node;
}

/** One strategy for both kinds of flex node: a row and a column differ only in the node's own `nodeKind`. */
export const flexStrategy: LoweringStrategy<'row' | 'column'> = {
  stands: true,
  lower: (node, context, _horizontalAxis, path) => lowerFlex(node, context, path),
};

/**
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerBox`.
 */
export const boxStrategy: LoweringStrategy<'box'> = { stands: true, lower: (node, context, _horizontalAxis, path) => lowerBox(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerStack`.
 */
export const stackStrategy: LoweringStrategy<'stack'> = { stands: true, lower: (node, context, _horizontalAxis, path) => lowerStack(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerGrid`.
 */
export const gridStrategy: LoweringStrategy<'grid'> = { stands: true, lower: (node, context, _horizontalAxis, path) => lowerGrid(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerAdaptive`.
 */
export const adaptiveStrategy: LoweringStrategy<'adaptive'> = {
  // A container placing it waits for it with a rule, and it is placed like one written in the container; a
  // parent with no rule of its own for a direct child has it lowered as asked, on the same axis (a flex, a grid
  // and a stack place their children themselves).
  lower: (node, context, horizontalAxis, path) => {
    const rule = walkState.placing;
    if (rule) {
      walkState.placing = null;
      return lowerAdaptive(node, path, (arm, armPath) => placeChild(arm, armPath, context, rule), context);
    }
    return lowerAdaptive(node, path, (arm, armPath) => lowerNode(arm, context, horizontalAxis, armPath), context);
  },
};

/**
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerPinned`.
 */
export const pinnedStrategy: LoweringStrategy<'pinned'> = { lower: (node, context, _horizontalAxis, path) => lowerPinned(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerSafeArea`.
 */
export const safeAreaStrategy: LoweringStrategy<'safeArea'> = { lower: (node, context, _horizontalAxis, path) => lowerSafeArea(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerAnchored`.
 */
export const anchoredStrategy: LoweringStrategy<'anchored'> = {
  lower: (node, context, _horizontalAxis, path) => lowerAnchored(node, context, path),
  // A combobox: the trigger a listbox hangs from, whose element took the role when the node was lowered (C# twin,
  // #2061). A text entry at the anchor is named through the entry, and is a control already.
  settle: (node, lowered, mark) => {
    const combobox = node.panelRole === 'listbox' && node.anchor.nodeKind === 'pressable' ? comboboxOf(lowered) : null;
    if (combobox) controlLowered(mark, combobox, !!(node.anchor as PressableNode).label);
    else otherLowered(mark, node.nodeKind, walkState.controlDepth > 0);
  },
};

/**
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerScrollView`.
 */
export const scrollViewStrategy: LoweringStrategy<'scrollView'> = { lower: (node, context, horizontalAxis, path) => lowerScrollView(node, context, horizontalAxis, path) };

/**
 * Outside a Stack there is no anchor frame — degrade to the child (parity with the realizers).
 * C# twin: `WebLoweringVisitor.cs`, `Visit(Positioned)`.
 */
export const positionedStrategy: LoweringStrategy<'positioned'> = { stands: true, lower: (node, context, horizontalAxis, path) => lowerNode(node.child, context, horizontalAxis, path + '/0') };

/**
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerFlexible`.
 */
export const flexibleStrategy: LoweringStrategy<'flexible'> = { stands: true, lower: (node, context, horizontalAxis, path) => lowerFlexible(node, context, horizontalAxis, path) };

/**
 * C# twin: `WebLoweringVisitor.Containers.cs`, `LowerSpacer`.
 */
export const spacerStrategy: LoweringStrategy<'spacer'> = { stands: true, lower: (node, _context, horizontalAxis) => lowerSpacer(node, horizontalAxis) };

/**
 * Outside a custom layout an id says nothing, and the node is its child's.
 * C# twin: `WebLoweringVisitor.cs`, `Visit(LayoutId)`.
 */
export const layoutIdStrategy: LoweringStrategy<'layoutId'> = { stands: true, lower: (node, context, horizontalAxis, path) => lowerNode(node.child, context, horizontalAxis, path + '/0') };
