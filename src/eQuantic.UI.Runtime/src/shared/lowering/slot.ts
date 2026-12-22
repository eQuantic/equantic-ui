/**
 * A `Flexible`'s slot, and how it reaches the child through what wraps it (#2590): the C# twin is
 * `WebLoweringVisitor.Slot.cs`, which says why each wrapper's element is a cell of its own, and `DeclaredSize`.
 */

import type { HtmlNode } from '../../core/types';
import { openRecord, reachedFrom, type LoweredRecord } from '../lowered-records';
import type { VisualNodeValue } from '../nodes';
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

/** What was lowered in the slot so far (C# `_slotted`): the element nearest the slot, the axes it keeps a size on, and
 * what those were read from, one leaf or one of each arm. */
interface Slotted {
  readonly element: HtmlNode | null;
  readonly keepsWidth: boolean;
  readonly keepsHeight: boolean;
  readonly leaves: readonly Leaf[];
}

const EMPTY: Slotted = { element: null, keepsWidth: true, keepsHeight: true, leaves: [] };

let standing = false;
let slotted: Slotted = EMPTY;

/** Whether the node being lowered stands in a slot: one of the walk's ambients, so a component lowered alone stands there too. */
export function standsInSlot(): boolean {
  return standing;
}

/** Runs `lower` with the slot standing or not, and puts it back. */
function withSlot<T>(value: boolean, lower: () => T): T {
  const outer = standing;
  standing = value;
  try {
    return lower();
  } finally {
    standing = outer;
  }
}

/** A slot's own declarations (C# `MakeCell`). */
export const CELL = {
  display: 'grid',
  'grid-template-columns': '100%',
  'grid-template-rows': 'minmax(0, 1fr)',
} as const;

/** What a `Flexible` holds, lowered in its slot, or what is lowered alone where it `stands`, in a slot or in none: either
 * starts with nothing of what was lowered before it. */
export function lowerSlotted<T>(lower: () => T, stands = true): T {
  const outer = slotted;
  slotted = EMPTY;
  try {
    return withSlot(stands, lower);
  } finally {
    slotted = outer;
  }
}

/**
 * One arm of an adaptive node (C# `LowerArm`): the page shows one, so what an arm holds is sized by that arm alone, and
 * what wraps the node keeps an axis only when every arm keeps it.
 */
export function lowerArm(lower: () => HtmlNode | null): HtmlNode | null {
  if (!standing) return lower();
  const before = slotted;
  slotted = EMPTY;
  const lowered = lower();
  slotted = {
    element: slotted.element,
    keepsWidth: before.keepsWidth && slotted.keepsWidth,
    keepsHeight: before.keepsHeight && slotted.keepsHeight,
    leaves: [...before.leaves, ...slotted.leaves],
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
  return standing ? { slotted, reads: slotted.leaves.map((leaf) => leaf.reads) } : null;
}

/** Whether what was just drawn in the place of `drawn` keeps other axes than it, so that a wrapper around the node, sized by
 * `drawn` and not lowered with it, has to be. Such a wrapper reads what was just drawn from here on, so that is marked read. */
export function outgrows(drawn: DrawnInSlot | null): boolean {
  if (!drawn?.slotted.leaves.some((leaf, at) => leaf.reads > drawn.reads[at])) return false;
  markRead(slotted.leaves);
  const { keepsWidth, keepsHeight } = drawn.slotted;
  return slotted.keepsWidth !== keepsWidth || slotted.keepsHeight !== keepsHeight;
}

/** What a wrapper keeps was read from `leaves`, so no component between the two is lowered without it. */
function markRead(leaves: readonly Leaf[]): void {
  for (const leaf of leaves) {
    leaf.reads++;
    reachedFrom(leaf.within, openRecord());
  }
}

/** Runs `lower` with the slot carried to what `node` holds, or ended there. */
export function inSlot(node: VisualNodeValue, lower: () => HtmlNode | null): HtmlNode | null {
  if (!standing) return lower();
  const lowered = withSlot(carriesTheSlot(node), lower);
  settleSlot(node, lowered);
  return lowered;
}

/** What a node lowers beside the child it stands in for: an anchor's panel and its scrim. */
export function outsideTheSlot<T>(lower: () => T): T {
  return withSlot(false, lower);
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
    case 'inView':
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
    case 'image':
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
    slotted = { element: lowered, keepsWidth: width, keepsHeight: height, leaves };
    return;
  }
  if (node.nodeKind === 'pinned') slotted = { ...slotted, keepsHeight: true };
  const wraps = node.nodeKind === 'anchored' || isLayoutTransparent(node);
  if (
    !wraps ||
    !lowered ||
    lowered === slotted.element ||
    atomicDeclaration(lowered, 'display') !== undefined
  )
    return;

  markRead(slotted.leaves);
  for (const [property, value] of Object.entries(CELL))
    mergeAtomicDeclaration(lowered, property, value);
  if (slotted.keepsWidth) mergeAtomicDeclaration(lowered, 'justify-self', 'start');
  else if (atomicDeclaration(lowered, 'width') === 'fit-content')
    removeAtomicDeclaration(lowered, 'width');
  if (slotted.keepsHeight) mergeAtomicDeclaration(lowered, 'align-self', 'start');
  slotted = { ...slotted, element: lowered };
}
