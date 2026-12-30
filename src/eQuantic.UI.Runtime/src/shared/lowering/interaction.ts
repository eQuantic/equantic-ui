/**
 * The lowering of what a node does when it is pointed at, pressed, dragged, keyed or heard (C# twin:
 * `WebLoweringVisitor.Interaction.cs`).
 */

import { assertNever } from '../../utils/assert-never';
import type { EventHandler, HtmlNode } from '../../core/types';
import { num } from '../css-values';
import { exception } from '../../utils/exceptions';
import { installDraggableController } from '../../dom/draggable';
import { dropHandlers, installDropGuard } from '../../dom/file-drop';
import { installContextController } from '../../dom/context-request';
import { installDisabledPress } from '../../dom/disabled-press';
import { installDragDismissController } from '../../dom/drag-dismiss';
import type { LinearOpacityGradient, RadialOpacityGradient } from '../vocabulary';
import { declareInView } from '../in-view';
import { controlLowered, otherLowered } from '../naming-parts';
import type { ContextRequest } from '../value-types';
import { controlClasses, atomicDeclaration, mergeAtomicDeclaration, replaceAtomicDeclaration } from '../style-atomizer';
import type { AdjustableNode, ContextTargetNode, ControlNode, DragDismissNode, DraggableNode, DropTargetNode, GroupNode, HoverableNode, InFlowNode, InViewNode, LinkNode, LiveRegionNode, LoopMotionNode, NavigableMoveValue, NavigableNode, OpacityMaskNode, PresenceNode, PressableNode, ProgressNode, ShortcutNode, SimulatedNode, VisualNodeValue } from '../nodes';
import type { TextDirectionValue } from '../enums.generated';
import { readsRightToLeft } from '../../dom/reading-direction';
import { installPressKeys } from '../../dom/press-keys';
import { declareShortcut, shortcutMark } from '../../dom/shortcuts';
import { Motion } from '../design-system.generated';
import { motionTime } from '../css-values';
import { writtenDestination } from '../../utils/link-scheme';
import { positionOf } from '../node-states';
import { reachedInto, sharesWhatItHolds, writeByRule, writesBelow, writesInto } from '../lowered-records';
import type { LoweringContext, LoweringStrategy } from './registry';
import { PRESSABLE_AROUND, PRESSABLE_RESET, SIMULATED_FOCUSED, atomicAttrs, chordId, controlAtRoot, element, gradientExtentName, gradientFraction, pct, prependClass, px, sizeValue, towardEnd } from './styles';
import { bezier } from '../css-values';
import { carryKey, liveInEnclosingArms, lowerNode, pathScope, walkState } from './walk';
import { containerSettle, semanticsHost } from './semantics';
import { asksForAll, capsAt, drawsNoBox, fills, fixedSize, takesTheWidthItIsGiven } from './containers';
import { keepTheKeyboard } from './focusables';

/** Spec §06 mirror: enter motion — NO wrapper; the mount-playing animation class rides the lowered
 * child's own root (identical DOM to the C# SSR realizer, so hydration adopts it untouched). */
export function lowerPresence(
  node: PresenceNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  const slide = node.enter === 'slideUp';
  prependClass(child, slide ? 'eq-presence-slideup' : 'eq-presence-fade');
  // The EXIT marker — the reconciler defers this element's removal while the reverse plays.
  child.attributes['data-eq-exit'] = slide ? 'slideup' : 'fade';
  return child;
}

/**
 * Whether the router warms a destination on hover: an app-internal path, rooted and not
 * protocol-relative (C# twin: `WebLoweringVisitor.WarmsOnHover`). `//cdn.example.com` starts with a
 * slash and is somebody else's server. One rule for a Link and a run that links.
 */
export function warmsOnHover(destination: string): boolean {
  return destination.startsWith('/') && !destination.startsWith('//');
}

/** Navigation mirror: a real <a href> (the SPA router intercepts internal clicks) with UA chrome
 * neutralized by the generated .eq-link — the child owns all visuals (the Pressable contract). */
export function lowerLink(node: LinkNode, context: LoweringContext, path: string): HtmlNode {
  // The active language rides the href (C# twin: RenderChannels.ResolveDestination). An author
  // writes `/pricing` once and the link is right in every language — including after a
  // client-side switch, which re-renders this node with a different active culture.
  // A destination whose scheme an href never carries is no href (C# twin, #1286).
  const destination = writtenDestination(node.destination);
  // The child's width contract, which the C# realizer has always passed through here and this
  // side never did — a Fill child inside a Link filled on the server and hugged in the browser.
  // No fixture caught it because none composed the two; agreement is only proof when something
  // actually compares.
  const linkFill = fills(node.child as VisualNodeValue);
  const linkCap = capsAt(node.child);
  const anchor: HtmlNode = {
    tag: 'a',
    attributes: destination === null ? { class: 'eq-link' } : { class: 'eq-link', href: destination },
    events: {},
    children: [],
  };
  const linkStyle = atomicAttrs({
    'pointer-events': 'auto',
    width: linkFill.width ? '100%' : undefined,
    'max-width': sizeValue(linkCap),
    height: linkFill.height ? '100%' : undefined,
  });
  if (linkStyle.class) anchor.attributes.class = `eq-link ${linkStyle.class}`;
  if (linkStyle.style) anchor.attributes.style = linkStyle.style;
  if (node.label) anchor.attributes['aria-label'] = node.label;
  // Read by the router when it decides where the new page starts (C# twin). On the anchor because
  // that is what the router's one delegated click listener meets.
  if (node.keepsPosition) anchor.attributes['data-eq-keep-position'] = '';
  // WARM ON HOVER (C# twin): app-internal destinations only — an absolute URL is somebody else's.
  if (destination !== null && warmsOnHover(destination)) anchor.attributes['data-prefetch'] = '';
  // The page you are ON (C# twin): only the current link says so.
  if (node.current === true) anchor.attributes['aria-current'] = 'page';
  // Beside the page (C# twin, #941): a new tab, cut from this one; the router leaves it to the browser.
  if (node.opensBeside === true) {
    anchor.attributes['target'] = '_blank';
    anchor.attributes['rel'] = 'noopener noreferrer';
  }
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) anchor.children.push(child);
  return anchor;
}

/**
 * C# twin: the gesture's RULES travel as data and one controller does the tracking. The rest offset
 * is a plain transform, so a row that is already open renders open before any script has run.
 */
export function lowerDraggable(
  node: DraggableNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;

  const horizontal = node.axis === 'horizontal';
  const rest = node.restOffset ?? 0;
  // The surface the gesture starts on declares itself a target — the C# twin, same reason as the
  // scroller: `none` inherits, and a surface that is not a target never sees the pointerdown. It
  // REPLACES what the child said: a box that paints nothing said `none`, and with both classes on it
  // the stylesheet's order decided whether a resize grip could be grabbed at all.
  replaceAtomicDeclaration(child, 'pointer-events', 'auto');
  child.attributes['data-eq-drag'] = horizontal ? 'x' : 'y';
  child.attributes['data-eq-drag-min'] = String(node.min ?? 0);
  child.attributes['data-eq-drag-max'] = String(node.max ?? 0);
  child.attributes['data-eq-drag-rest'] = String(rest);
  if (node.normalized) child.attributes['data-eq-drag-normalized'] = '1';
  if (node.follows === false) child.attributes['data-eq-drag-follows'] = '0';
  if (node.onMoved) child.attributes['data-eq-drag-moves'] = '1';

  // C# twin (#511): the offset rides the individual `translate` property, which CSS applies
  // TOGETHER with the box's `transform`, and the glide is declared at zero too and JOINED to the
  // box's own transition list. This wrote both inline, which beat every class: a client-rendered
  // open row never lifted under the pointer while the server's slid closed.
  if (node.follows !== false) {
    // A NORMALIZED rest is a fraction of the surface's own extent, which a percentage of its own box is.
    const offset = node.normalized ? `${num(rest * 100)}%` : px(rest);
    // Horizontal travel is toward the END (Draggable.Axis), so a horizontal rest is written through
    // --eq-inline and mirrors under rtl; the controller negates the finger's travel by the same
    // direction. A vertical rest is physical, as it always was (C# twin: TokenCss.TowardEnd).
    if (rest !== 0) mergeAtomicDeclaration(child, 'translate', horizontal ? towardEnd(offset) : `0 ${offset}`);
    const glide = `translate ${motionTime(Motion.baseMs)}`;
    const own = atomicDeclaration(child, 'transition');
    replaceAtomicDeclaration(child, 'transition', own ? `${own}, ${glide}` : glide);
  }

  if (node.onReleased) {
    const released = node.onReleased;
    child.events['eq-drag-released'] = ((ev: Event) => {
      released(Math.fround((ev as CustomEvent<number>).detail ?? 0));
    }) as EventHandler;
  }

  if (node.onMoved) {
    const moved = node.onMoved;
    child.events['eq-drag-moved'] = ((ev: Event) => {
      moved(Math.fround((ev as CustomEvent<number>).detail ?? 0));
    }) as EventHandler;
  }

  installDraggableController();
  return child;
}

/** Gestures v2 mirror: the drag marker + dismiss event ride the child's own root (no wrapper —
 * identical DOM to the C# SSR realizer). The pointer-capture controller installs lazily on the
 * first lowering: it drives the follow/glide and dispatches `eq-drag-dismiss` past the threshold,
 * which the reconciler-attached handler resolves into the component's onDismiss. */
export function lowerDragDismiss(
  node: DragDismissNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  // Same rule as Draggable: the surface the gesture starts on declares itself a target.
  replaceAtomicDeclaration(child, 'pointer-events', 'auto');
  child.attributes['data-eq-drag-dismiss'] = '96'; // DragDismiss.ThresholdDp — cross-pinned
  if (node.onDismiss) {
    child.events['eq-drag-dismiss'] = node.onDismiss as EventHandler;
  }
  installDragDismissController();
  return child;
}

/**
 * A subtree faded along a gradient (#1938, the C# `LowerOpacityMask` twin): ONE wrapper `div` carrying `mask-image`, the
 * child inside it, standing in for the child's layout with its 100% and its cap as a hoverable's host does. It
 * writes the mask's RESOLVED stops (`opacityGradientCss`).
 */
export function lowerOpacityMask(node: OpacityMaskNode, context: LoweringContext, path: string): HtmlNode {
  const child = lowerNode(node.child, context, null, path + '/0');
  const host = element('div', {
    ...inPlaceOf(node.child, child),
    'mask-image': opacityGradientCss(node.gradient as LinearOpacityGradient | RadialOpacityGradient),
  });
  if (child) host.children.push(child);
  return host;
}

/**
 * What a mask writes as the gradient `mask-image` takes (the C# `OpacityGradientCss` twin): its resolved stops as opacities of
 * black, a single stop written twice at 0% and 100%, every number through `num`, which writes what the server's
 * `TokenCss.Number` writes. The switch ends in an exhaustive check, so a kind added to the set stops compiling here
 * until it is written, as the C# visitor stops building.
 */
function opacityGradientCss(gradient: LinearOpacityGradient | RadialOpacityGradient): string {
  const resolved = gradient.resolved;
  const stop = (opacity: number, position: string): string => `rgb(0 0 0 / ${num(opacity)}) ${position}`;
  const stops =
    resolved.length === 1
      ? `${stop(resolved[0].opacity, '0%')}, ${stop(resolved[0].opacity, '100%')}`
      : resolved.map((s) => stop(s.opacity, gradientFraction(s.offset))).join(', ');
  switch (gradient.gradientKind) {
    case 'linear':
      return `linear-gradient(${num(gradient.angle)}deg, ${stops})`;
    case 'radial':
      return `radial-gradient(${gradientExtentName(gradient.extent)} at ${gradientFraction(gradient.center.x)} ${gradientFraction(gradient.center.y)}, ${stops})`;
    default:
      return assertNever(gradient, 'gradient kind');
  }
}

/**
 * The size of a `div` that stands in for its child (C# twin: `InPlaceOf`): what the wrapper draws over its own box, a
 * mask's gradient, a slide's percentage or the centre a scale grows from, covers the child's bounds and no more. The
 * 100% of a child that fills, with its cap, `fit-content` around one with a width of its own, and no width for one that
 * takes the width it is given, a text or a box that hugs, so a centred text stays centred under a fade. Read off what
 * the child lowered to, because a component says its size only once it has built.
 */
function inPlaceOf(child: VisualNodeValue, lowered: HtmlNode | null): Record<string, string | undefined> {
  const asked = lowered ? asksForAll(lowered) : undefined;
  const given = lowered !== null && !fixedSize(child).width && takesTheWidthItIsGiven(lowered);
  return {
    width: asked?.width ? '100%' : given ? undefined : 'fit-content',
    'max-width': asked?.cap,
    height: asked?.height ? '100%' : undefined,
  };
}

/** Spec §06 mirror (#713): the generated keyframes of the loop's effect animate the wrapper; the endpoints ride
 * custom properties at the style TAIL (the C# cross-pin), a percentage for a slide and a number for a scale and an
 * opacity, and the shorthand carries the rest (`loopAnimation`). C# twin: `WebLoweringVisitor.LowerLoopMotion`. */
export function lowerLoopMotion(node: LoopMotionNode, context: LoweringContext, path: string): HtmlNode {
  const slide = node.effect === 'slideX';
  const child = lowerNode(node.child, context, null, path + '/0');
  const wrapper = element('div', {
    ...inPlaceOf(node.child, child),
    animation: loopAnimation(node),
    '--eq-loop-from': slide ? pct(node.from) : num(node.from),
    '--eq-loop-to': slide ? pct(node.to) : num(node.to),
  });
  prependClass(wrapper, node.hideAtRest === true ? 'eq-loop eq-loop-rest-hidden' : 'eq-loop');
  if (child) wrapper.children.push(child);
  return wrapper;
}

/** A loop's `animation` shorthand (C# twin: `WebLoweringVisitor.LoopAnimation`): the effect's keyframes, the period,
 * the curve's own control points as `cubic-bezier()` (`linear` when none), the phase as a negative delay, and
 * `alternate` for `reverse`, which plays the way back on the same curve backwards, as `CurveSimulation` answers it. */
export function loopAnimation(node: LoopMotionNode): string {
  const keyframes = LOOP_KEYFRAMES[node.effect];
  if (keyframes === undefined) {
    throw exception('System.ArgumentOutOfRangeException', "A loop's effect has no keyframes. (Parameter 'motion')");
  }
  const timing = node.curve ? bezier(node.curve) : 'linear';
  const phase = node.phase ?? 0;
  // `num` rounds the product to a single once, which is the C# float product's own rounding.
  const delay = phase === 0 ? '' : ` ${num(-phase * node.durationMs)}ms`;
  const direction = node.repeat === 'reverse' ? ' alternate' : '';
  return `${keyframes} ${node.durationMs}ms ${timing}${delay} infinite${direction}`;
}

/** The generated keyframes of each loop effect (C#: `ThemeStylesheet`). */
const LOOP_KEYFRAMES: Readonly<Record<string, string>> = { slideX: 'eq-slide-x', scale: 'eq-scale', fade: 'eq-fade' };

/**
 * C# twin (#622): the hit slop lies UNDER a control's content, and the stylesheet lifts the content
 * above it by positioning the pressable's child. A child that draws no box (`display: contents`: an
 * InView, an Adaptive's arms, a light and dark Image) cannot be positioned, so the lift goes THROUGH
 * any chain of them to the first descendants that draw a box, which carry `eq-lift`.
 */
function liftThroughBoxlessWrappers(child: HtmlNode): void {
  if (!drawsNoBox(child)) return;
  writesInto(child);
  for (const inner of child.children) {
    if (drawsNoBox(inner)) liftThroughBoxlessWrappers(inner);
    else prependClass(inner, 'eq-lift');
  }
}

/**
 * C# twin: `EnterControl`. Enters a control, a pressable or a `Control`, and answers what puts the walk back.
 * A disabled control shows no state, pictured or real (#508, #2602), up to an enabled control nested in it, and
 * a control nested in another is masked under a picture of the outer one (#616).
 */
function enterControl(disabled: boolean, severalNodes: boolean): () => void {
  const { simulatedState, inDisabledControl, inControl, inEnabledControl, inControlNode, controlDepth } = walkState;
  if (disabled || inControl) walkState.simulatedState = 0;
  walkState.inDisabledControl = disabled;
  walkState.inControl = true;
  walkState.inEnabledControl = !disabled;
  walkState.inControlNode = severalNodes;
  if (severalNodes) walkState.controlDepth++;
  return () => {
    Object.assign(walkState, { simulatedState, inDisabledControl, inControl, inEnabledControl, inControlNode, controlDepth });
  };
}

/**
 * C# twin: `LowerControl`. One control of several nodes (#2602): a host that draws no box, carrying the class its
 * boxes' rules select. A disabled one writes the same host with the class that only stops the control around it.
 */
export function lowerControl(
  node: ControlNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode {
  const disabled = node.disabled === true;
  const leave = enterControl(disabled, true);
  const depth = walkState.controlDepth;
  let child: HtmlNode | null;
  try {
    child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  } finally {
    leave();
  }
  const host = element('div', { display: 'contents' }, child ? [child] : []);
  prependClass(host, controlClasses(disabled, depth, node.populated));
  if (!disabled) host.events['mousedown'] = focusItsEntry as EventHandler;
  return host;
}

/** A control, enabled or not: what a press or an entry belongs to is the nearest one around it. */
const A_CONTROL = '.eq-control, .eq-control-disabled';

/** The elements that answer a press themselves. */
const TAKES_A_PRESS = 'input, textarea, select, button, a[href], label, [contenteditable], [tabindex], [role="button"]';

/** The entries of text, which a press around them focuses. */
const AN_ENTRY = 'textarea, input:not([type="checkbox"], [type="radio"], [type="range"], [type="file"], [type="hidden"])';

/**
 * A press on a part of a control that nothing in it takes is its one entry's (C# twin: `PhotonHost`, #815), so the whole
 * container of a field is the field, as in Compose's decoration box and Material Web's text field. A control that holds
 * two entries names neither, and a control nested in this one answers for its own. An open panel cancels the press on its
 * own room before it comes here.
 */
function focusItsEntry(event: Event): void {
  const press = event as MouseEvent;
  const host = press.currentTarget as HTMLElement;
  const at = press.target as Element;
  if (press.button !== 0 || press.defaultPrevented || at.closest(A_CONTROL) !== host) return;
  const taker = at.closest(TAKES_A_PRESS);
  if (taker && host.contains(taker)) return;
  const entries = [...host.querySelectorAll<HTMLInputElement>(AN_ENTRY)].filter(
    entry => entry.closest(A_CONTROL) === host,
  );
  const [entry] = entries;
  if (entries.length !== 1 || entry.disabled) return;
  // The browser would give the focus back to the page on this press.
  press.preventDefault();
  if (document.activeElement === entry) return;
  entry.focus();
  // The caret goes to the side of the text the press is on; a kind with no selection keeps the browser's.
  if (entry.selectionStart === null) return;
  const drawn = entry.getBoundingClientRect();
  const before =
    getComputedStyle(entry).direction === 'rtl' ? press.clientX > drawn.right : press.clientX < drawn.left;
  const caret = before ? 0 : entry.value.length;
  entry.setSelectionRange(caret, caret);
}

/** Whether an element is a control as wide as what it holds, through what draws no box: a button, or a press that already
 * hugs one. A button that asks for the whole width is not one: a press that hugged it would leave it no width to ask for.
 * Each arm of an adaptive node has to be (C# twin: `IsControl`). */
function isControl(node: HtmlNode): boolean {
  if (node.tag === 'button') return atomicDeclaration(node, 'width') !== '100%';
  if ((node.attributes['class'] ?? '').split(' ').includes(PRESSABLE_AROUND)) return true;
  return drawsNoBox(node) && node.children.length > 0 && node.children.every(isControl);
}

export function lowerPressable(
  pressable: PressableNode,
  context: LoweringContext,
  path: string,
): HtmlNode {
  const disabled = pressable.disabled === true;
  const fill = fills(pressable.child);
  const cap = capsAt(pressable.child);
  const leave = enterControl(disabled, false);
  // What THIS control is pictured as: its ring below reads it (C# `pictured`).
  const pictured = walkState.simulatedState;
  let child: HtmlNode | null;
  try {
    child = lowerNode(pressable.child, context, null, path + '/0');
  } finally {
    leave();
  }

  // HTML forbids a button inside a button (and an anchor inside an anchor): the parser closes the
  // outer one and hands back an empty shell. A Pressable AROUND a control — a Menu making its
  // trigger open the panel — is ordinary composition, so the OUTER one yields: it keeps the press,
  // the child keeps being the real control, and the markup stays legal. The C# realizer decides
  // this the same way, from the same lowered subtree, or hydration disagrees about the whole thing.
  const wrapping = child != null && wrapsAnInteractive(child);
  // A pressable whose content IS one control, a Menu around the icon button that opens it, is that control (C# twin,
  // #2319): the control keeps its role and its place in the Tab order and takes the pressable's name and state, and the
  // pressable keeps the press, which the control's own click reaches as it bubbles. A span that is a button holding a
  // button is two controls nested, which axe calls nested-interactive and a reader meets as two stops for one thing. One
  // that may not take the keyboard lends itself too: the control answers for the keyboard (#2646).
  const lends = wrapping && (pressable.role ?? 'button') === 'button' && !disabled;
  let lent = lends && child ? controlAtRoot(child) : null;
  if (lent && child && lent !== child) {
    writesInto(child);
    lent = controlAtRoot(child);
  }
  // A tree item is a div (#1529): ARIA in HTML refuses role="treeitem" on a button, and its keyboard
  // is the tree's (the C# twin decides the same).
  const treeItem = pressable.role === 'treeItem';
  const node = element(treeItem ? 'div' : wrapping ? 'span' : 'button', {
    // A Fill child needs the 100% chain to pass through the button (scrim et al.).
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    height: fill.height ? '100%' : undefined,
  });
  // The user agent's button neutralized by the class every pressable carries, whose rule the theme's
  // stylesheet states once (C# ThemeStylesheet, #2283): padding, background, border, font, colour (#614),
  // alignment and pointer-events, the same on every control.
  // A press around a control and nothing else hugs it, as a button hugs what it holds (#2763).
  const around = wrapping && !treeItem && child != null && isControl(child);
  prependClass(node, around ? `${PRESSABLE_RESET} ${PRESSABLE_AROUND}` : PRESSABLE_RESET);

  if (wrapping && !lent) {
    node.attributes['role'] = 'button';
    if (!disabled) node.attributes['tabindex'] = '0';
    // The browser presses a `<button>` at Enter and Space, and no span.
    installPressKeys();
  }
  // What a reader hears of the control: on the control the pressable lent itself to, or on the pressable.
  const said = lent ?? node;
  if (pressable.label) said.attributes['aria-label'] = pressable.label;
  // Disclosure stated, not merely painted — the C# realizer emits the same attribute.
  // A radio and an option have no such state in ARIA.
  const role = lent ? lent.attributes['role'] : pressable.role;
  if (pressable.expanded !== undefined && pressable.expanded !== null && role !== 'radio' && role !== 'option')
    said.attributes['aria-expanded'] = pressable.expanded ? 'true' : 'false';
  // Selection stated, not merely painted — a fill colour says nothing to a screen reader.
  if (pressable.role === 'radio') {
    // One choice of an exclusive set: the wrapping Adjustable is the one Tab stop, so the item
    // leaves the tab order (roving) and states its selection as checked-ness, not pressed-ness.
    node.attributes['role'] = 'radio';
    node.attributes['aria-checked'] = pressable.selected === true ? 'true' : 'false';
    node.attributes['tabindex'] = '-1';
  } else if (pressable.role === 'tab') {
    // One tab of a tablist — the radio's twin (roving), but PICKED, not checked: aria-selected.
    node.attributes['role'] = 'tab';
    node.attributes['aria-selected'] = pressable.selected === true ? 'true' : 'false';
    node.attributes['tabindex'] = '-1';
  } else if (pressable.role === 'menuItem') {
    // Panel item rows: out of the Tab order — the keyboard lives on the trigger, and the
    // highlight travels as aria-activedescendant (see lowerAnchored).
    node.attributes['role'] = 'menuitem';
    node.attributes['tabindex'] = '-1';
  } else if (pressable.role === 'option') {
    node.attributes['role'] = 'option';
    node.attributes['aria-selected'] = pressable.selected === true ? 'true' : 'false';
    node.attributes['tabindex'] = '-1';
  } else if (pressable.role === 'gridCell') {
    // One cell of a 2-D composite: PICKED like a tab, and out of the Tab order because the
    // enclosing Navigable is the composite's one stop — 42 days are not 42 tab presses.
    node.attributes['role'] = 'gridcell';
    node.attributes['aria-selected'] = pressable.selected === true ? 'true' : 'false';
    node.attributes['tabindex'] = '-1';
  } else if (treeItem) {
    // One item of a tree: picked when it says so, out of the Tab order (the tree is the one stop), and
    // PLACED, because the tree's rows are a flat list a reader cannot infer a depth from.
    node.attributes['role'] = 'treeitem';
    if (pressable.selected !== undefined && pressable.selected !== null)
      node.attributes['aria-selected'] = pressable.selected ? 'true' : 'false';
    node.attributes['tabindex'] = '-1';
    // A press keeps the keyboard on the TREE: the host is the one stop and the element
    // aria-activedescendant is read from, so the item's own focus is cancelled and the tree takes it.
    node.events['mousedown'] = ((event: MouseEvent) => {
      // A press inside a field the item holds (its rename field) is the field's: the caret goes where it
      // pressed, and the field keeps the keyboard.
      if (typedIntoAField(event)) return;
      event.preventDefault();
      const host = (event.currentTarget as HTMLElement | null)?.closest('[role="tree"]');
      // Without scrolling: the host is the whole tree, whose top may be far above the row pressed.
      if (host instanceof HTMLElement) host.focus({ preventScroll: true });
    }) as unknown as EventHandler;
    const place = pressable.treePlace;
    if (place) {
      node.attributes['aria-level'] = String(place.level);
      node.attributes['aria-posinset'] = String(place.positionInSet);
      node.attributes['aria-setsize'] = String(place.sizeOfSet);
    }
  } else if (pressable.role === 'checkbox' || pressable.role === 'switch') {
    // A check states its state as an ATTRIBUTE, never in the name; it keeps its own Tab stop.
    // "mixed" exists for checkboxes and nothing else — the C# realizer enforces the same rule.
    node.attributes['role'] = pressable.role;
    node.attributes['aria-checked'] =
      pressable.mixed && pressable.role === 'checkbox'
        ? 'mixed'
        : pressable.selected === true
          ? 'true'
          : 'false';
  } else if (pressable.role === 'destination') {
    // Where you ARE, which pressed/selected/checked cannot say. Keeps its Tab stop (a nav is a
    // list of links), and only the current one carries the attribute — every destination
    // announcing "not current" is worse than silence.
    if (pressable.selected === true) node.attributes['aria-current'] = 'page';
  } else if (pressable.selected !== undefined && pressable.selected !== null && (said.attributes['role'] ?? 'button') === 'button') {
    // A button's word and no other role's: a checkbox the pressable lent itself to says what it is in aria-checked (#2803).
    said.attributes['aria-pressed'] = pressable.selected ? 'true' : 'false';
  }
  // A browser sends no mousedown from a disabled button, to it or to anything around it, and takes the keyboard from
  // whatever has it all the same. So one that may not take the keyboard says it is disabled, as what is no button
  // does, and its press is still cancelled (C# twin, #1122). Its click, which a browser would send, is stopped.
  const saysDisabled = wrapping || treeItem || pressable.canRequestFocus === false;
  if (disabled) node.attributes[saysDisabled ? 'aria-disabled' : 'disabled'] = saysDisabled ? 'true' : '';
  if (disabled && saysDisabled && node.tag === 'button') installDisabledPress();
  if (!disabled && pressable.onPressed) node.events['click'] = pressable.onPressed as EventHandler;
  // A pressable that may not take the keyboard (Flutter's canRequestFocus): out of the Tab order, as
  // the C# realizer writes it, and its press cancelled before the browser moves the focus to it, so
  // the code a person is typing into keeps the keyboard while they point. The click still comes. One that lent itself to
  // its control has no place in that order to leave, and a press on that control is the control's (#2646). Any other, a
  // menu's item, keeps every press inside it from moving the keyboard: its panel closes with what took it (#1812).
  if (pressable.canRequestFocus === false) {
    if (!lent) node.attributes['tabindex'] = '-1';
    node.events['mousedown'] = (lent ? keepTheKeyboard : (event: MouseEvent) => event.preventDefault()) as unknown as EventHandler;
  }

  // Interaction states (spec §01): mechanics live in the generated stylesheet — every enabled
  // pressable carries the class (:focus-visible double ring is an a11y DEFAULT). A pressed FILL is
  // no mechanic of the control's: it is the Pressed diff of the box it fills, an atomic rule in the
  // pressed family like every other member of that diff (#616, the C# twin).
  if (!disabled) {
    // eq-focused carries the ring :focus-visible draws (see the generated stylesheet), so a simulated
    // focus cannot drift from a real one. A simulated PRESS needs no marker: its boxes lay their
    // Pressed diff inline. A pressable that lent itself to its control is no stop of the keyboard's, so the
    // picture rings the control, where a real focus lands (#2493, the C# twin).
    const focused = (pictured & SIMULATED_FOCUSED) !== 0;
    prependClass(node, 'eq-pressable' + (focused && !lent ? ' eq-focused' : ''));
    if (focused && lent) prependClass(lent, 'eq-focused');
    if (child) liftThroughBoxlessWrappers(child);
  }

  if (child) node.children.push(child);
  return node;
}

/** Whether a lowered subtree already carries an interactive ELEMENT — see {@link lowerPressable}. */
function wrapsAnInteractive(node: HtmlNode): boolean {
  if (FOCUSABLE_TAGS.has(node.tag)) return true;
  // A control that is not a button element and says it is one (C# twin): an input shape of a
  // drawing (#674), or a pressable that already yielded.
  if (node.attributes?.['role'] === 'button') return true;
  return (node.children ?? []).some(wrapsAnInteractive);
}

/**
 * Spec S8 (the C# LowerShortcut twin): the child lowers UNCHANGED and carries the binding marker;
 * the live registration is what makes the chord fire. Mounting is the subscription — the pass's
 * declarations replace the previous set when it commits, so an unmounted subtree stops matching.
 */
export function lowerShortcut(
  node: ShortcutNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  // Its place in the list is taken before the child lowers: a binding is listed before the ones
  // inside it, as Photon emits them, so the inner of two nested chords answers first.
  const mark = shortcutMark();
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;
  // A chord that is not enabled stays in the tree and binds nothing, marker included (the C# twin's).
  if (node.enabled === false) return child;
  const chord = chordId(node.chord);
  // C# twin: nested shortcuts share one child root, so the marker LISTS them.
  // The marker joins what the child already carries: the child is not lowered alone.
  reachedInto(child);
  const existing = child.attributes['data-eq-shortcut'];
  child.attributes['data-eq-shortcut'] = existing ? `${existing} ${chord}` : chord;
  if (node.onPressed) {
    const arms = liveInEnclosingArms();
    let live = arms;
    if (node.focusScoped) {
      // The chord is the subtree's own: it answers while the keyboard is inside it. Nested
      // shortcuts share one child root, so the first stamps the scope, its position's id, and the
      // rest read it. Only the client stamps it, as it does a scroll view's observer: hydration adds
      // an attribute.
      const scope = child.attributes[FOCUS_SCOPE] ?? String(positionOf(context.frame, node).id);
      child.attributes[FOCUS_SCOPE] = scope;
      live = () => focusWithin(scope) && (arms === undefined || arms());
    }
    declareShortcut({ chord, handler: node.onPressed, live, convention: node.convention }, mark);
  }
  return child;
}

/** The attribute a focus-scoped shortcut's subtree carries, whose value names the scope. */
const FOCUS_SCOPE = 'data-eq-focus-scope';

/** Whether the keyboard focus is inside the element stamped with this scope: the focused element's
 * parents are walked for the scope's id, never a path compared by its prefix. C# twin:
 * PhotonHost.FocusIsWithin. */
function focusWithin(scope: string): boolean {
  if (typeof document === 'undefined') return false;
  for (let at = document.activeElement; at; at = at.parentElement)
    if (at.getAttribute(FOCUS_SCOPE) === scope) return true;
  return false;
}

/**
 * PROGRESS semantics (C# twin: LowerProgress). One host carrying role="progressbar", its name and
 * how far along it is. No tabindex and no handler — nothing here is operable, which is the whole
 * difference from lowerAdjustable below.
 *
 * An INDETERMINATE bar keeps the role and omits aria-valuenow: ARIA's own rule, and the INVERSE of
 * the slider's, where a missing value means the node is not a slider and the role is withheld.
 * Two rules that look alike and are not, so they are written out rather than shared.
 */
export function lowerProgress(node: ProgressNode, context: LoweringContext, path: string): HtmlNode {
  const host = semanticsHost(node.child, { role: 'progressbar' }, node.label, false);
  const value = node.value;
  if (value) {
    host.attributes['aria-valuenow'] = num(value.now);
    host.attributes['aria-valuemin'] = num(value.min);
    host.attributes['aria-valuemax'] = num(value.max);
  }
  // OUTSIDE the gate (C# twin: LowerProgress). An INDETERMINATE bar has no aria-valuenow and may
  // still have words — the case where they matter most, since there is no number to fall back on.
  if (node.valueText) host.attributes['aria-valuetext'] = node.valueText;
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * LIVE REGION semantics (C# twin: LowerLiveRegion) — one host the platform WATCHES, so a change
 * inside it is announced wherever the user is and focus never moves.
 *
 * `role` and `aria-live` are set TOGETHER and neither is redundant: the role is what a reader
 * reports the region as, the live value is what makes it watched. `role="alert"` does imply
 * assertive in the spec, but implementations have historically disagreed about whether an alert
 * added to the DOM after load is announced at all, so this states both rather than relying on it.
 */
export function lowerLiveRegion(node: LiveRegionNode, context: LoweringContext, path: string): HtmlNode {
  const assertive = node.urgency === 'assertive';
  // The region is announced as a WHOLE when any part of it changes (aria-atomic). Without this a reader
  // reads only the changed node, so a banner whose title and body both change is announced as a fragment.
  const host = semanticsHost(
    node.child,
    { role: assertive ? 'alert' : 'status', 'aria-live': assertive ? 'assertive' : 'polite', 'aria-atomic': 'true' },
    node.label,
    false,
  );
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * A LABELLED GROUP (C# twin: LowerGroup) — one `role="group"` host a reader names by its
 * `aria-label` and then walks into. No label, no `aria-label` (the lowerLiveRegion rule). The
 * host takes the child's fill and cap, as every role-bearing wrapper's does.
 */
export function lowerGroup(node: GroupNode, context: LoweringContext, path: string): HtmlNode {
  const host = semanticsHost(node.child, { role: 'group' }, node.label, false);
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * ADJUSTMENT semantics (C# twin: the Photon host's arrow dispatch): one focusable wrapper for the
 * whole control, arrows nudge, and the inner press targets stay pointer-only — the wrapper is the
 * Tab stop, so the browser's own focus order matches the native one.
 */
export function lowerAdjustable(node: AdjustableNode, context: LoweringContext, path: string): HtmlNode {
  const role = node.role ?? 'slider';
  // ARIA pairs the role with the value, so BOTH halves are derived here rather than copied (C# twin:
  // WebLoweringVisitor's AriaRole). The value is a SLIDER's or a SEPARATOR's and no other role's, and
  // one with no value is neither: both REQUIRE aria-valuenow, so it announces `group` — a focusable
  // container the arrows adjust, with no position of its own. Deriving it here is what makes the
  // rule unoutrunnable, since the component library is not the only way an adjustable node is built.
  const valued = role === 'slider' || role === 'separator';
  const value = valued ? node.value : undefined;
  const host = semanticsHost(
    node.child,
    { role: valued && !value ? 'group' : role, tabindex: '0' },
    node.label,
    true,
  );
  // The orientation a reader hears (C# twin: AriaOrientation), only on a host that IS a slider or a
  // separator. A separator is the line between two things, across the axis it moves on, and ARIA's
  // default for it is horizontal, so it is always written; a horizontal slider writes nothing.
  const vertical = node.axis === 'vertical';
  if (value && role === 'separator') host.attributes['aria-orientation'] = vertical ? 'horizontal' : 'vertical';
  else if (value && vertical) host.attributes['aria-orientation'] = 'vertical';
  // The VALUE, for a role that has one (C# twin: LowerAdjustable). role="slider" REQUIRES
  // aria-valuenow, so the host emitted invalid ARIA until this existed — a name and no number. The
  // bounds go with it or the number is read against ARIA's own 0-100 default, which no slider here
  // uses; aria-valuetext REPLACES the number for a reader, so it is emitted only when given.
  if (value) {
    host.attributes['aria-valuenow'] = num(value.now);
    host.attributes['aria-valuemin'] = num(value.min);
    host.attributes['aria-valuemax'] = num(value.max);
    // INSIDE the gate, unlike the Progress arm (C# twin: LowerAdjustable). An Adjustable with no
    // value is a tablist or a radiogroup, and words there would describe a value the host never
    // claims to have.
    if (node.valueText) host.attributes['aria-valuetext'] = node.valueText;
  }
  if (node.onAdjust) {
    const adjust = node.onAdjust;
    // A slider's or a separator's vertical axis is VALUE (up increases); a radiogroup's or tablist's is
    // READING ORDER (down is next) — WAI-ARIA's own split, one mapping per role family.
    const downIsNext = !valued;
    host.events['keydown'] = ((event: KeyboardEvent) => {
      // The horizontal arrows are next and previous in the direction the element reads in, read from the
      // nearest [dir] at the key (C# twin: the direction the visitor lowered under). ArrowUp and ArrowDown
      // do not depend on it.
      const reversed = readsRightToLeft(event.currentTarget as Element | null);
      const direction =
        event.key === 'ArrowRight'
          ? reversed
            ? -1
            : 1
          : event.key === 'ArrowLeft'
            ? reversed
              ? 1
              : -1
            : event.key === 'ArrowUp'
              ? downIsNext
                ? -1
                : 1
              : event.key === 'ArrowDown'
                ? downIsNext
                  ? 1
                  : -1
                : 0;
      if (direction === 0) return;
      event.preventDefault(); // an arrow that also scrolls the page is two answers to one key
      adjust(direction);
    }) as unknown as EventHandler;
  }
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/** The id a cell answers to for aria-activedescendant — the C# twin builds the same string. */
function navigableCellId(scope: string, row: number, item: number): string {
  return `eq-cell-${scope}-${row}-${item}`;
}

/**
 * A KEY, as the MOVE it means (C# twin: NavigableMove). The design system's C15 keyboard: arrows
 * walk a day, PgUp/PgDn a month, +Shift a year, Home/End the week's bounds. Returns null for a key
 * this composite does not claim — which must then reach the page untouched, or an inline grid
 * would eat the browser's own Home/End.
 */
function navigableMove(event: KeyboardEvent, direction: TextDirectionValue): NavigableMoveValue | null {
  const rightToLeft = direction === 'rightToLeft';
  switch (event.key) {
    // The horizontal arrows are the next and the previous item ALONG THE READING, so what each means
    // depends on the direction; every other key means the same in both (C# twin: NavigableKeys.Move).
    case 'ArrowLeft':
      return rightToLeft ? 'nextItem' : 'previousItem';
    case 'ArrowRight':
      return rightToLeft ? 'previousItem' : 'nextItem';
    case 'ArrowUp':
      return 'previousRow';
    case 'ArrowDown':
      return 'nextRow';
    case 'PageUp':
      return event.shiftKey ? 'previousSection' : 'previousPage';
    case 'PageDown':
      return event.shiftKey ? 'nextSection' : 'nextPage';
    case 'Home':
      return 'rowStart';
    case 'End':
      return 'rowEnd';
    default:
      return null;
  }
}

/**
 * The 2-D composite (C# twin: LowerNavigable). One focusable host with the grid role and the name,
 * one `display:contents` row per declared row — the row exists for assistive tech and not for
 * layout, so the caller's Grid or Column keeps placing the cells exactly as before.
 *
 * FOCUS-SCOPED on purpose: the handler sits on the host, so two grids on one page never answer the
 * same arrow. That is the line between this and `Shortcut`, which is page-level by design and stays
 * the tool for Esc-dismiss and ⌘K.
 */
export function lowerNavigable(node: NavigableNode, context: LoweringContext, path: string): HtmlNode {
  const host = element('div', {});
  // A TREE's rows are its visible items, and a tree must not hold rows (#1529): they are lowered as
  // they are, and numbered by the same walk under the same id scheme (the C# twin does the same).
  const tree = node.role === 'tree';
  host.attributes['role'] = tree ? 'tree' : 'grid';
  host.attributes['tabindex'] = '0';
  if (node.label) host.attributes['aria-label'] = node.label;
  const scope = pathScope(path);
  if (node.activeCell)
    host.attributes['aria-activedescendant'] = navigableCellId(
      scope,
      node.activeCell[0],
      node.activeCell[1],
    );

  if (node.onMove) {
    const move = node.onMove;
    const search = node.onTextSearch ?? null;
    host.events['keydown'] = ((event: KeyboardEvent) => {
      // A key typed into a field inside the composite (a tree's rename field) is the field's: an arrow
      // moves its caret and a letter is typed, and neither moves the composite. Only a FIELD: a grid's
      // cell a press focused still sends its keys up to the composite, as it always did.
      if (typedIntoAField(event)) return;
      // Read where the composite sits, at the key: a Directionality that changed under a kept position
      // rewrote one attribute, not this handler.
      const which = navigableMove(event, readsRightToLeft(event.currentTarget as Element | null) ? 'rightToLeft' : 'leftToRight');
      if (which !== null) {
        // An arrow that also scrolls the page is two answers to one key.
        event.preventDefault();
        move(which);
        return;
      }
      // A character the composite searches with is its own, not the page's (a find-as-you-type
      // would otherwise take it too).
      if (search !== null && isTextSearch(event)) {
        event.preventDefault();
        search(event.key);
      }
    }) as unknown as EventHandler;
  }

  const rows = node.rows ?? [];
  for (let index = 0; index < rows.length; index++) {
    if (tree) {
      const items = lowerNode(rows[index], context, null, `${path}/${index}`);
      if (!items) continue;
      numberCells(items, 'treeitem', scope, index, { next: 0 });
      host.children.push(items);
      continue;
    }
    const row = element('div', { display: 'contents' });
    row.attributes['role'] = 'row';
    const lowered = lowerNode(rows[index], context, null, `${path}/${index}`);
    const isHeader = node.hasHeaderRow === true && index === 0;
    if (lowered) {
      row.children.push(lowered);
      // The wrapper is the sibling the reconciler matches, so it is the wrapper that carries the row's key: one level
      // down, the key matched nothing, and a reorder rebuilt every row with the focus and the state in it (#2566).
      carryKey(rows[index], row);
      if (isHeader) markColumnHeaders(lowered);
    }
    // The cells are IDENTIFIED — an aria-activedescendant pointing at an id nothing carries is a
    // dangling reference, which reads to assistive tech as no focus at all.
    if (!isHeader) numberCells(row, 'gridcell', scope, index, { next: 0 });
    host.children.push(row);
  }
  return host;
}

/**
 * Ids every cell of the composite's kind (a grid's gridcells, a tree's treeitems) of one row in
 * tree order — the C# twin numbers the same way. Answers whether it wrote one at `node` or below.
 *
 * A component between the row and its cells is written into: drawn alone, it would lose the ids and
 * number no cell it gained, and one that stood is given cells of its own to number. One that IS a cell has its id put back with the rest of its root, and one
 * inside a cell holds nothing the composite wrote, so each still draws by itself.
 *
 * A grid or a tree inside it numbered its own cells, which its own active descendant names: the walk
 * stops there (a date field's calendar, open in a cell).
 */
function numberCells(
  node: HtmlNode,
  role: 'gridcell' | 'treeitem',
  scope: string,
  row: number,
  counter: { next: number },
  inCell = false,
): boolean {
  const cell = node.attributes?.role === role;
  if (cell) {
    node.attributes['id'] = navigableCellId(scope, row, counter.next);
    counter.next++;
  }
  let below = false;
  if (!isComposite(node)) {
    // Before the walk goes in: a cell is numbered on markup the last render does not hold.
    if (sharesWhatItHolds(node) && node.children.some((child) => holdsCell(child, role))) writesBelow(node);
    for (const child of node.children ?? [])
      below = numberCells(child as HtmlNode, role, scope, row, counter, inCell || cell) || below;
  }
  if (below) writesBelow(node);
  else if (!(inCell || cell)) reachedInto(node);
  return below || cell;
}

/** Whether `node` is a cell of the composite's kind or holds one it numbers. */
function holdsCell(node: HtmlNode, role: 'gridcell' | 'treeitem'): boolean {
  if (node.attributes?.role === role) return true;
  return !isComposite(node) && (node.children ?? []).some((child) => holdsCell(child, role));
}

/** Whether `node` is the host of a grid or a tree, a `Navigable`'s or a table view's (C# twin: IsComposite). */
function isComposite(node: HtmlNode): boolean {
  const role = node.attributes?.role;
  return role === 'grid' || role === 'tree';
}

/** Whether an event's target is a text field (or inside one): what it receives is the field's, never the
 * composite's or the item's around it. */
function typedIntoAField(event: Event): boolean {
  const target = event.target as Element | null;
  return (
    target?.closest?.('input, textarea, select, [contenteditable="true"], [contenteditable=""]') != null
  );
}

/** Whether a key press is a character a composite searches with (C# twin: `IsTextSearch`): one
 * printable character, no modifier but Shift, and never Space, which is a key of its own. */
function isTextSearch(event: KeyboardEvent): boolean {
  return (
    event.key.length === 1 && event.key !== ' ' && !event.ctrlKey && !event.metaKey && !event.altKey
  );
}

/**
 * The header row's cells NAME their columns (design system C15: the day names). They are the row
 * content's DIRECT children — whatever the caller laid out, one element per column — so the rule
 * is structural rather than a guess about what a header looks like.
 */
function markColumnHeaders(rowContent: HtmlNode): void {
  // Its children are written on, so the component whose root it is cannot be drawn without the grid.
  writesBelow(rowContent);
  for (const child of rowContent.children ?? []) {
    const cell = child as HtmlNode;
    if (cell.attributes) cell.attributes['role'] = 'columnheader';
  }
}

/**
 * Draws the subtree in the given states (the C# `LowerSimulated`). `:hover` and `:focus-visible`
 * cannot be forced from CSS — nothing can, which is the point of a pseudo-class — so the diffs
 * those rules carry fold into the BASE style instead. Same declarations, so the picture is honest.
 */
export function lowerSimulated(
  node: SimulatedNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const previous = walkState.simulatedState;
  const previousInControl = walkState.inControl;
  // Nested previews COMBINE: a hovered card holding a pressed button is two nodes, and the inner
  // one must not turn the outer's hover off.
  walkState.simulatedState = previous | node.state;
  walkState.inControl = false;
  try {
    return lowerNode(node.child, context, horizontalAxis, path + '/0');
  } finally {
    walkState.simulatedState = previous;
    walkState.inControl = previousInControl;
  }
}

/**
 * The C# `LowerInView` twin: a display:contents wrapper the runtime observes. The server emits the
 * same element without the marker — it cannot watch anything — so hydration is an attribute diff
 * rather than a replaced subtree.
 */
export function lowerInView(
  node: InViewNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  const child = lowerNode(node.child, context, horizontalAxis, path + '/0');
  if (!child) return null;

  const wrapper = element('div', { display: 'contents' }, [child]);
  // The marker goes on the CHILD, never on the wrapper. display:contents generates no box, so an
  // IntersectionObserver pointed at the wrapper watches a 0×0 rectangle at the origin — it observes
  // faithfully and reports about a place the heading never is. The wrapper still exists because the
  // server emits it and hydration is an attribute diff; it just has nothing to measure.
  const observed = child.tag ? child : wrapper;
  observed.attributes['data-eq-inview'] = declareInView(positionOf(context.frame, node), {
    threshold: node.threshold ?? 0,
    onChanged: node.onChanged ?? (() => {}),
  });
  return wrapper;
}

/**
 * The child, lowered where it stands. Whether it was asked to draw in the flow is read by the
 * components below from their positions (`underInFlow`), which every tree the browser lowers has, so
 * no ambient channel is armed (#1395).
 */
export function lowerInFlow(
  node: InFlowNode,
  context: LoweringContext,
  horizontalAxis: boolean | null,
  path: string,
): HtmlNode | null {
  return lowerNode(node.child, context, horizontalAxis, path + '/0');
}

/**
 * S5 programmable hover (the C# LowerHoverable twin): a layout-transparent div whose
 * mouseenter/mouseleave feed the boolean callback. Fill passes through like Pressable's button.
 */
export function lowerHoverable(node: HoverableNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    'pointer-events': 'auto',
    height: fill.height ? '100%' : undefined,
  });
  if (node.onChanged) {
    const changed = node.onChanged;
    host.events['mouseenter'] = (() => changed(true)) as EventHandler;
    host.events['mouseleave'] = (() => changed(false)) as EventHandler;
  }
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * What a person can ask the menu of (#1531, the C# LowerContextTarget twin): the same layout-transparent div as a
 * drop area, marked `data-eq-context`, whose request the context controller (dom/context-request.ts) dispatches as
 * `eq-context-requested`, turned here into the C# callback.
 */
export function lowerContextTarget(node: ContextTargetNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    'pointer-events': 'auto',
    height: fill.height ? '100%' : undefined,
  });
  host.attributes['data-eq-context'] = node.enabled !== false ? 'on' : 'off';
  const requested = node.onRequested;
  host.events['eq-context-requested'] = ((ev: Event) =>
    requested((ev as CustomEvent<ContextRequest>).detail)) as unknown as EventHandler;
  installContextController();
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/**
 * A drop area (the C# LowerDropTarget twin): the same layout-transparent div as a Hoverable, marked
 * `data-eq-drop`, whose drag handlers read the files (dom/file-drop.ts). Lowering one also arms the
 * document's guard, so a file that misses every area is refused rather than opened over the page.
 */
export function lowerDropTarget(node: DropTargetNode, context: LoweringContext, path: string): HtmlNode {
  const fill = fills(node.child);
  const cap = capsAt(node.child);
  const host = element('div', {
    width: fill.width ? '100%' : undefined,
    'max-width': sizeValue(cap),
    'pointer-events': 'auto',
    height: fill.height ? '100%' : undefined,
  });
  const enabled = node.enabled !== false;
  host.attributes['data-eq-drop'] = enabled ? 'on' : 'off';
  Object.assign(host.events, dropHandlers(node.onDropped, node.onDragOverChanged, enabled));
  installDropGuard();
  const child = lowerNode(node.child, context, null, path + '/0');
  if (child) host.children.push(child);
  return host;
}

/** The elements that take the keyboard's focus of their own, which are the ones HTML lets no `<button>` hold: a pressable
 * around one yields its element to it, by `wrapsAnInteractive`. */
const FOCUSABLE_TAGS = new Set(['button', 'a', 'input', 'select', 'textarea']);

/** An item the keyboard picks up from its focus is a Tab stop, unless what it marks already takes the focus or says its own. */
export function writeTabStopWhereUnsaid(child: HtmlNode): void {
  writeByRule(child, (root) => {
    if (!FOCUSABLE_TAGS.has(root.tag)) root.attributes['tabindex'] ??= '0';
  });
}

/** A named list or zone is a labelled group to a reader, unless what it marks already says what it is (a tree's host). */
export function writeGroupWhereUnsaid(child: HtmlNode, label: string): void {
  writeByRule(child, (root) => {
    if (root.attributes['role'] !== undefined) return;
    root.attributes['role'] = 'group';
    root.attributes['aria-label'] ??= label;
  });
}

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerPressable`.
 */
export const pressableStrategy: LoweringStrategy<'pressable'> = {
  stands: true,
  lower: (node, context, _horizontalAxis, path) => lowerPressable(node, context, path),
  settle: (node, lowered, mark) => {
    const role = node.role;
    if (role === 'checkbox' || role === 'radio' || role === 'switch') controlLowered(mark, lowered, !!node.label);
    else otherLowered(mark, node.nodeKind, walkState.controlDepth > 0);
  },
};

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerLink`.
 */
export const linkStrategy: LoweringStrategy<'link'> = { stands: true, lower: (node, context, _horizontalAxis, path) => lowerLink(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerHoverable`.
 */
export const hoverableStrategy: LoweringStrategy<'hoverable'> = { lower: (node, context, _horizontalAxis, path) => lowerHoverable(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerDropTarget`.
 */
export const dropTargetStrategy: LoweringStrategy<'dropTarget'> = { lower: (node, context, _horizontalAxis, path) => lowerDropTarget(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerContextTarget`.
 */
export const contextTargetStrategy: LoweringStrategy<'contextTarget'> = { lower: (node, context, _horizontalAxis, path) => lowerContextTarget(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerAdjustable`.
 */
export const adjustableStrategy: LoweringStrategy<'adjustable'> = {
  lower: (node, context, _horizontalAxis, path) => lowerAdjustable(node, context, path),
  // A radio group is named as a field is, by the one part beside it, its heading (#1607).
  settle: (node, lowered, mark) => {
    if (node.role === 'radiogroup') controlLowered(mark, lowered, !!node.label);
    else otherLowered(mark, node.nodeKind, walkState.controlDepth > 0);
  },
};

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerProgress`.
 */
export const progressStrategy: LoweringStrategy<'progress'> = { stands: true, lower: (node, context, _horizontalAxis, path) => lowerProgress(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerLiveRegion`.
 */
export const liveRegionStrategy: LoweringStrategy<'liveRegion'> = {
  lower: (node, context, _horizontalAxis, path) => lowerLiveRegion(node, context, path),
  settle: containerSettle,
};

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerGroup`.
 */
export const controlStrategy: LoweringStrategy<'control'> = {
  stands: true,
  lower: (node, context, horizontalAxis, path) => lowerControl(node, context, horizontalAxis, path),
};

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerGroup`.
 */
export const groupStrategy: LoweringStrategy<'group'> = {
  lower: (node, context, _horizontalAxis, path) => lowerGroup(node, context, path),
  settle: containerSettle,
};

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerNavigable`.
 */
export const navigableStrategy: LoweringStrategy<'navigable'> = { lower: (node, context, _horizontalAxis, path) => lowerNavigable(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerShortcut`.
 */
export const shortcutStrategy: LoweringStrategy<'shortcut'> = { lower: (node, context, horizontalAxis, path) => lowerShortcut(node, context, horizontalAxis, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerDraggable`.
 */
export const draggableStrategy: LoweringStrategy<'draggable'> = { lower: (node, context, horizontalAxis, path) => lowerDraggable(node, context, horizontalAxis, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerDragDismiss`.
 */
export const dragDismissStrategy: LoweringStrategy<'dragDismiss'> = { lower: (node, context, horizontalAxis, path) => lowerDragDismiss(node, context, horizontalAxis, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerPresence`.
 */
export const presenceStrategy: LoweringStrategy<'presence'> = { lower: (node, context, horizontalAxis, path) => lowerPresence(node, context, horizontalAxis, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerLoopMotion`.
 */
export const loopMotionStrategy: LoweringStrategy<'loopMotion'> = { lower: (node, context, _horizontalAxis, path) => lowerLoopMotion(node, context, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerInView`.
 */
export const inViewStrategy: LoweringStrategy<'inView'> = { lower: (node, context, horizontalAxis, path) => lowerInView(node, context, horizontalAxis, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerInFlow`.
 */
export const inFlowStrategy: LoweringStrategy<'inFlow'> = { lower: (node, context, horizontalAxis, path) => lowerInFlow(node, context, horizontalAxis, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerSimulated`.
 */
export const simulatedStrategy: LoweringStrategy<'simulated'> = { lower: (node, context, horizontalAxis, path) => lowerSimulated(node, context, horizontalAxis, path) };

/**
 * C# twin: `WebLoweringVisitor.Interaction.cs`, `LowerOpacityMask`.
 */
export const opacityMaskStrategy: LoweringStrategy<'opacityMask'> = { lower: (node, context, _horizontalAxis, path) => lowerOpacityMask(node, context, path) };
