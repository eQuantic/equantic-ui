/**
 * A `Flexible`'s slot, and how it reaches the child through what wraps it (#2590): the C# twin is
 * `WebLoweringVisitor.Slot.cs`, which says why each wrapper's element is a cell of its own, and `DeclaredSize`.
 */

import type { HtmlNode } from '../../core/types';
import { reachedInto } from '../lowered-records';
import type { VisualNodeValue } from '../nodes';
import {
  atomicDeclaration,
  mergeAtomicDeclaration,
  removeAtomicDeclaration,
} from '../style-atomizer';

/** What was lowered in the slot so far (C# `_slotted`): the element nearest the slot, and the axes it keeps a size on. */
interface Slotted {
  readonly element: HtmlNode | null;
  readonly keepsWidth: boolean;
  readonly keepsHeight: boolean;
}

const EMPTY: Slotted = { element: null, keepsWidth: true, keepsHeight: true };

let standing = false;
let slotted: Slotted = EMPTY;

/** Whether the node being lowered stands in a slot: one of the walk's ambients, so a component lowered alone stands there too. */
export function standsInSlot(): boolean {
  return standing;
}

export function standInSlot(value: boolean): void {
  standing = value;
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

/** What a `Flexible` holds, lowered in its slot. */
export function lowerSlotted(lower: () => HtmlNode | null): HtmlNode | null {
  const outer = slotted;
  slotted = EMPTY;
  try {
    return withSlot(true, lower);
  } finally {
    slotted = outer;
  }
}

/** Runs `lower` with the slot carried to what `node` holds, or ended there. */
export function inSlot(node: VisualNodeValue, lower: () => HtmlNode | null): HtmlNode | null {
  if (!standing) return lower();
  const before = slotted;
  const lowered = withSlot(carriesTheSlot(node), lower);
  settleSlot(node, lowered, before);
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

function settleSlot(node: VisualNodeValue, lowered: HtmlNode | null, before: Slotted): void {
  if (!carriesTheSlot(node)) {
    const kept = keptSize(node);
    slotted = {
      element: lowered,
      keepsWidth: before.keepsWidth && kept.width,
      keepsHeight: before.keepsHeight && kept.height,
    };
    return;
  }
  if (node.nodeKind === 'pinned') slotted = { ...slotted, keepsHeight: before.keepsHeight };
  const wraps = node.nodeKind === 'anchored' || isLayoutTransparent(node);
  if (
    !wraps ||
    !lowered ||
    lowered === slotted.element ||
    atomicDeclaration(lowered, 'display') !== undefined
  )
    return;

  // What the wrapper keeps is read from what it holds, so a component there is not lowered without it.
  reachedInto(lowered.children[0]);
  for (const [property, value] of Object.entries(CELL))
    mergeAtomicDeclaration(lowered, property, value);
  if (slotted.keepsWidth) mergeAtomicDeclaration(lowered, 'justify-self', 'start');
  else if (atomicDeclaration(lowered, 'width') === 'fit-content')
    removeAtomicDeclaration(lowered, 'width');
  if (slotted.keepsHeight) mergeAtomicDeclaration(lowered, 'align-self', 'start');
  slotted = { ...slotted, element: lowered };
}
