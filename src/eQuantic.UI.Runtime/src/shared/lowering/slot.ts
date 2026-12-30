/**
 * A `Flexible`'s slot, and how it reaches the child through what wraps it (#2590): the C# twin is
 * `WebLoweringVisitor.Slot.cs`, which says why each wrapper's element is a cell of its own, and `DeclaredSize`.
 */

import type { HtmlNode } from '../../core/types';
import { openRecord, reachedFrom, type LeftInSlot, type LoweredRecord } from '../lowered-records';
import type { ImageNode, VisualNodeValue } from '../nodes';
import { Scoped } from '../scoped';
import {
  atomicDeclaration,
  mergeAtomicDeclaration,
  removeAtomicDeclaration,
} from '../style-atomizer';

/** What a slot's sizes were read from: the component it was lowered in, and how often they were read for a wrapper. */
interface Leaf {
  readonly within: LoweredRecord | null;
  reads: number;
}

/** What was lowered in the slot so far (C# `_slotted`): the element nearest the slot, the axes it keeps a size on, whether
 * it is a scroll view that states no height, and what those were read from, one leaf or one of each arm. */
interface Slotted {
  readonly element: HtmlNode | null;
  readonly keepsWidth: boolean;
  readonly keepsHeight: boolean;
  readonly hugsAScroller: boolean;
  readonly leaves: readonly Leaf[];
}

const EMPTY: Slotted = {
  element: null,
  keepsWidth: true,
  keepsHeight: true,
  hugsAScroller: false,
  leaves: [],
};

/** What a node stands in, there or through what takes its child's size (C# `Standing`): a `Flexible`'s slot, a `Stack`'s
 * layer, or neither. */
export type Standing = 'slot' | 'layer' | null;

const standing = new Scoped<Standing>(null);
const slotted = new Scoped(EMPTY);

/** What the node being lowered stands in: one of the walk's ambients, so a component lowered alone stands there too. */
export function standsIn(): Standing {
  return standing.value;
}

/** A slot's own declarations, and those of a box whose height is only bounded (C# `MakeCell`). */
export const CELL = {
  display: 'grid',
  'grid-template-columns': '100%',
  'grid-template-rows': 'minmax(0, 1fr)',
} as const;

/** What a `Flexible` holds, lowered in its slot, what a `Stack` lays in its cell, or what is lowered alone where it `stands`:
 * each starts with nothing of what was lowered before it. */
export function lowerSlotted<T>(lower: () => T, stands: Standing = 'slot'): T {
  return slotted.during(EMPTY, () => standing.during(stands, lower));
}

/** Whether what a slot holds is a scroll view that states no height (C# `LowerSlotted`), asked inside `lowerSlotted` once
 * it is lowered. */
export function hugsAScroller(): boolean {
  return slotted.value.hugsAScroller;
}

/** What a component in a slot leaves to it, told with what it leaves to the other nodes above it (`LoweredRecord.leaves`):
 * the item is sized by whether it holds such a view, so the component is lowered alone until it answers another way. */
export function leftToTheSlot(): string {
  return standing.value === 'slot' && hugsAScroller() ? 'v' : '';
}

function statesNoHeight(node: VisualNodeValue): boolean {
  const { nodeKind, height } = node as { nodeKind?: string; height?: { kind?: string } | null };
  return nodeKind === 'scrollView' && (height?.kind ?? 'hug') === 'hug';
}

/**
 * One arm of an adaptive node (C# `LowerArm`): the page shows one, so what an arm holds is sized by that arm alone, and
 * what wraps the node keeps an axis only when every arm keeps it.
 */
export function lowerArm(lower: () => HtmlNode | null): HtmlNode | null {
  if (standing.value !== 'slot') return lower();
  const before = slotted.value;
  slotted.value = EMPTY;
  const lowered = lower();
  const arm = slotted.value;
  slotted.value = {
    element: arm.element,
    keepsWidth: before.keepsWidth && arm.keepsWidth,
    keepsHeight: before.keepsHeight && arm.keepsHeight,
    hugsAScroller: before.hugsAScroller || arm.hugsAScroller,
    leaves: [...before.leaves, ...arm.leaves],
  };
  return lowered;
}

/** What a node that draws again on its own drew in the slot it stands in, and how often each size of it had been read by
 * then: a wrapper inside what it drew is drawn again with it, and one that reads later stands around it. */
export interface DrawnInSlot {
  readonly slotted: Slotted;
  readonly reads: readonly number[];
}

/** What such a node just drew, asked as soon as it has, or null where it stands in no slot (`outgrows`). */
export function drawnInSlot(): DrawnInSlot | null {
  if (standing.value !== 'slot') return null;
  return { slotted: slotted.value, reads: slotted.value.leaves.map((leaf) => leaf.reads) };
}

/** Whether what was just drawn in the place of `drawn` keeps other axes than it, so that a wrapper around the node, sized by
 * `drawn` and not lowered with it, has to be. Such a wrapper reads what was just drawn from here on, so that is marked read. */
export function outgrows(drawn: DrawnInSlot | null): boolean {
  if (!drawn?.slotted.leaves.some((leaf, at) => leaf.reads > drawn.reads[at])) return false;
  const now = slotted.value;
  markRead(now.leaves);
  return (
    now.keepsWidth !== drawn.slotted.keepsWidth || now.keepsHeight !== drawn.slotted.keepsHeight
  );
}

/** What a wrapper keeps was read from `leaves`, so no component between the two is lowered without it. */
function markRead(leaves: readonly Leaf[]): void {
  for (const leaf of leaves) {
    leaf.reads++;
    reachedFrom(leaf.within, openRecord());
  }
}

/** What the component `record` is of just left in the slot it stands in, for a render it stands in to leave again. */
export function leftInSlot(record: LoweredRecord): LeftInSlot | null {
  if (standing.value !== 'slot') return null;
  const { element, keepsWidth, keepsHeight, leaves } = slotted.value;
  return {
    byItsRoot: element !== null && element === record.root,
    keepsWidth,
    keepsHeight,
    within: leaves.map((leaf) => leaf.within),
  };
}

/** Leaves in the slot what a component that stands left there when it was lowered, so what wraps it is sized the same: by
 * leaves of its own, as a lowering would make them, so no reading of the render before counts in this one. */
export function leaveInSlotAgain({ slot, root }: LoweredRecord): void {
  if (!slot) return;
  const { byItsRoot, keepsWidth, keepsHeight, within } = slot;
  const leaves = within.map((record) => ({ within: record, reads: 0 }));
  slotted.value = {
    element: byItsRoot ? root : null,
    keepsWidth,
    keepsHeight,
    // What holds a scroll view does not stand: it is lowered again in every render that reaches it.
    hugsAScroller: false,
    leaves,
  };
}

/** Runs `lower` with the slot or the layer carried to what `node` holds, or ended there, and places what it lowered (C#
 * `InPlace`): `inLine` says whether an item of a line is. */
export function inPlace(
  node: VisualNodeValue,
  inLine: boolean,
  lower: () => HtmlNode | null,
): HtmlNode | null {
  const stands = standing.value;
  const lowered = stands ? standing.during(carriesTheSlot(node) ? stands : null, lower) : lower();
  if (stands === 'slot') settleSlot(node, lowered);
  else if (inLine || stands) hugsItsContent(node, lowered);
  return lowered;
}

/** A scroll view that states no height, where nothing decides one for it (#2697): an item of a line and a layer of a stack
 * are as tall as their content, up to the line or the stack (C# `HugsItsContent`). */
function hugsItsContent(node: VisualNodeValue, lowered: HtmlNode | null): void {
  if (!lowered || !statesNoHeight(node)) return;
  removeAtomicDeclaration(lowered, 'height');
  mergeAtomicDeclaration(lowered, 'max-height', '100%');
}

/** What a node lowers beside the child it stands in for: an anchor's panel and its scrim. */
export function outsideTheSlot<T>(lower: () => T): T {
  return standing.during(null, lower);
}

/**
 * Whether a wrapper has no geometry of its own, so what sizes it asks its child (C# `LayoutTransparency`, compared with it
 * by `TheBrowsersTransparency_IsTheVocabularys`).
 */
export function isLayoutTransparent(node: VisualNodeValue): boolean {
  switch (node.nodeKind) {
    case 'layoutId':
    case 'safeArea':
    case 'draggable':
    case 'dragDismiss':
    case 'presence':
    case 'shortcut':
    case 'codeSurface':
    case 'sheetSurface':
      return true;
    case 'pinned':
      return (node as { float?: boolean }).float !== true;
    default:
      return standsInForItsWidth(node.nodeKind);
  }
}

/** The wrappers that carry their child's whole width contract, its cap as well as its fill (C# `CapsAt`): `capsAt` walks
 * through them, and each of them is layout transparent. */
export function standsInForItsWidth(nodeKind: string | undefined): boolean {
  switch (nodeKind) {
    case 'pressable':
    case 'control':
    case 'hoverable':
    case 'dropTarget':
    case 'contextTarget':
    case 'listener':
    case 'rawGestureDetector':
    case 'focus':
    case 'focusScope':
    case 'sortable':
    case 'sortableItem':
    case 'dropZone':
    case 'dragItem':
    case 'adjustable':
    case 'progress':
    case 'liveRegion':
    case 'group':
    case 'mergeSemantics':
    case 'excludeSemantics':
    case 'labelPart':
    case 'descriptionPart':
    case 'semantics':
    case 'flexible':
    case 'loopMotion':
    case 'link':
    case 'simulated':
    case 'opacityMask':
    case 'inFlow':
    case 'hero':
    case 'inView':
    case 'measured':
      return true;
    default:
      return false;
  }
}

function carriesTheSlot(node: VisualNodeValue): boolean {
  switch (node.nodeKind) {
    case 'component':
    case 'animatedBuilder':
    case 'adaptive':
    case 'inherited':
    case 'anchored':
      return true;
    case 'codeSurface':
    case 'sheetSurface':
    case 'navigable':
    case 'flexible':
      return false;
    default:
      return isLayoutTransparent(node);
  }
}

/** A size that stands where what holds it would fill it: dp, or the window's. */
function isKept(size: unknown): boolean {
  if (typeof size === 'number') return true;
  const kind = (size as { kind?: string } | null | undefined)?.kind;
  return kind === 'fixed' || kind === 'windowMinus';
}

/** The axes on which a node keeps the size it declares (C# `DeclaredSize.IsKept`, compared by `TheBrowsersKeptSize_AsksEveryNodeThatDeclaresOne`). */
function keptSize(node: VisualNodeValue): { width: boolean; height: boolean } {
  switch (node.nodeKind) {
    case 'box': {
      const { style } = node as { style?: { width?: unknown; height?: unknown } | null };
      return { width: isKept(style?.width), height: isKept(style?.height) };
    }
    case 'row':
    case 'column':
    case 'grid':
    case 'stack':
    case 'scrollView':
    case 'tableViewport':
    case 'canvas':
    case 'webFrame': {
      const { width, height } = node as { width?: unknown; height?: unknown };
      return { width: isKept(width), height: isKept(height) };
    }
    case 'image': {
      // An image fills each axis it was given a fill on; its aspect decides the other, which nothing stretches.
      const { width, height } = node as unknown as ImageNode;
      return { width: width.kind !== 'fill', height: height.kind !== 'fill' };
    }
    case 'icon':
    case 'vector':
    case 'spinner':
    case 'cameraPreview':
      return { width: true, height: true };
    case 'drawing':
      return { width: isKept((node as { width?: unknown }).width), height: true };
    default:
      return { width: false, height: false };
  }
}

function settleSlot(node: VisualNodeValue, lowered: HtmlNode | null): void {
  if (!carriesTheSlot(node)) {
    const { width, height } = keptSize(node);
    const leaves = [{ within: openRecord(), reads: 0 }];
    slotted.value = {
      element: lowered,
      keepsWidth: width,
      keepsHeight: height,
      hugsAScroller: statesNoHeight(node),
      leaves,
    };
    return;
  }
  if (node.nodeKind === 'pinned') slotted.value = { ...slotted.value, keepsHeight: true };
  const held = slotted.value;
  const wraps = node.nodeKind === 'anchored' || isLayoutTransparent(node);
  if (
    !wraps ||
    !lowered ||
    lowered === held.element ||
    atomicDeclaration(lowered, 'display') !== undefined
  )
    return;

  markRead(held.leaves);
  for (const [property, value] of Object.entries(CELL))
    mergeAtomicDeclaration(lowered, property, value);
  if (held.keepsWidth) mergeAtomicDeclaration(lowered, 'justify-self', 'start');
  else if (atomicDeclaration(lowered, 'width') === 'fit-content')
    removeAtomicDeclaration(lowered, 'width');
  if (held.keepsHeight) mergeAtomicDeclaration(lowered, 'align-self', 'start');
  slotted.value = { ...held, element: lowered };
}
