/**
 * Runtime classes for the shared vocabulary's NODES — what transpiled component code instantiates
 * (`new Box(new BoxStyle({ … }), content)`, `new Row(gap, { height: SizeValue.fill })`,
 * `content.add(label)`). Instances ARE the `nodes.ts` shapes (`nodeKind` discriminators, camelCase
 * fields), so `lowerVisualNode` consumes them as-is — and every node carries `render(): HtmlNode`
 * that self-lowers with the ambient Photon context, which is what slots an abstract tree into the
 * existing web component pipeline (a page's `build()` can return one directly; the framework calls
 * `render()` like on any other component; the reconciler never learns about abstract nodes).
 */

import type { AnchorPlacementValue, ICanvasPainter, ITextInputFormatter, NavigableMoveValue } from './nodes';
import type { NodeKind } from './node-kinds.generated';
import type {
  BoxAreaValue,
  HitTestBehaviorValue,
  ImageFitValue,
  RadialExtentKindValue,
  TableCellRoleValue,
  TableRoleValue,
  TextDirectionValue,
  TextEntryKindValue,
  TileAttachmentValue,
  TileRepeatValue,
  TraversalEdgeBehaviorValue,
} from './enums.generated';
import type { HtmlNode } from '../core/types';
import type { AppTheme, BoxConstraints, ContextRequest, PointerEvent } from './value-types';
import type { GestureRecognizerFactory } from './components/GestureRecognizerFactory';
import type { FocusNode } from './components/FocusNode';
import type { FocusScopeNode } from './components/FocusScopeNode';
import { iconPaths, iconsMatchingTextDirection } from './icons.generated';
import { exception } from '../utils/exceptions';
import { equals } from '../utils/equals';
import type {
  BoxStyleValue,
  ColorTokenValue,
  ColorValue,
  CrossAlignValue,
  CurveValue,
  EdgeInsetsValue,
  LiveRegionUrgencyValue,
  MainAlignValue,
  SortAnnouncementsValue,
  ZoneAnnouncementsValue,
  TypeStyleValue,
} from './nodes';
import { CanvasPointer } from './canvas-pointer';
import type { PickedFile } from './picked-file';
export { CanvasPointer };
import { floatText } from './css-values';
import { SingleChildLayout, type MultiChildLayoutDelegate, type SingleChildLayoutDelegate } from './layout-delegates';
import { lowerVisualNode } from './lowering';
import { ambientLoweringContext, registerDirectionalityNode, registerThemeNode } from './photon-context';
import {
  artworkAspect,
  CornerRadii,
  EdgeInsets,
  FrameMessage,
  FramePost,
  Point,
  ScrollRequest,
  Size,
  SizeValue,
  StyleChannels,
  TableOffset,
  TableScrollRequest,
  SortDrop,
  TreePlace,
  WebContent,
  ZoneDrop,
} from './value-types';
import { Curve, Motion } from './design-system.generated';
import type { ContentStyle } from './content-style';
import type { MotionSpec } from './primitive-values';
import { hashesByValue } from '../utils/hash';
import type { SortableTheme } from './theme-slots';

export { StyleChannels } from './value-types';

/** Base of every abstract node: the wire discriminator + self-lowering into the web pipeline. */
/**
 * The TRAILING CONFIG every vocabulary constructor accepts. eqc lowers a C# object initializer
 * (`new T(a) { P = … }`) to `new T(a, …, { p: … })`, so a twin without this parameter silently
 * DROPS whatever the initializer set — the member stays at its default after hydration while SSR
 * rendered it. Cross-pinned by vocabulary-config.spec.ts.
 */
export type EqConfig = Record<string, unknown>;

/**
 * Mirror of the C# `GlobalKey` (#797): an identity a node keeps wherever it is placed. A node that carries
 * one, moved under another parent in one build, takes its position along, and the stateful components below
 * it keep their instances. The identity is the instance: an app makes one and keeps it in a field of the
 * component that builds the tree. The label is for a reader, never compared.
 */
export class GlobalKey {
  readonly label: string | null;

  constructor(label: string | null = null, config?: EqConfig) {
    this.label = label;
    if (config) Object.assign(this, config);
  }

  toString(): string {
    return this.label ? `GlobalKey(${this.label})` : 'GlobalKey';
  }
}

export abstract class VisualNode {
  abstract readonly nodeKind: NodeKind;
  key?: string | null;
  /** The identity this node keeps wherever it is placed (the C# `VisualNode.GlobalKey`, #797). */
  globalKey?: GlobalKey | null;
  /**
   * A named place a link can reach (the C# `VisualNode.Bookmark`), which becomes this element's
   * `id`. Distinct from `key`: a key is reconciler identity and need only be unique among siblings,
   * so projecting it onto a screen-wide name would collide on the first repeated list. And not
   * called `anchor` — `Anchored` already spends that word on popover positioning, and the type
   * system said so: its own `anchor` is the NODE a popover sits against.
   */
  bookmark?: string | null;
  /**
   * C# `implicit operator VisualNode(string)` (#1577): a string where a node is taken IS the Text of it,
   * naming nothing, so it is drawn in the look the box around it states. eqc calls this wherever the
   * conversion applies, as it calls `IconGlyph.fromIcons`.
   */
  static fromString(text: string): VisualNode;
  /** A null string is no node, never a Text of nothing, as on the C# side. */
  static fromString(text: string | null | undefined): VisualNode | null;
  static fromString(text: string | null | undefined): VisualNode | null {
    return text == null ? null : new Text(text);
  }

  /** Spec S1 `align-self` — overrides the parent flex container's cross alignment for this child. */
  alignSelf?: CrossAlignValue | null;
  /** Spec S4 — how many grid COLUMNS this child spans. */
  gridSpan?: number;

  /** Lowers this subtree with the ambient Photon context — the web pipeline's `Component.render()` seam. */
  render(): HtmlNode {
    return lowerVisualNode(this as never, ambientLoweringContext());
  }

  /** Parity with the web `Component` contract (`getVirtualNode`), so hosts treat nodes uniformly. */
  getVirtualNode(): HtmlNode {
    return this.render();
  }
}

/**
 * Anything a child slot accepts: a vocabulary node, a component included, as in C#, where a slot is a
 * `VisualNode` and `UiComponent : VisualNode`. It was a union with a structural `ComponentChild` while
 * a component without state carried no node kind; every component is a node now, so the slot is the
 * node and the element engine hands it to a position as it is.
 */
export type VisualChild = VisualNode;

/** Mirror of the C# `StyleDiff` record (spec S5): a partial style applied over the base while
 * an interaction state is active — only the set members override. */
export class StyleDiff {
  background?: ColorTokenValue | null;
  /** The foreground while active (C# `StyleDiff.Foreground`, #614). */
  foreground?: ColorTokenValue | null;
  borderColor?: ColorTokenValue | null;
  borderWidth?: number | null;
  elevation?: number | null;
  opacity?: number | null;
  gradient?: LinearGradient | null;
  backdropBlur?: number | null;
  /** The transform while active, replacing the base's (C# `StyleDiff.Transform`). */
  transform?: unknown;
  /** The custom shadows while active, replacing the base's (C# `StyleDiff.Shadows`). */
  shadows?: ShadowSpec[] | null;

  constructor(config?: {
    background?: ColorTokenValue | null;
    foreground?: ColorTokenValue | null;
    borderColor?: ColorTokenValue | null;
    borderWidth?: number | null;
    elevation?: number | null;
    opacity?: number | null;
    gradient?: LinearGradient | null;
    backdropBlur?: number | null;
    transform?: unknown;
    shadows?: ShadowSpec[] | null;
  }) {
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `TextRun` record — one inline run of a rich Text (positional ctor). */
export class TextRun {
  content: string;
  color: ColorTokenValue | null;
  mono: boolean;
  /** Inline emphasis (C# `TextRun.Weight`) — the camelCased FontWeight name. */
  weight: string | null = null;
  /** The SLANTED cut for this run (C# `TextRun.Italic`) — markdown's `*single asterisk*`. */
  italic = false;

  constructor(
    content: string,
    color: ColorTokenValue | null = null,
    mono = false,
    config?: EqConfig,
  ) {
    this.content = content;
    this.color = color;
    this.mono = mono;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `ShadowSpec` record struct — positional constructor, like the transpiler emits. */
export class ShadowSpec {
  offsetY: number;
  blur: number;
  spread: number;
  color: ColorTokenValue;

  constructor(offsetY = 0, blur = 0, spread = 0, color?: ColorTokenValue, config?: EqConfig) {
    this.offsetY = offsetY;
    this.blur = blur;
    this.spread = spread;
    this.color = color as ColorTokenValue;
    if (config) Object.assign(this, config);
  }
}

/**
 * What an object initializer may set on every node: the C# `VisualNode` members a transpiled initializer reaches, which
 * each node's config extends, or intersects when the constructor writes it in place. Each config repeated a few of them
 * by hand and lacked the rest, so `new Grid(…) { Key = k }` would have failed the runtime's tsc the first time a
 * component wrote it (#1823). `Origin` and `OriginLabel` are left out on purpose: only a design-mode compilation sets
 * them, on the C# tree the design host reads.
 */
interface VisualNodeConfig {
  key?: string | null;
  globalKey?: GlobalKey | null;
  bookmark?: string | null;
  alignSelf?: CrossAlignValue | null;
  gridSpan?: number;
}

/**
 * What an object initializer may set on every node with one child: the C# `SingleChildNode.Child`, besides what every
 * node takes. The child is a constructor parameter too, and an initializer that sets it reaches the config (#1823).
 */
interface SingleChildNodeConfig extends VisualNodeConfig {
  child?: VisualChild;
}

interface BoxStyleConfig {
  width?: SizeValue | number;
  height?: SizeValue | number;
  minWidth?: number;
  minHeight?: number;
  /** A SizeValue in C# (a cap can be the window less an inset), or the number its implicit float
   * conversion leaves; the lowering reads both. */
  maxWidth?: SizeValue | number;
  maxHeight?: SizeValue | number;
  padding?: EdgeInsetsValue;
  background?: ColorTokenValue | null;
  /** The content color the box hands its descendants (C# `BoxStyle.Foreground`, #614). */
  foreground?: ColorTokenValue | null;
  content?: ContentStyle | null;
  cornerRadius?: CornerRadii;
  borderWidth?: number;
  borderColor?: ColorTokenValue;
  /** Which edges the border draws on — the C# `BorderSides` flags, as their numeric value. */
  borderSides?: number;
  elevation?: number;
  clip?: boolean;
  gradient?: LinearGradient | null;
  patterns?: (GridPattern | DrawingPattern | ImagePattern)[] | null;
  glow?: RadialGradient | null;
  opacity?: number | null;
  transform?: unknown;
  aspectRatio?: number;
  backdropBlur?: number;
  shadow?: ShadowSpec | null;
  shadows?: ShadowSpec[] | null;
  insetHighlight?: ColorTokenValue | null;
  blur?: number;
  transition?: TransitionSpec | null;
  hover?: StyleDiff | null;
  focus?: StyleDiff | null;
  pressed?: StyleDiff | null;
  /** While the nearest pinned header around the box is scrolled (C# `BoxStyle.Scrolled`, #1769). */
  scrolled?: StyleDiff | null;
  /** CSS cursor mirror — the C# PointerCursor member name in camelCase ('crosshair', 'colResize'). */
  cursor?: string;
}

/** Mirror of the C# `BoxStyle` record — constructed from the transpiled initializer config object.
 * Raw numbers normalize to fixed sizes (C#'s implicit float→SizeValue conversion). */
export class BoxStyle {
  width?: SizeValue;
  height?: SizeValue;
  minWidth = 0;
  minHeight = 0;
  /** The C# `SizeValue` caps: a size, or the number a float converts from (0 = no cap). */
  maxWidth: SizeValue | number = 0;
  maxHeight: SizeValue | number = 0;
  padding: EdgeInsetsValue = new EdgeInsets();
  background?: ColorTokenValue | null;
  /** What the text and icons inside that name no colour inherit (C# `BoxStyle.Foreground`, #614). */
  foreground?: ColorTokenValue | null;
  /** What the text and icons inside that name no role, line limit, alignment or size take (C# `BoxStyle.Content`, #1577). */
  content?: ContentStyle | null;
  cornerRadius: CornerRadii = new CornerRadii();
  borderWidth = 0;
  borderColor?: ColorTokenValue;
  /** Every edge (C# `BorderSides.All` = 15) — so nothing written before this changes. */
  borderSides = 15;
  elevation = 0;
  clip = false;
  gradient: LinearGradient | null = null;
  /** The repeating artwork behind the content, painted in order, the last on top (C# `BoxStyle.Patterns`, #1937). */
  patterns: (GridPattern | DrawingPattern | ImagePattern)[] | null = null;
  /** The elliptical spotlight glow (null = none). */
  glow: RadialGradient | null = null;
  /** Spec S1 group opacity (null = opaque). */
  opacity?: number | null;
  /** Spec S1 static transform (the Transform2D wire shape). */
  transform?: unknown;
  /** Spec S1 aspect-ratio constraint (0 = none). */
  aspectRatio = 0;
  /** Spec S3 frosted glass (0 = none). */
  backdropBlur = 0;
  /** Custom shadow (glow/halo — full spec; null = none), composed list, and the glossy inner highlight. */
  shadow?: ShadowSpec | null;
  shadows: ShadowSpec[] | null = null;
  insetHighlight?: ColorTokenValue | null;
  /** Element blur (this box's own pixels). */
  blur = 0;
  /** Spec S6: animates changes to the covered channels (null = snap). */
  transition?: TransitionSpec | null;
  /** Spec S5 state diffs: the box's own hover, and its control's focus and press. */
  hover?: StyleDiff | null;
  focus?: StyleDiff | null;
  pressed?: StyleDiff | null;
  /** The nearest pinned header's scroll (C# `BoxStyle.Scrolled`, #1769). */
  scrolled?: StyleDiff | null;
  cursor?: string;

  constructor(config?: BoxStyleConfig) {
    if (!config) return;
    const { width, height, ...rest } = config;
    Object.assign(this, rest);
    this.width = SizeValue.from(width);
    this.height = SizeValue.from(height);
    // The C# `Patterns` init accessor's refusals: a tile's fit is set after its constructor, so a tile
    // sized by neither is refused where it enters a box, the first place both are known.
    for (const pattern of this.patterns ?? []) {
      if (pattern == null) {
        throw exception('System.ArgumentNullException', "A pattern of the list is null. (Parameter 'Patterns')");
      }
      if (pattern instanceof ArtworkPattern && !pattern.isSized) {
        throw exception('System.ArgumentOutOfRangeException', UNSIZED_TILE);
      }
    }
  }
}

export class Box extends VisualNode {
  readonly nodeKind = 'box';
  style: BoxStyle;
  child: VisualChild | null;

  constructor(
    style: BoxStyle = new BoxStyle(),
    child: VisualChild | null = null,
    config?: EqConfig,
  ) {
    super();
    this.style = style;
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

interface FlexConfig extends VisualNodeConfig {
  /** Also a constructor parameter: an initializer that sets it reaches the config (#1823). */
  gap?: number;
  main?: MainAlignValue;
  cross?: CrossAlignValue;
  wrap?: boolean;
  runGap?: number | null;
  padding?: EdgeInsetsValue;
  width?: SizeValue | number;
  height?: SizeValue | number;
  background?: ColorTokenValue | null;
  cornerRadius?: CornerRadii;
}

abstract class FlexNode extends VisualNode {
  gap: number;
  /** Spec S3 flow wrapping (children keep natural size; lines stack with runGap). */
  wrap = false;
  runGap?: number | null;
  main: MainAlignValue = 'start';
  /** Per-subclass default (Row=center, Column=stretch — spec A2), set by the BASE ctor: a derived
   * field initializer would run AFTER super() and silently overwrite the config's explicit value
   * (the ES2022 class-field order) — the exact hydration bug the e2e identity test caught. */
  cross: CrossAlignValue;
  padding: EdgeInsetsValue = new EdgeInsets();
  width?: SizeValue;
  height?: SizeValue;
  background?: ColorTokenValue | null;
  cornerRadius: CornerRadii = new CornerRadii();
  children: VisualChild[] = [];

  protected constructor(gap: number, defaultCross: CrossAlignValue, config?: FlexConfig) {
    super();
    this.gap = gap;
    this.cross = defaultCross;
    if (!config) return;
    const { width, height, ...rest } = config;
    Object.assign(this, rest);
    if (width !== undefined) this.width = SizeValue.from(width);
    if (height !== undefined) this.height = SizeValue.from(height);
  }

  add(child: VisualChild): void {
    this.children.push(child);
  }

  /** C# twin of `VisualNodeExtensions.With` — add a child and hand the container back. */
  with(child: VisualChild): this {
    this.children.push(child);
    return this;
  }
}

/** Mirror of the C# `Anchored` (wave 3): floating panel positioned relative to its anchor. */
export class Anchored extends VisualNode {
  readonly nodeKind = 'anchored';
  anchor: VisualChild;
  panel: VisualChild;
  // Transpiled C# enums arrive as camelCase STRINGS — the union documents the valid set.
  placement: AnchorPlacementValue | string = 'bottomStart';
  /** A point of the anchor's box where the panel's corner stands instead of an edge (#1531). */
  at: Point | null = null;
  gap = 4;
  open = false;
  onDismiss?: (() => void) | null;
  matchAnchorWidth = false;
  openOnHover = false;
  /** The panel DESCRIBES the anchor (the Tooltip contract) — role=tooltip + aria-describedby. */
  describesAnchor = false;
  /** What the panel IS ('none' | 'menu' | 'listbox') — the C# AnchorPanelRole twin. */
  panelRole = 'none';
  /** Which item row the keyboard is on (tree order, -1 = none) — aria-activedescendant. */
  activeIndex = -1;
  /** Paints the outside-tap scrim (mega-menu page veil) — a BoxStyle, like the C# ScrimStyle. */
  scrimStyle: BoxStyleValue | null = null;
  /** Open/close motion (C# twin): panel + scrim stay MOUNTED and glide between states. */
  motion: TransitionSpec | null = null;

  constructor(
    anchor: VisualChild,
    panel: VisualChild,
    config?: VisualNodeConfig & {
      // Also constructor parameters: an initializer that sets one reaches the config (#1823).
      anchor?: VisualChild;
      panel?: VisualChild;
      placement?: AnchorPlacementValue | string;
      at?: Point | null;
      gap?: number;
      open?: boolean;
      onDismiss?: (() => void) | null;
      matchAnchorWidth?: boolean;
      openOnHover?: boolean;
      describesAnchor?: boolean;
      panelRole?: string;
      activeIndex?: number;
      scrimStyle?: BoxStyleValue | null;
      motion?: TransitionSpec | null;
    },
  ) {
    super();
    this.anchor = anchor;
    this.panel = panel;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `Pinned` (spec S7): scroll-anchored chrome. */
/** Mirror of the C# `Draggable` — a continuous gesture whose rules travel with the node. */
export class Draggable extends VisualNode {
  readonly nodeKind = 'draggable';
  axis = 'vertical';
  min = 0;
  max = 0;
  restOffset = 0;
  /** Report a FRACTION of the surface's own extent, which only the client can measure. */
  normalized = false;
  /** Whether the subtree follows the finger, or the caller repaints it from `onMoved`. */
  follows = true;
  onReleased: ((offset: number) => void) | null;
  onMoved: ((offset: number) => void) | null = null;

  constructor(
    readonly child: VisualChild,
    onReleased: ((offset: number) => void) | null = null,
    config?: SingleChildNodeConfig & {
      axis?: string;
      min?: number;
      max?: number;
      restOffset?: number;
      normalized?: boolean;
      follows?: boolean;
      onMoved?: ((offset: number) => void) | null;
      // Also a constructor parameter — C# lets an initializer set it instead, and the transpiled
      // call then carries it in the config object.
      onReleased?: ((offset: number) => void) | null;
    },
  ) {
    super();
    this.onReleased = onReleased;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `SafeArea` — the system's own margins, which only the host knows. */
export class SafeArea extends VisualNode {
  readonly nodeKind = 'safeArea';
  extra: EdgeInsets | null = null;

  constructor(
    readonly child: VisualChild,
    readonly edges = 15,
    config?: SingleChildNodeConfig & { edges?: number; extra?: EdgeInsets | null },
  ) {
    super();
    if (config) Object.assign(this, config);
  }
}

export class Pinned extends VisualNode {
  /** C# `Pinned.ScrolledThreshold`: how far, in dp, a header's surface scrolls before its scrolled style applies. */
  static readonly ScrolledThreshold = 8;
  /** C# `Pinned.ScrolledBase`: what the scrolled style is laid over, the hairline along the bottom edge
   * (BorderSides.Bottom = 4). */
  static readonly ScrolledBase = { borderSides: 4 } as const;
  readonly nodeKind = 'pinned';
  float = false;
  scrolledStyle: StyleDiff | null = null;
  /** Spec S6: animates the swap into/out of `scrolledStyle` (null = snap). */
  transition: TransitionSpec | null = null;

  constructor(
    readonly child: VisualChild,
    readonly offset = 0,
    config?: SingleChildNodeConfig & {
      // Also constructor parameters: an initializer that sets one reaches the config (#1823).
      offset?: number;
      float?: boolean;
      scrolledStyle?: StyleDiff | null;
      transition?: TransitionSpec | null;
    },
  ) {
    super();
    if (config) Object.assign(this, config);
  }
}

interface AdaptiveConfig extends VisualNodeConfig {
  /** Custom thresholds in dp (default 600/840 — the spec size classes). */
  mediumFrom?: number;
  expandedFrom?: number;
}

/** Mirror of the C# `AdaptiveNode` (spec S6): up to three variants, switched at the node's own thresholds. */
export class AdaptiveNode extends VisualNode {
  readonly nodeKind = 'adaptive';
  mediumFrom = 600;
  expandedFrom = 840;

  constructor(
    readonly compact: VisualNode,
    readonly medium: VisualNode | null = null,
    readonly expanded: VisualNode | null = null,
    config?: AdaptiveConfig,
  ) {
    super();
    if (config) Object.assign(this, config);
  }

  /** The variant for a window `widthDp` wide, at this node's thresholds: the one every target holds and
   * draws, the gates showing it at the same widths (C# twin: `ResolveWidth`, #1465). */
  resolveWidth(widthDp: number): VisualNode {
    const index = this.resolveIndex(widthDp);
    return index === 2 ? this.expanded! : index === 1 ? this.medium! : this.compact;
  }

  /** Which arm a window `widthDp` wide shows, as its slot: 0 compact, 1 medium, 2 expanded. The arm stands
   * at that slot on every target, held alone or beside the others (C# twin: `ResolveIndex`, #1783). */
  resolveIndex(widthDp: number): number {
    if (this.expanded && widthDp >= this.expandedFrom) return 2;
    if (this.medium && widthDp >= this.mediumFrom) return 1;
    return 0;
  }
}

/**
 * Mirror of the C# `LayoutBuilder` (#1555): a child built for the room its box has. The box fills on
 * both axes; the browser measures the room it is given after the pass and hands it to `builder`.
 */
export class LayoutBuilder extends VisualNode {
  readonly nodeKind = 'layoutBuilder';

  constructor(
    readonly builder: (constraints: BoxConstraints) => VisualNode,
    config?: EqConfig,
  ) {
    super();
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `LayoutId` (#1556): the id a custom layout's delegate knows a child by, compared by value.
 */
export class LayoutId extends VisualNode {
  readonly nodeKind = 'layoutId';

  constructor(
    readonly id: unknown,
    public child: VisualChild,
    config?: EqConfig,
  ) {
    super();
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `CustomMultiChildLayout` (#1556): children laid out by a delegate the app writes in C#. The
 * box fills on both axes as a builder's does; the browser runs the delegate after the pass and places each child.
 */
export class CustomMultiChildLayout extends VisualNode {
  readonly nodeKind = 'customMultiChildLayout';
  readonly children: LayoutId[] = [];

  constructor(
    readonly delegate: MultiChildLayoutDelegate,
    config?: EqConfig,
  ) {
    super();
    if (config) Object.assign(this, config);
  }

  /** C# `Add`: a child is a `LayoutId`, and no two children carry one id. */
  add(child: VisualChild): void {
    if (!(child instanceof LayoutId))
      throw exception(
        'System.ArgumentException',
        `A child of a CustomMultiChildLayout is a LayoutId, and this one is a ${(child as VisualNode | null)?.nodeKind}: the delegate knows each child by the id it carries. (Parameter 'child')`,
      );
    for (const known of this.children)
      if (equals(known.id, child.id))
        throw exception(
          'System.ArgumentException',
          `Two children of a CustomMultiChildLayout carry the id '${String(child.id)}': a delegate knows each child by one id. (Parameter 'child')`,
        );
    this.children.push(child);
  }
}

/**
 * Mirror of the C# `CustomSingleChildLayout` (#1556): one child sized and placed by the app's delegate, laid out
 * as a custom layout of one through `multiChildDelegate`, over `laidOutChild`.
 */
export class CustomSingleChildLayout extends VisualNode {
  readonly nodeKind = 'customSingleChildLayout';
  readonly multiChildDelegate: MultiChildLayoutDelegate;
  readonly laidOutChild: LayoutId;

  constructor(
    readonly delegate: SingleChildLayoutDelegate,
    readonly child: VisualChild,
    config?: EqConfig,
  ) {
    super();
    this.multiChildDelegate = new SingleChildLayout(delegate);
    this.laidOutChild = new LayoutId(SingleChildLayout.childId, child);
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `GridTrack` statics. */
export class GridTrack {
  /** The narrowest an auto-fill track may be, in dp; 0 for every other track. */
  readonly min: number = 0;
  /** Whether this track repeats as often as it fits (`autoFill`). */
  readonly repeats: boolean = false;

  constructor(
    readonly kind: 'fixed' | 'fill' | 'hug',
    readonly value: number,
    config?: EqConfig,
  ) {
    if (config) Object.assign(this, config);
  }

  static fixed(dp: number): GridTrack {
    return new GridTrack('fixed', dp);
  }
  static flex(weight = 1): GridTrack {
    return new GridTrack('fill', weight);
  }
  static get auto(): GridTrack {
    return new GridTrack('hug', 0);
  }
  static repeat(count: number, track: GridTrack): GridTrack[] {
    return Array.from({ length: count }, () => track);
  }
  /** C# `GridTrack.AutoFill` twin: as many columns as fit `min`, sharing the rest by `weight`. */
  static autoFill(min: number, weight = 1): GridTrack {
    // The C# refusals, word for word: an infinite minimum or weight is `Infinitypx`/`Infinityfr`.
    if (!(min >= 1) || !Number.isFinite(min)) throw new RangeError('An auto-fill track needs a finite minimum of at least 1dp.');
    if (!(weight >= 1) || !Number.isFinite(weight)) throw new RangeError('An auto-fill track needs a finite weight of at least 1.');
    return new GridTrack('fill', weight, { min, repeats: true });
  }
}

interface GridConfig extends VisualNodeConfig {
  /** Also a constructor parameter: an initializer that sets it reaches the config (#1823). */
  gap?: number;
  rowGap?: number | null;
  padding?: EdgeInsetsValue;
  width?: SizeValue | number;
  height?: SizeValue | number;
}

/** Mirror of the C# `Grid` (spec S4). */
export class Grid extends VisualNode {
  readonly nodeKind = 'grid';
  columns: GridTrack[];
  gap: number;
  rowGap?: number | null;
  padding: EdgeInsetsValue = new EdgeInsets();
  width?: SizeValue;
  height?: SizeValue;
  children: VisualChild[] = [];

  constructor(columns: GridTrack[], gap = 0, rowGap: number | null = null, config?: GridConfig) {
    super();
    // The C# constructor's refusal, word for word: an auto-fill track is the whole column list.
    if (columns?.length > 1 && columns.some((c) => c.repeats))
      throw new Error(
        'An auto-fill track (GridTrack.AutoFill) is the grid\'s whole column list; it cannot stand beside another track.',
      );
    this.columns = columns;
    this.gap = gap;
    this.rowGap = rowGap;
    if (!config) return;
    const { width, height, ...rest } = config;
    Object.assign(this, rest);
    if (width !== undefined) this.width = SizeValue.from(width);
    if (height !== undefined) this.height = SizeValue.from(height);
  }

  add(child: VisualChild): void {
    this.children.push(child);
  }

  /** C# twin of `VisualNodeExtensions.With` — add a child and hand the container back. */
  with(child: VisualChild): this {
    this.children.push(child);
    return this;
  }
}

/**
 * Two shapes, on purpose. The C# constructor takes the layout knobs as PARAMETERS (a declarative
 * author has no `new` and so no object initializer), and transpiled code calls it positionally:
 * `new Row(12, 'spaceBetween')`. Hand-written runtime code has always passed a config object.
 * The second argument tells them apart — a string is the main alignment, an object is the config.
 * Without this the transpiled string landed in `Object.assign` and did nothing at all, which is the
 * worst way for the two sides to disagree: silently.
 */
function flexArgs(
  mainOrConfig: string | FlexConfig | undefined,
  cross: string | undefined,
  wrap: boolean | undefined,
  runGap: number | null | undefined,
  padding: EdgeInsetsValue | null | undefined,
  config: FlexConfig | undefined,
): FlexConfig | undefined {
  if (typeof mainOrConfig === 'object' && mainOrConfig !== null) return mainOrConfig;
  const merged: FlexConfig = {};
  // `string`, not the literal union, and for the same reason `Stack.align` is: these positions are
  // fed by transpiled C# enums, which cross as plain strings. Hand-written callers keep their
  // checking through the config object, whose fields ARE narrow.
  if (mainOrConfig !== undefined) merged.main = mainOrConfig as MainAlignValue;
  if (cross !== undefined) merged.cross = cross as CrossAlignValue;
  if (wrap !== undefined) merged.wrap = wrap;
  if (runGap !== undefined && runGap !== null) merged.runGap = runGap;
  if (padding !== undefined && padding !== null) merged.padding = padding;
  // The object initializer runs AFTER the constructor in C# — `new Row(12) { Cross = … }` — so it
  // wins here too. eqc emits it as this trailing argument, past every constructor parameter.
  return config ? { ...merged, ...config } : merged;
}

export class Row extends FlexNode {
  readonly nodeKind = 'row';

  constructor(
    gap = 0,
    main?: string | FlexConfig,
    cross?: string,
    wrap?: boolean,
    runGap?: number | null,
    padding?: EdgeInsetsValue | null,
    config?: FlexConfig,
  ) {
    super(gap, 'center', flexArgs(main, cross, wrap, runGap, padding, config));
  }
}

export class Column extends FlexNode {
  readonly nodeKind = 'column';

  constructor(
    gap = 0,
    main?: string | FlexConfig,
    cross?: string,
    wrap?: boolean,
    runGap?: number | null,
    padding?: EdgeInsetsValue | null,
    config?: FlexConfig,
  ) {
    super(gap, 'stretch', flexArgs(main, cross, wrap, runGap, padding, config));
  }
}

/**
 * A heading level as the C# `Text` accepts it — 1 to 6, or 0 for text that is not a heading.
 * Throws where C# throws, because whoever builds a Text is CODE and a wrong level is a bug in it.
 * The lowering is the other half and behaves differently on purpose: it reads plain objects that
 * may predate the field, so it degrades rather than taking the page down.
 */
function level(value: number): number {
  if (!Number.isInteger(value) || value < 0 || value > 6) {
    throw new RangeError(
      `Heading level ${value} is not 1 to 6 — HTML has six, and 0 is text that is not a heading.`,
    );
  }
  return value;
}

interface TextConfig extends VisualNodeConfig {
  /** Also constructor parameters: an initializer that sets one reaches the config (#1823). */
  content?: string;
  role?: string;
  color?: ColorTokenValue | null;
  maxLines?: number;
  styleOverride?: TypeStyleValue | null;
  /** 1..6, or 0 for text that is not part of the outline. */
  headingLevel?: number;
  mono?: boolean;
  /** The SLANTED cut for the whole paragraph (C# `Text.Italic`). */
  italic?: boolean;
  /** Tabular figures (tnum) — a changing number must not shift its row. */
  tabular?: boolean;
  /** Drawn and never read (C# `Text.ExcludeFromSemantics`). */
  excludeFromSemantics?: boolean;
  spans?: import('./nodes').TextRunValue[] | null;
  /** Fills the glyphs with a gradient instead of `color` (background-clip: text). */
  gradient?: LinearGradient | null;
  /** Line alignment within the paragraph ('start' | 'center' | 'end'). */
  align?: string;
  /** Spec S6: animates color changes (the design's transition-colors). */
  transition?: TransitionSpec | null;
}

export class Text extends VisualNode {
  readonly nodeKind = 'text';
  content: string;
  /** Null takes the role of the box around it, and `bodyL` where none states one (C# `Text.Role`, #1577). */
  role: string | null;
  color: ColorTokenValue | null;
  /** Null takes the box's line limit, and none where none states one. */
  maxLines: number | null;
  styleOverride: TypeStyleValue | null = null;
  gradient: LinearGradient | null = null;
  /** Null takes the box's alignment, and the start where none states one. */
  align: string | null = null;
  mono = false;
  /** The SLANTED cut for the whole paragraph (C# `Text.Italic`). */
  italic = false;
  tabular = false;
  /** Drawn and never read (C# `Text.ExcludeFromSemantics`). */
  excludeFromSemantics = false;
  spans: import('./nodes').TextRunValue[] | null = null;
  /** Spec S6: animates color changes (the design's transition-colors). */
  transition: TransitionSpec | null = null;
  /** Where this text sits in the document's OUTLINE — 1..6, 0 for text that is not a heading. */
  headingLevel = 0;

  /**
   * Two shapes, like the flex containers: transpiled C# passes the knobs positionally, hand-written
   * runtime code passes a config object, and the object initializer arrives LAST because that is
   * where C# runs it — so it wins over any parameter it repeats.
   */
  constructor(
    content: string,
    role: string | null = null,
    color: ColorTokenValue | null = null,
    maxLines: number | null = null,
    align?: string | null | TextConfig,
    mono?: boolean,
    tabular?: boolean,
    styleOverride?: TypeStyleValue | null,
    headingLevel?: number,
    config?: TextConfig,
  ) {
    super();
    this.content = content;
    this.role = role;
    this.color = color;
    this.maxLines = maxLines;
    if (typeof align === 'object' && align !== null) {
      Object.assign(this, align);
    } else {
      if (align !== undefined) this.align = align;
      if (mono !== undefined) this.mono = mono;
      if (tabular !== undefined) this.tabular = tabular;
      if (styleOverride !== undefined && styleOverride !== null) this.styleOverride = styleOverride;
      if (headingLevel !== undefined) this.headingLevel = headingLevel;
      if (config) Object.assign(this, config);
    }
    // LAST, after every path that can write the field — the positional argument, the config in
    // the align slot, and the config in the trailing slot, which the object initializer of the C#
    // side becomes. Checking any earlier only guards the writes that came before it, which is the
    // bug this line replaced: a trailing `{ headingLevel: 7 }` overwrote a validated value.
    this.headingLevel = level(this.headingLevel);
  }

  /**
   * The paragraph as plain text: its content, or its runs joined (C# `Text.PlainContent`). A text built from runs
   * keeps its words in them and an empty content, so a component that asks what a text says reads this, as a field
   * asking whether its title or its error says anything does (#1609).
   */
  get plainContent(): string {
    return this.spans && this.spans.length > 0 ? this.spans.map((run) => run.content).join('') : this.content;
  }
}

interface PressableConfig extends SingleChildNodeConfig {
  /** Also a constructor parameter: an initializer that sets it reaches the config (#1823). */
  onPressed?: (() => void) | null;
  disabled?: boolean;
  label?: string | null;
  /** Selection for a toggling/picking button — lowers to aria-pressed. */
  selected?: boolean | null;
  /** Partly selected — checkbox role only; wins over selected. */
  mixed?: boolean;
  /** Controls a disclosure, and whether it is open — lowers to aria-expanded. */
  expanded?: boolean | null;
  /** §10 initial focus — the trap prefers this pressable when it opens. */
  initialFocus?: boolean;
  /** False: a press leaves the keyboard where it is (Flutter's canRequestFocus). */
  canRequestFocus?: boolean;
  /** Composite-item role — the C# initializer `{ Role = PressableRole.Radio }` lands here. */
  role?: string;
  /** Where a tree item stands — level, position in its set, the set's size (C# `TreePlace`). */
  treePlace?: TreePlace | null;
}

export class Pressable extends VisualNode {
  readonly nodeKind = 'pressable';
  child: VisualChild;
  onPressed: (() => void) | null;
  disabled = false;
  label: string | null = null;
  selected: boolean | null = null;
  /** Partly selected — checkbox role only; wins over selected. */
  mixed = false;
  /** Controls a disclosure, and whether it is open — lowers to aria-expanded. */
  expanded: boolean | null = null;
  /** §10 initial focus: when a trap opens around this pressable, focus lands here first. */
  initialFocus = false;
  /** False: a press leaves the keyboard where it is, and the pressable leaves the Tab order. */
  canRequestFocus = true;
  role = 'button';
  /** Where a tree item stands (C# `Pressable.TreePlace`), or null. */
  treePlace: TreePlace | null = null;

  constructor(child: VisualChild, onPressed: (() => void) | null = null, config?: PressableConfig) {
    super();
    this.child = child;
    this.onPressed = onPressed;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `CodeSurface` — an editable code surface: the child draws the lines, this adds the
 * carets, the selection and a keyboard. It carries the MODEL, not a copy of its state, because the
 * model is the one thing that has to outlive the rebuild each keystroke causes.
 */
export class CodeSurface extends VisualNode {
  readonly nodeKind = 'codeSurface';
  child: VisualChild;
  model: unknown;
  onChanged: (() => void) | null = null;
  label: string | null = null;
  autofocus = false;
  /** What the surface offers at its caret (C# `CodeSurface.Options`), over the code, at `optionsOrigin`. */
  options: VisualChild | null = null;
  /** Where the options stand, in the surface's coordinates. */
  optionsOrigin: Point = Point.zero;
  /** The option row the keyboard is on, in tree order over the options' option rows, or -1. */
  highlightedOption = -1;
  /** What the surface explains over its code (C# `CodeSurface.Notes`): each at its start and top, in
   * the surface's coordinates, over the code and its carets, taking the pointer. */
  notes: readonly VisualChild[] = [];

  constructor(child: VisualChild, model: unknown, config?: EqConfig) {
    super();
    this.child = child;
    this.model = model;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `SheetSurface`: the grid its child draws, plus Excel's keyboard, pointer and
 * clipboard, every one of which goes to the model (the C# `ISheetSurfaceModel`), the engine both
 * targets share. The child draws the band, the ring and the draft, so the node adds no pixels.
 */
export class SheetSurface extends VisualNode {
  readonly nodeKind = 'sheetSurface';
  child: VisualChild;
  model: unknown;
  onChanged: (() => void) | null = null;
  label: string | null = null;
  /** What the grid says now, published as a polite announcement (C# `SheetSurface.Announcement`). */
  announcement = '';

  constructor(child: VisualChild, model: unknown, config?: EqConfig) {
    super();
    this.child = child;
    this.model = model;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `TableSpans`: one axis of a table, a class the transpiled axes extend
 * (`UniformTableSpans`, `SparseTableSpans`, the spreadsheet's), a class rather than an interface because
 * a component takes it as data and never from the container.
 */
export abstract class TableSpans {
  abstract readonly count: number;
  abstract readonly total: number;
  abstract extentOf(index: number): number;
  abstract offsetOf(index: number): number;
  abstract indexAt(offset: number): number;
}

/**
 * Mirror of the C# `TableViewCell`: what its child draws, over the rows and columns it covers. Its key
 * is its position (`row:column`), so a cell that stays in view keeps its element while the window
 * moves; a mark carries none of its own, because two of them can start at one cell, and one that glides
 * (`glide`, C# `TableViewCell.Glide`) is given one.
 */
export class TableViewCell extends VisualNode {
  readonly nodeKind = 'tableViewCell';
  child: VisualChild;
  readonly row: number;
  readonly column: number;
  readonly mark: boolean;
  rows = 1;
  columns = 1;
  /** How a keyed mark moves to another range, or null to stand where it is at once. */
  glide: { durationMs: number; curve: { x1: number; y1: number; x2: number; y2: number } } | null = null;
  /** What the cell is in a table or a grid (C# `TableViewCell.Role`). */
  role: TableCellRoleValue = 'cell';
  /** In a grid, whether the cell is in the selection. */
  selected = false;
  /** In a grid, whether the cell is the current one. */
  current = false;

  constructor(row: number, column: number, child: VisualChild, mark = false, config?: EqConfig) {
    super();
    this.row = row;
    this.column = column;
    this.child = child;
    this.mark = mark;
    if (!mark) this.key = row + ':' + column;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `TableViewport`: a window onto a grid larger than any screen, its leading rows and
 * columns pinned, the cells it is handed placed by the extents of its rows and columns and moved by the
 * scroll model it carries (the C# `ITableScrollModel`, a transpiled class the component above owns).
 */
export class TableViewport extends VisualNode {
  readonly nodeKind = 'tableViewport';
  readonly rows: unknown;
  readonly columns: unknown;
  readonly scroll: unknown;
  pinnedRows = 0;
  pinnedColumns = 0;
  width?: SizeValue;
  height?: SizeValue;
  request: TableScrollRequest | null = null;
  onScrolled: ((offset: TableOffset) => void) | null = null;
  onViewportChanged: ((viewport: Size) => void) | null = null;
  label: string | null = null;
  /** False: no Tab stop of its own and no keys, the composing component keeps the keyboard. */
  canRequestFocus = true;
  /** What the viewport is to a reader (C# `TableViewport.Role`). */
  role: TableRoleValue = 'group';
  readonly cells: TableViewCell[] = [];

  constructor(rows: unknown, columns: unknown, scroll: unknown, config?: EqConfig) {
    super();
    this.rows = rows;
    this.columns = columns;
    this.scroll = scroll;
    if (config) Object.assign(this, config);
    if (config?.width !== undefined) this.width = SizeValue.from(config.width as SizeValue | number);
    if (config?.height !== undefined) this.height = SizeValue.from(config.height as SizeValue | number);
  }

  add(cell: TableViewCell): void {
    this.cells.push(cell);
  }
}

/**
 * Draws its subtree AS IF it were hovered, pressed or focused (the C# `Simulated`).
 *
 * The states are the C# `SimulatedState` flags by value: Hovered 1, Pressed 2, Focused 4. Nothing
 * is invoked and no state is entered — a simulated press is a picture of a press.
 */
export class Simulated extends VisualNode {
  readonly nodeKind = 'simulated';
  state: number;
  child: VisualChild;

  constructor(state: number, child: VisualChild, config?: EqConfig) {
    super();
    this.state = state;
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/**
 * Draws an overlay WHERE IT STANDS (the C# `InFlow`): the surface, without the scrim, the
 * viewport-sized layer, the portal and the Escape binding that normally carry it.
 */
/**
 * A value for a subtree (the C# `InheritedComponent`, after Flutter's `InheritedWidget`): an app
 * subclasses it with the value it holds, and a component below reads it through its context
 * (`context.dependOn(Score)`, which eqc writes with the type's twin, #1395). It draws its child alone.
 */
export abstract class InheritedComponent extends VisualNode {
  readonly nodeKind = 'inherited';
  child: VisualChild;

  constructor(child: VisualChild, config?: EqConfig) {
    super();
    this.child = child;
    if (config) Object.assign(this, config);
  }

  /**
   * Whether the components that depend on this value rebuild when a new one replaces `old`. Public,
   * as eqc writes C#'s `protected internal`: an app's override arrives without a modifier, and the
   * element engine's `InheritedElement` asks it.
   */
  abstract updateShouldNotify(old: InheritedComponent): boolean;
}

/**
 * A theme for a subtree (the C# `Theme`, after Flutter's `Theme`): the vocabulary's own inherited value.
 * A component below it reads `context.theme` as this node's `value`, and builds again when a new one
 * replaces it; a component with none above it reads its frame's (#1395).
 */
export class Theme extends InheritedComponent {
  readonly value: AppTheme;

  constructor(value: AppTheme, child: VisualChild, config?: EqConfig) {
    super(child, config);
    this.value = value;
  }

  updateShouldNotify(old: InheritedComponent): boolean {
    return (old as Theme).value !== this.value;
  }
}
// The context finds it by its class, which it cannot import: this module imports the context.
registerThemeNode(Theme);

/**
 * The direction a subtree reads in (the C# `Directionality`, after Flutter's `Directionality`): a
 * component below it reads `context.textDirection` as this node's `direction`, and builds again when a
 * new one replaces it; one with none above it reads its UI culture's. The lowering writes it as `dir`
 * on its child's own element, so a start and an end mirror under it.
 */
export class Directionality extends InheritedComponent {
  readonly direction: TextDirectionValue;

  constructor(direction: TextDirectionValue, child: VisualChild, config?: EqConfig) {
    super(child, config);
    this.direction = direction;
  }

  updateShouldNotify(old: InheritedComponent): boolean {
    return (old as Directionality).direction !== this.direction;
  }
}
// The context and the lowering find it by its class, which neither can import: this module imports both.
registerDirectionalityNode(Directionality);

export class InFlow extends VisualNode {
  readonly nodeKind = 'inFlow';
  child: VisualChild;

  constructor(child: VisualChild, config?: EqConfig) {
    super();
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/**
 * Tells you when its child is ON SCREEN (the C# `InView`). An IntersectionObserver, not a scroll
 * listener — see in-view.ts for why that matters on a page watching thirty headings.
 */
export class InView extends VisualNode {
  readonly nodeKind = 'inView';
  child: VisualChild;
  onChanged: (visible: boolean) => void;
  threshold = 0;

  constructor(child: VisualChild, onChanged: (visible: boolean) => void, config?: EqConfig) {
    super();
    this.child = child;
    this.onChanged = onChanged;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `Hoverable` — pointer-presence callback (S5 programmable hover). */
export class Hoverable extends VisualNode {
  readonly nodeKind = 'hoverable';
  child: VisualChild;
  onChanged: (entered: boolean) => void;

  constructor(child: VisualChild, onChanged: (entered: boolean) => void, config?: EqConfig) {
    super();
    this.child = child;
    this.onChanged = onChanged;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `DropTarget` — an area a person drops files onto. */
export class DropTarget extends VisualNode {
  readonly nodeKind = 'dropTarget';
  child: VisualChild;
  onDropped: (files: PickedFile[]) => void;
  /** true while files are carried over the area, false when they leave or land. */
  onDragOverChanged: ((over: boolean) => void) | null = null;
  /** A disabled area takes nothing, and says so. */
  enabled = true;

  constructor(child: VisualChild, onDropped: (files: PickedFile[]) => void, config?: EqConfig) {
    super();
    this.child = child;
    this.onDropped = onDropped;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `ContextTarget` (#1531): what a person can ask the menu of. */
export class ContextTarget extends VisualNode {
  readonly nodeKind = 'contextTarget';
  child: VisualChild;
  /** Where in the target's box the menu was asked for; `at` is null when the keyboard asked. */
  onRequested: (request: ContextRequest) => void;
  /** A disabled target answers nothing, and no target around it answers in its place. */
  enabled = true;

  constructor(child: VisualChild, onRequested: (request: ContextRequest) => void, config?: EqConfig) {
    super();
    this.child = child;
    this.onRequested = onRequested;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `Listener` (#1562): any subtree hears the raw pointer, in its own coordinates, where its
 * `behavior` says it is hit.
 */
export class Listener extends VisualNode {
  readonly nodeKind = 'listener';
  child: VisualChild;
  onPointerDown: ((event: PointerEvent) => void) | null = null;
  onPointerMove: ((event: PointerEvent) => void) | null = null;
  onPointerUp: ((event: PointerEvent) => void) | null = null;
  onPointerCancel: ((event: PointerEvent) => void) | null = null;
  onPointerHover: ((event: PointerEvent) => void) | null = null;
  onPointerScroll: ((event: PointerEvent) => void) | null = null;
  behavior: HitTestBehaviorValue = 'deferToChild';

  constructor(child: VisualChild, config?: EqConfig) {
    super();
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `Sortable` (#1535): a list whose items a pointer puts in order, taking the items of
 * the lists of its group. */
export class Sortable extends VisualNode {
  readonly nodeKind = 'sortable';
  child: VisualChild;
  id: string;
  onDropped: (drop: SortDrop) => void;
  announcements: SortAnnouncementsValue | null;
  /** The look of an item carried from this list, over the theme's (C# `Sortable.Style`, #1602). */
  style: SortableTheme | null;
  group = '';
  axis = 'vertical';
  nests = false;
  /** How far across the axis one depth of the items is indented; above 0 the items have depths (C# `Sortable.Indent`, #1594). */
  indent = 0;
  label = '';
  onHovered: ((drop: SortDrop | null) => void) | null = null;
  accepts: ((drop: SortDrop) => boolean) | null = null;
  enabled = true;

  constructor(
    child: VisualChild,
    id: string,
    onDropped: (drop: SortDrop) => void,
    announcements: SortAnnouncementsValue | null = null,
    style: SortableTheme | null = null,
    config?: EqConfig,
  ) {
    super();
    this.child = child;
    this.id = id;
    this.onDropped = onDropped;
    this.announcements = announcements;
    this.style = style;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `SortableItem` (#1535): one item a pointer picks up, named by its id. */
export class SortableItem extends VisualNode {
  readonly nodeKind = 'sortableItem';
  child: VisualChild;
  id: string;
  enabled = true;
  /** The name the keyboard's steps say. C# twin: `SortableItem.Name`. */
  name = '';
  /** The item's depth in a list whose items have depths. C# twin: `SortableItem.Depth` (#1594). */
  depth = 0;

  constructor(child: VisualChild, id: string, config?: EqConfig) {
    super();
    this.child = child;
    this.id = id;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `DropZone` (#2117): an area items are carried over and dropped on wherever in it, taking the items
 * of the zones of its group. */
export class DropZone extends VisualNode {
  readonly nodeKind = 'dropZone';
  child: VisualChild;
  id: string;
  onDropped: (drop: ZoneDrop) => void;
  announcements: ZoneAnnouncementsValue | null;
  group = '';
  /** The app's steps, across and down. C# twin: `DropZone.Step`. */
  step: Size = new Size(0, 0);
  onHovered: ((drop: ZoneDrop | null) => void) | null = null;
  accepts: ((drop: ZoneDrop) => boolean) | null = null;
  describes: ((drop: ZoneDrop) => string) | null = null;
  label = '';
  enabled = true;

  constructor(
    child: VisualChild,
    id: string,
    onDropped: (drop: ZoneDrop) => void,
    announcements: ZoneAnnouncementsValue | null = null,
    config?: EqConfig,
  ) {
    super();
    this.child = child;
    this.id = id;
    this.onDropped = onDropped;
    this.announcements = announcements;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `DragItem` (#2117): one item carried over a zone, named by its id. */
export class DragItem extends VisualNode {
  readonly nodeKind = 'dragItem';
  child: VisualChild;
  id: string;
  enabled = true;
  /** The name the keyboard's steps say. C# twin: `DragItem.Name`. */
  name = '';

  constructor(child: VisualChild, id: string, config?: EqConfig) {
    super();
    this.child = child;
    this.id = id;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `Overlay` (Phase C): the viewport layer above the page. */
export class Overlay extends VisualNode {
  readonly nodeKind = 'overlay';
  child: VisualChild;
  /** False = non-modal layer (toasts): pointer passes through except the layer's pressables. */
  modal = true;
  /** The dialog's accessible NAME (aria-label) — a Dialog passes its title. */
  label: string | null = null;
  /** An ALERT dialog (destructive confirm) — role="alertdialog". */
  alert = false;
  /** Visibility while `motion` is set — a closed layer stays mounted and animates out. */
  open = true;
  /** Open/close motion: the layer stays mounted in both states and fades between them. */
  motion: TransitionSpec | null = null;

  constructor(
    child: VisualChild,
    config?: SingleChildNodeConfig & {
      modal?: boolean;
      label?: string | null;
      alert?: boolean;
      open?: boolean;
      motion?: TransitionSpec | null;
    },
  ) {
    super();
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/** Spec §06 enter motion: the wrapped subtree animates in on first appearance ('fade' | 'slideUp').
 * Layout-transparent — the web lowering rides the animation class on the child's own root. */
export class Presence extends VisualNode {
  readonly nodeKind = 'presence';
  child: VisualChild;
  enter: string;

  constructor(child: VisualChild, enter = 'fade', config?: EqConfig) {
    super();
    this.child = child;
    this.enter = enter;
    if (config) Object.assign(this, config);
  }
}

/** Navigation semantics: the child becomes a link to destination — the child owns all visuals. */
export class Link extends VisualNode {
  readonly nodeKind = 'link';
  destination: string;
  child: VisualChild;
  label: string | null = null;
  /** Keeps the reader where they are instead of starting the new page at its top (C# twin). */
  keepsPosition = false;
  /** This link points at the page the reader is ON — aria-current="page" (C# twin). */
  current = false;
  /** Opens the destination beside the page, in a new tab (C# twin, #941). */
  opensBeside = false;

  constructor(
    destination: string,
    child: VisualChild,
    config?: SingleChildNodeConfig & { destination?: string; label?: string | null; keepsPosition?: boolean; current?: boolean; opensBeside?: boolean },
  ) {
    super();
    this.destination = destination;
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/** Gestures v2: vertical drag-to-dismiss (the sheet contract) — release past the threshold fires
 * onDismiss; short of it, the pointer-capture controller glides the subtree back. */
export class DragDismiss extends VisualNode {
  readonly nodeKind = 'dragDismiss';
  static readonly thresholdDp = 96;
  child: VisualChild;
  onDismiss: (() => void) | null;

  constructor(child: VisualChild, onDismiss: (() => void) | null = null, config?: EqConfig) {
    super();
    this.child = child;
    this.onDismiss = onDismiss;
    if (config) Object.assign(this, config);
  }
}

interface TextEntryConfig extends VisualNodeConfig {
  /** Also constructor parameters: an initializer that sets one reaches the config (#1823). */
  value?: string;
  onChanged?: ((value: string) => void) | null;
  placeholder?: string | null;
  /** The accessible name (aria-label) — the C# initializer `{ Label = … }` lands here. */
  label?: string | null;
  /** The accessible description (helper/error caption) — `{ Description = … }` lands here. */
  description?: string | null;
  /** The value fails validation — `{ Invalid = … }` lands here. */
  invalid?: boolean;
  onSubmit?: (() => void) | null;
  onFocusChanged?: ((focused: boolean) => void) | null;
  disabled?: boolean;
  obscure?: boolean;
  /** What the field takes (C# `Kind`). */
  kind?: TextEntryKindValue;
  /** The rule every edit passes through (C# `Formatter`). */
  formatter?: ITextInputFormatter | null;
  role?: string;
  /** Takes focus on mount (the command-palette contract). */
  autofocus?: boolean;
  /** Selects all of the text whenever the entry takes the keyboard (C# `SelectOnFocus`). */
  selectOnFocus?: boolean;
  /** Line count: 1 (default) is single-line; more makes it a textarea that tall. */
  lines?: number;
}

/** Mirror of the C# `TextEntry` (spec B9/B10): the browser owns caret/IME; >1 line is a textarea. */
export class TextEntry extends VisualNode {
  readonly nodeKind = 'textEntry';
  value: string;
  onChanged: ((value: string) => void) | null;
  placeholder: string | null = null;
  /** The accessible name (aria-label web / AX label native) — a placeholder is only a hint. */
  label: string | null = null;
  /** The accessible description (helper/error caption) — associated and announced on web. */
  description: string | null = null;
  /** The value fails validation — surfaced as aria-invalid, never worded into the name. */
  invalid = false;
  onSubmit: (() => void) | null = null;
  onFocusChanged: ((focused: boolean) => void) | null = null;
  disabled = false;
  obscure = false;
  /** What the field takes: its keyboard, its autofill, and that a value is no prose. */
  kind: TextEntryKindValue = 'text';
  /** The rule every edit passes through before it lands (#1966); null takes edits as made. */
  formatter: ITextInputFormatter | null = null;
  role = 'bodyL';
  autofocus = false;
  selectOnFocus = false;
  lines = 1;

  constructor(
    value: string,
    onChanged: ((value: string) => void) | null = null,
    config?: TextEntryConfig,
  ) {
    super();
    this.value = value;
    this.onChanged = onChanged;
    if (config) Object.assign(this, config);
  }
}

interface LinearGradientConfig {
  /** Also constructor parameters: an initializer that sets one reaches the config (#1823). */
  from?: ColorTokenValue;
  to?: ColorTokenValue;
  direction?: string;
  via?: ColorTokenValue | null;
  viaPosition?: number;
}

/** Mirror of the C# `KeyChord` record struct: a DOM key name + [Flags] KeyModifiers (numeric). */
export class KeyChord {
  key: string;
  modifiers: number;

  constructor(key: string, modifiers = 0, config?: EqConfig) {
    this.key = key;
    this.modifiers = modifiers;
    if (config) Object.assign(this, config);
  }

  /** C# twin: `KeyChord.Command("k")` — ⌘K on Apple, Ctrl+K elsewhere. */
  static command(key: string): KeyChord {
    return new KeyChord(key, KeyModifiers.command);
  }

  static readonly escape = new KeyChord('Escape');
  static readonly enter = new KeyChord('Enter');
  static readonly arrowUp = new KeyChord('ArrowUp');
  static readonly arrowDown = new KeyChord('ArrowDown');
}

/** Mirror of the C# `[Flags] KeyModifiers` (numeric, like every flags enum). */
export const KeyModifiers = {
  none: 0,
  shift: 1,
  alt: 2,
  /** ⌘ on Apple, Ctrl elsewhere — the platform command key. */
  command: 4,
  control: 8,
} as const;

/**
 * Mirror of the C# `RawGestureDetector` (#1563): gestures of the app's own over any subtree, each factory making a
 * recognizer the detector keeps across rebuilds; `behavior` says where it is hit, as a listener's does.
 */
export class RawGestureDetector extends VisualNode {
  readonly nodeKind = 'rawGestureDetector';
  child: VisualChild;
  gestures: readonly GestureRecognizerFactory[];
  behavior: HitTestBehaviorValue = 'deferToChild';

  constructor(child: VisualChild, gestures: readonly GestureRecognizerFactory[], config?: EqConfig) {
    super();
    this.child = child;
    this.gestures = gestures;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `Focus` (#1897): the focus of any subtree, held by a `FocusNode` the app keeps; the realizer keeps
 * one at the position for a `Focus` given none. `canRequestFocus` and `skipTraversal` are written onto the node at every
 * build when given.
 */
export class Focus extends VisualNode {
  readonly nodeKind = 'focus';
  child: VisualChild;
  focusNode: FocusNode | null;
  autofocus: boolean;
  onFocusChange: ((hasFocus: boolean) => void) | null;
  canRequestFocus: boolean | null;
  skipTraversal: boolean | null;

  constructor(
    child: VisualChild,
    focusNode: FocusNode | null = null,
    autofocus = false,
    onFocusChange: ((hasFocus: boolean) => void) | null = null,
    canRequestFocus: boolean | null = null,
    skipTraversal: boolean | null = null,
    config?: EqConfig,
  ) {
    super();
    this.child = child;
    this.focusNode = focusNode;
    this.autofocus = autofocus;
    this.onFocusChange = onFocusChange;
    this.canRequestFocus = canRequestFocus;
    this.skipTraversal = skipTraversal;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `FocusScope` (#1897): a group of stops the focus walks inside, held by a `FocusScopeNode`;
 * `traversalEdgeBehavior` is written onto the scope at every build when given.
 */
export class FocusScope extends VisualNode {
  readonly nodeKind = 'focusScope';
  child: VisualChild;
  node: FocusScopeNode | null;
  autofocus: boolean;
  onFocusChange: ((hasFocus: boolean) => void) | null;
  traversalEdgeBehavior: TraversalEdgeBehaviorValue | null;

  constructor(
    child: VisualChild,
    node: FocusScopeNode | null = null,
    autofocus = false,
    onFocusChange: ((hasFocus: boolean) => void) | null = null,
    traversalEdgeBehavior: TraversalEdgeBehaviorValue | null = null,
    config?: EqConfig,
  ) {
    super();
    this.child = child;
    this.node = node;
    this.autofocus = autofocus;
    this.onFocusChange = onFocusChange;
    this.traversalEdgeBehavior = traversalEdgeBehavior;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `[Flags] PointerButtons` (#1562): Flutter's constants, which are also the DOM's `buttons`. */
export const PointerButtons = {
  none: 0,
  primary: 1,
  secondary: 2,
  middle: 4,
  back: 8,
  forward: 16,
} as const;

/** Mirror of the C# `Shortcut` (spec S8): a chord that is live while this subtree is mounted. */
export class Shortcut extends VisualNode {
  readonly nodeKind = 'shortcut';
  child: VisualChild;
  chord: KeyChord;
  onPressed: (() => void) | null;
  /** Only while the keyboard focus is inside this subtree: a component's own chord. */
  focusScoped = false;
  /** Whether the chord answers at all (C# `Shortcut.Enabled`): off, it stays in the tree and the key
   * goes on to whatever else would take it. */
  enabled = true;

  constructor(
    child: VisualChild,
    chord: KeyChord,
    onPressed: (() => void) | null = null,
    config?: EqConfig,
  ) {
    super();
    this.child = child;
    this.chord = chord;
    this.onPressed = onPressed;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `LinearGradient` record: two token stops on a straight axis (engine fence),
 * plus the optional `via` midpoint (the design system's from/via/to triple). */
export class LinearGradient {
  from: ColorTokenValue;
  to: ColorTokenValue;
  direction: string;
  via: ColorTokenValue | null = null;
  viaPosition = 0.5;

  constructor(
    from: ColorTokenValue,
    to: ColorTokenValue,
    direction = 'toRight',
    config?: LinearGradientConfig,
  ) {
    this.from = from;
    this.to = to;
    this.direction = direction;
    if (config) Object.assign(this, config);
  }
}

interface TransitionSpecConfig {
  /** Also constructor parameters: an initializer that sets one reaches the config (#1823). */
  channels?: number;
  durationMs?: number;
  delayMs?: number;
  easing?: CurveValue;
}

/**
 * C# twin of `CuratedIcons` (Primitives): the curated glyph set behind the `Icons` enum. An enum
 * member lowers to its camelCase name, so resolving one is a lookup in the generated catalogue.
 */
export const CuratedIcons = {
  resolve(glyph: string): IconGlyph {
    return new IconGlyph(glyph, iconPaths[glyph] ?? '', 'fill', '0 0 24 24', 2, false, iconsMatchingTextDirection.has(glyph));
  },
};

/** Mirror of the C# `TransitionSpec` record struct (spec S6): which channels glide, for how long,
 * along which bezier. `easing` is the curve's own data, as the generated `Curve` exports a preset. */
export class TransitionSpec {
  channels: number;
  durationMs: number;
  delayMs: number;
  easing: CurveValue = Curve.standard;

  constructor(
    channels: number,
    durationMs: number = Motion.baseMs,
    delayMs = 0,
    config?: TransitionSpecConfig,
  ) {
    this.channels = channels;
    this.durationMs = durationMs;
    this.delayMs = delayMs;
    if (config) Object.assign(this, config);
  }

  /** C# twin: `TransitionSpec.Of(channels, Motion.Press)` — a NAMED role, duration AND curve. */
  static of(channels: number, motion: MotionSpec): TransitionSpec {
    return new TransitionSpec(channels, motion.durationMs, 0, { easing: motion.curve });
  }

  /** C# twin: `TransitionSpec.Colors()` — the ubiquitous hover-tint glide (fast feedback). */
  static colors(durationMs: number = Motion.fastMs): TransitionSpec {
    return new TransitionSpec(StyleChannels.colors, durationMs);
  }

  /** C# twin: `TransitionSpec.All(200)`. */
  static all(durationMs: number = Motion.baseMs): TransitionSpec {
    return new TransitionSpec(StyleChannels.all, durationMs);
  }
}

/** Mirror of the C# `RadialGradient`: two-stop elliptical spotlight; center in box fractions. */
export class RadialGradient {
  constructor(
    readonly from: ColorTokenValue,
    readonly to: ColorTokenValue,
    readonly centerX: number,
    readonly centerY: number,
    readonly radiusX: number,
    readonly radiusY: number,
    config?: EqConfig,
  ) {
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `Pattern` (#1937): repeating artwork a box paints behind its content, one layer of
 * `BoxStyle.patterns`. A CLOSED set — a grid, a drawing tile and an image tile — told apart by
 * `patternKind`, on which the lowering switches with an exhaustive check, so a kind added here fails
 * the type check until it is drawn, as the C# visitor fails the build.
 */
export abstract class Pattern {
  abstract readonly patternKind: 'grid' | 'drawing' | 'image';

  /**
   * Which twin a payload is, from the kind it carries as data (the C# `PatternKind`, written by EqJson): a pattern in
   * a component's state or a Server Action's result is rebuilt as its own kind, never on this abstract base (#1938).
   */
  static $kindOf(
    value: Readonly<Record<string, unknown>>,
  ): typeof GridPattern | typeof DrawingPattern | typeof ImagePattern | undefined {
    switch (value.patternKind) {
      case 'grid':
        return GridPattern;
      case 'drawing':
        return DrawingPattern;
      case 'image':
        return ImagePattern;
      default:
        return undefined;
    }
  }

  /** Where the pattern is placed: the padding area by default. */
  area: BoxAreaValue = 'padding';
  /** Where the pattern is clipped: the whole box by default. */
  clipTo: BoxAreaValue = 'border';
  /** What the pattern is placed against: its box by default, or the window. */
  attachment: TileAttachmentValue = 'box';
}

/**
 * Mirror of the C# `GridPattern`: repeating hairline grid (square cell, token line color). The C#
 * init accessors' refusals run once the config is applied, word for word.
 */
export class GridPattern extends Pattern {
  readonly patternKind = 'grid' as const;
  cell: number;
  color: ColorTokenValue;
  lineWidth: number;

  constructor(cell: number, color: ColorTokenValue, lineWidth = 1, config?: EqConfig) {
    super();
    this.cell = cell;
    this.color = color;
    this.lineWidth = lineWidth;
    if (config) Object.assign(this, config);
    if (!(this.cell > 0 && Number.isFinite(this.cell))) {
      throw exception('System.ArgumentOutOfRangeException',
        "A grid's cell is the distance between its rules in dp, a finite number above 0. (Parameter 'Cell')");
    }
    if (!(this.lineWidth > 0 && Number.isFinite(this.lineWidth))) {
      throw exception('System.ArgumentOutOfRangeException',
        "A grid's rule is a line in dp, a finite number above 0. (Parameter 'LineWidth')");
    }
  }
}

/**
 * Mirror of the C# `TileLength` (#1937): one side of a tile — auto (the default), dp, or a fraction
 * of the placing area. A number IS dp: the C# conversion passes the number through, and
 * `TileLength.from` normalizes it here, refusing what the conversion refuses.
 */
export class TileLength {
  readonly value: number = 0;
  readonly isFraction: boolean = false;
  /**
   * Whether the side is left to the other one and the artwork's aspect. Held, not derived: the C# derives it from a
   * private field the wire never carries, and EqJson writes `IsAuto` itself, so a length rebuilt from a payload (a
   * pattern in a page's state) keeps what it was. Derived here from a private field, every rebuilt length read as
   * auto, and a tile 30% wide was written `auto` (round 1 of #1938's review).
   */
  readonly isAuto: boolean = true;

  /** C# `default(TileLength)`: auto. A record struct with nothing to initialize, the config included. */
  constructor(config?: EqConfig) {
    if (config) Object.assign(this, config);
  }

  private static of(value: number, isFraction: boolean): TileLength {
    return Object.assign(new TileLength(), { value: Math.fround(value), isFraction, isAuto: false });
  }

  /** C# twin: a fraction of the placing area on the side's axis, refused outside (0, 1]. */
  static fraction(fraction: number): TileLength {
    if (!(fraction > 0 && fraction <= 1)) {
      throw exception('System.ArgumentOutOfRangeException',
        "A tile's fraction is a part of the area it is placed in, above 0 and at most 1. (Parameter 'fraction')");
    }
    return TileLength.of(fraction, true);
  }

  /** A side as the twin receives it: a number (dp, the C# conversion's operand), a length, or nothing (auto). */
  static from(length: TileLength | number | null | undefined): TileLength {
    if (length == null) return new TileLength();
    if (typeof length !== 'number') return length;
    if (!(length >= 0 && Number.isFinite(length))) {
      throw exception('System.ArgumentOutOfRangeException',
        "A tile's length in dp is a finite number, zero or more. (Parameter 'dp')");
    }
    return TileLength.of(length, false);
  }
}

/** Why a tile with neither a length nor a fit is refused (C# `ArtworkPattern.Unsized`). */
const UNSIZED_TILE =
  "A tile needs a width, a height or a Fit: it is never sized by its artwork's own pixels, which are not dp. (Parameter 'Fit')";

/**
 * Mirror of the C# `ArtworkPattern` (#1937): what a drawing tile and an image tile share — the size,
 * the repetition per axis and the position. The C# init accessors' refusals run once the config is
 * applied, word for word, so a page refuses in the browser what it refuses on the server.
 */
export abstract class ArtworkPattern extends Pattern {
  width: TileLength;
  height: TileLength;
  fit: ImageFitValue | null = null;
  horizontalRepeat: TileRepeatValue = 'repeat';
  verticalRepeat: TileRepeatValue = 'repeat';
  anchor: Point = new Point(0, 0);
  offset: Point = new Point(0, 0);

  protected constructor(width: TileLength | number | null | undefined, height: TileLength | number | null | undefined) {
    super();
    this.width = TileLength.from(width);
    this.height = TileLength.from(height);
  }

  /** Whether the tile is sized at all: by a length or by a fit (C# `IsSized`). */
  get isSized(): boolean {
    return this.fit != null || !this.width.isAuto || !this.height.isAuto;
  }

  /** The C# refusals of the members the config sets. */
  protected refuse(): void {
    if (this.fit != null && !(this.width.isAuto && this.height.isAuto)) {
      throw exception('System.ArgumentOutOfRangeException',
        "A tile is sized by a fit or by its lengths, never both: a fit beside a width or a height has nothing left to decide. (Parameter 'Fit')");
    }
    const { x, y } = this.anchor;
    if (!(x >= 0 && x <= 1) || !(y >= 0 && y <= 1)) {
      throw exception('System.ArgumentOutOfRangeException',
        "A tile's anchor is a fraction of the area it is placed in on each axis, from 0 to 1. (Parameter 'Anchor')");
    }
    if (!Number.isFinite(this.offset.x) || !Number.isFinite(this.offset.y)) {
      throw exception('System.ArgumentOutOfRangeException',
        "A tile's offset is a finite distance in dp on each axis. (Parameter 'Offset')");
    }
  }
}

/** Mirror of the C# `DrawingPattern` (#1937): a vector drawing repeated behind a box. */
export class DrawingPattern extends ArtworkPattern {
  readonly patternKind = 'drawing' as const;
  artwork: VectorDrawing;
  tint: ColorTokenValue | null;
  opacity = 1;

  constructor(
    artwork: VectorDrawing,
    width?: TileLength | number | null,
    height?: TileLength | number | null,
    tint: ColorTokenValue | null = null,
    config?: EqConfig,
  ) {
    super(width, height);
    if (artwork == null) {
      throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'artwork')");
    }
    this.artwork = artwork;
    this.tint = tint;
    if (config) Object.assign(this, config);
    this.refuse();
    if (!(this.opacity >= 0 && this.opacity <= 1)) {
      throw exception('System.ArgumentOutOfRangeException',
        "A tile's opacity is a fraction from 0 (nothing shows) to 1 (fully opaque). (Parameter 'Opacity')");
    }
  }
}

/** Mirror of the C# `ImagePattern` (#1937): a raster image repeated behind a box, with its dark pair. */
export class ImagePattern extends ArtworkPattern {
  readonly patternKind = 'image' as const;
  source: string;
  darkSource: string | null = null;

  constructor(source: string, width?: TileLength | number | null, height?: TileLength | number | null, config?: EqConfig) {
    super(width, height);
    if (!source) {
      throw exception('System.ArgumentOutOfRangeException',
        "A tile's image source names the image it repeats, so it is never empty. (Parameter 'source')");
    }
    this.source = source;
    if (config) Object.assign(this, config);
    this.refuse();
    if (this.darkSource === '') {
      throw exception('System.ArgumentOutOfRangeException',
        "A tile's image source names the image it repeats, so it is never empty. (Parameter 'DarkSource')");
    }
  }
}

/**
 * Mirror of the C# `OpacityStop` (#1938): the opacity a masked subtree keeps at a fraction of the gradient's
 * ray. The C# default, (0, 0), is what a bare `new OpacityStop()` is.
 */
export class OpacityStop {
  constructor(
    readonly offset = 0,
    readonly opacity = 0,
    config?: EqConfig,
  ) {
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `RadialExtent` (#1938): how large a radial mask's ellipse is — a fraction of the box on each
 * axis, dp on each axis, or one of the four sizes CSS Images 3 names. The default is the farthest corner, as the
 * C# `default(RadialExtent)` is, and a bare `new RadialExtent()` is it.
 */
export class RadialExtent {
  readonly kind: RadialExtentKindValue = 'farthestCorner';
  readonly x: number = 0;
  readonly y: number = 0;

  constructor(config?: EqConfig) {
    if (config) Object.assign(this, config);
  }

  private static of(kind: RadialExtentKindValue, x: number, y: number): RadialExtent {
    return new RadialExtent({ kind, x, y });
  }

  /** The C# `Positive`, whose parameter is a float: narrowed first, so a number below the least single is the 0 it is in C#. */
  private static positive(radius: number, parameter: string): number {
    const single = Math.fround(radius);
    if (!(single > 0 && OpacityGradient.holds(single))) {
      throw exception('System.ArgumentOutOfRangeException',
        `An ellipse's radius is a finite number above 0 and at most a million: a radius of nothing has no ellipse to fade along. (Parameter '${parameter}')`);
    }
    return single;
  }

  /** The ellipse that reaches the side closest to the centre on each axis. */
  static get closestSide(): RadialExtent {
    return RadialExtent.of('closestSide', 0, 0);
  }

  /** The ellipse that reaches the side farthest from the centre on each axis. */
  static get farthestSide(): RadialExtent {
    return RadialExtent.of('farthestSide', 0, 0);
  }

  /** The ellipse that reaches the closest corner, in the proportions of the closest side. */
  static get closestCorner(): RadialExtent {
    return RadialExtent.of('closestCorner', 0, 0);
  }

  /** The ellipse that reaches the farthest corner, in the proportions of the farthest side: the default. */
  static get farthestCorner(): RadialExtent {
    return RadialExtent.of('farthestCorner', 0, 0);
  }

  /** Radii that are fractions of the box's width and height, refused unless each is a finite number above 0. */
  static fraction(x: number, y: number): RadialExtent {
    return RadialExtent.of('fraction', RadialExtent.positive(x, 'x'), RadialExtent.positive(y, 'y'));
  }

  /** Radii in dp on each axis, refused unless each is a finite number above 0. */
  static dp(x: number, y: number): RadialExtent {
    return RadialExtent.of('dp', RadialExtent.positive(x, 'x'), RadialExtent.positive(y, 'y'));
  }
}

/**
 * Mirror of the C# `OpacityGradient` (#1938): the opacity a masked subtree keeps at every point, a gradient of opacities.
 * A CLOSED set — a linear and a radial kind — told apart by `gradientKind`, on which the lowering switches with an
 * exhaustive check, so a kind added here fails the type check until it is drawn, as the C# visitor fails the
 * build. The C# refusals of the stops run in the constructor, word for word, and `resolved` is the list after
 * CSS's fix-up that both targets draw: a stop whose offset is below an earlier one's moves up to the largest
 * earlier offset, and nothing is sorted.
 */
export abstract class OpacityGradient {
  /**
   * Which twin a payload is, from the kind it carries as data (the C# `GradientKind`, written by EqJson): a mask in a
   * component's state or a Server Action's result is rebuilt as its own kind, never on this abstract base (#1938).
   */
  static $kindOf(value: Readonly<Record<string, unknown>>): typeof LinearOpacityGradient | typeof RadialOpacityGradient | undefined {
    switch (value.gradientKind) {
      case 'linear':
        return LinearOpacityGradient;
      case 'radial':
        return RadialOpacityGradient;
      default:
        return undefined;
    }
  }

  /** The largest magnitude any number of a mask may have, a million (the C# `OpacityGradient.MaxMagnitude`). */
  static readonly maxMagnitude = 1_000_000;

  /** Whether a number is one a mask may hold: finite, and at most a million either way (the C# `Holds`). */
  static holds(value: number): boolean {
    return Number.isFinite(value) && Math.abs(Math.fround(value)) <= OpacityGradient.maxMagnitude;
  }

  abstract readonly gradientKind: 'linear' | 'radial';
  /** The stops as they were written. */
  readonly stops: OpacityStop[];

  /**
   * The stops after the fix-up: the one list the web writes and Photon composites with. Derived from `stops`, as the
   * C# `Resolved` is: a getter, so a mask rebuilt from the wire answers it from the stops it was given, never from the
   * copy the server wrote beside them (`adoptMember` skips a member the twin derives).
   */
  get resolved(): OpacityStop[] {
    let floor = Number.NEGATIVE_INFINITY;
    return this.stops.map((stop) => {
      floor = Math.max(floor, stop.offset);
      return new OpacityStop(floor, stop.opacity);
    });
  }

  protected constructor(stops: OpacityStop[]) {
    if (stops == null) {
      throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'stops')");
    }
    if (stops.length === 0) {
      throw exception('System.ArgumentOutOfRangeException',
        "A gradient needs at least one stop: with none there is no opacity to give any point. (Parameter 'stops')");
    }
    for (const stop of stops) {
      if (!OpacityGradient.holds(stop.offset)) {
        throw exception('System.ArgumentOutOfRangeException',
          "A mask's stop sits at a finite offset along its gradient's ray, at most a million either way. (Parameter 'stops')");
      }
      if (!(stop.opacity >= 0 && stop.opacity <= 1)) {
        throw exception('System.ArgumentOutOfRangeException',
          "A mask's stop keeps an opacity from 0 (nothing shows) to 1 (all of it shows). (Parameter 'stops')");
      }
    }
    this.stops = [...stops];
  }
}

/** Mirror of the C# `LinearOpacityGradient` (#1938): opacity along a straight line, the angle in degrees clockwise from "toward the top". */
export class LinearOpacityGradient extends OpacityGradient {
  readonly gradientKind = 'linear' as const;
  readonly angle: number;

  constructor(angle: number, stops: OpacityStop[], config?: EqConfig) {
    super(stops);
    if (!OpacityGradient.holds(angle)) {
      throw exception('System.ArgumentOutOfRangeException',
        "A linear mask's angle is a finite number of degrees, clockwise from toward the top, at most a million either way. (Parameter 'angle')");
    }
    this.angle = angle;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `RadialOpacityGradient` (#1938): opacity outward from a centre (fractions of the box) along an ellipse. */
export class RadialOpacityGradient extends OpacityGradient {
  readonly gradientKind = 'radial' as const;
  readonly center: Point;
  readonly extent: RadialExtent;

  constructor(center: Point, extent: RadialExtent, stops: OpacityStop[], config?: EqConfig) {
    super(stops);
    if (!OpacityGradient.holds(center.x) || !OpacityGradient.holds(center.y)) {
      throw exception('System.ArgumentOutOfRangeException',
        "A radial mask's centre is a finite fraction of the box on each axis, at most a million either way: (0.5, 0.5) is its middle. (Parameter 'center')");
    }
    this.center = center;
    this.extent = extent;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `OpacityMask` (#1938): fades its subtree along a gradient of opacities, composited as one group.
 * Layout-transparent, and it changes no hit test.
 */
export class OpacityMask extends VisualNode {
  readonly nodeKind = 'opacityMask';
  readonly gradient: OpacityGradient;
  child: VisualChild;

  constructor(gradient: OpacityGradient, child: VisualChild, config?: EqConfig) {
    super();
    if (gradient == null) {
      throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'gradient')");
    }
    this.gradient = gradient;
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

interface LoopMotionConfig extends SingleChildNodeConfig {
  /** Also constructor parameters: an initializer that sets one reaches the config (#1823). */
  effect?: string;
  fromX?: number;
  toX?: number;
  durationMs?: number;
  hideAtRest?: boolean;
}

/** Mirror of the C# `LoopMotion` (spec §06): continuous transform-only loop around one child. */
export class LoopMotion extends VisualNode {
  readonly nodeKind = 'loopMotion';
  child: VisualChild;
  effect: string;
  fromX: number;
  toX: number;
  durationMs: number;
  hideAtRest = false;

  constructor(
    child: VisualChild,
    effect: string,
    fromX: number,
    toX: number,
    durationMs: number,
    config?: LoopMotionConfig,
  ) {
    super();
    this.child = child;
    this.effect = effect;
    this.fromX = fromX;
    this.toX = toX;
    this.durationMs = durationMs;
    if (config) Object.assign(this, config);
  }
}

export class ScrollView extends VisualNode {
  readonly nodeKind = 'scrollView';
  child: VisualChild;
  axis: string;
  width?: SizeValue;
  height?: SizeValue;
  offset: number;
  /** Where it is asked to go, honoured once per version (C# `ScrollView.Request`). */
  request: ScrollRequest | null = null;
  /** Where it IS, whenever that changes — what a windowed list reads to know what to build. */
  onScrolled: ((offset: number) => void) | null = null;
  /** How tall the viewport turned out to be, once layout knows. */
  onViewportChanged: ((height: number) => void) | null = null;
  /** The content is never smaller than the viewport (C# `ScrollView.FillViewport`). */
  fillViewport = false;

  constructor(
    child: VisualChild,
    axis = 'vertical',
    config?: SingleChildNodeConfig & {
      // Also constructor parameters: an initializer that sets one reaches the config (#1823).
      axis?: string;
      width?: SizeValue | number;
      height?: SizeValue | number;
      offset?: number;
      request?: ScrollRequest | null;
      onScrolled?: ((offset: number) => void) | null;
      onViewportChanged?: ((height: number) => void) | null;
      fillViewport?: boolean;
    },
  ) {
    super();
    this.child = child;
    this.axis = axis;
    if (config) Object.assign(this, config);
    this.offset = config?.offset ?? 0;
    if (config?.width !== undefined) this.width = SizeValue.from(config.width);
    if (config?.height !== undefined) this.height = SizeValue.from(config.height);
  }
}

export class Image extends VisualNode {
  readonly nodeKind = 'image';
  source: string;
  width: number;
  height: number;
  fit: string;
  label: string;
  cornerRadius?: CornerRadii;
  darkSource?: string | null;
  /** C# `Image.FocalPoint` (#1785): fractions of the picture, 0..1 on each axis; the centre by default. */
  focalPoint: { x: number; y: number } = { x: 0.5, y: 0.5 };
  /** C# `Image.Zoom` (#1785): 1, the fit, or closer. */
  zoom = 1;

  constructor(
    source: string,
    width: number,
    height: number,
    fit = 'cover',
    label = '',
    config?: VisualNodeConfig & {
      // Also constructor parameters: an initializer that sets one reaches the config (#1823).
      fit?: string;
      label?: string;
      cornerRadius?: CornerRadii;
      darkSource?: string | null;
      focalPoint?: { x: number; y: number };
      zoom?: number;
    },
  ) {
    super();
    this.source = source;
    this.width = width;
    this.height = height;
    this.fit = fit;
    this.label = label;
    if (config) Object.assign(this, config);
    // The C# init accessors' rules, so a page refuses in the browser what it refuses on the server.
    const { x, y } = this.focalPoint;
    if (!(x >= 0 && x <= 1) || !(y >= 0 && y <= 1)) {
      throw exception('System.ArgumentOutOfRangeException', 'A focal point is a fraction of the picture on each axis, from 0 to 1. (Parameter \'FocalPoint\')');
    }
    if (!(this.zoom >= 1) || !Number.isFinite(this.zoom)) {
      throw exception('System.ArgumentOutOfRangeException', 'A zoom draws the picture at its fit (1) or closer, never farther. (Parameter \'Zoom\')');
    }
  }
}

/**
 * Mirror of the C# `RangeValue`: WHERE A RANGE NODE'S VALUE SITS — the NUMBER trio ARIA calls
 * `aria-valuenow` / `aria-valuemin` / `aria-valuemax`. The fourth of that family, `aria-valuetext`,
 * is deliberately NOT here: `number` below says where it went.
 *
 * Named for the SHAPE rather than the first node that needed it. `Adjustable` baptised it and
 * `Progress` uses the same trio, because ARIA gives it to every range node — slider, progressbar,
 * meter — and a progress bar is not adjustable: it reports, and nothing can move it.
 *
 * One type rather than three fields on the node, because the three are only meaningful together:
 * `role="slider"` REQUIRES a now, and a now with no bounds is announced against ARIA's own 0-100
 * default, which no slider in this design system uses. A null VALUE is a different matter and the
 * two nodes read it oppositely: absent on an Adjustable means it is not a slider, absent on a
 * Progress means INDETERMINATE and the role stays.
 */
export class RangeValue {
  now: number;
  min: number;
  max: number;

  /**
   * The trailing config stays even though #243 took the one member that used it. A positional
   * record struct's components are `init`-settable in C#, so `new RangeValue(0.45f, 0, 1) { Now = … }`
   * is legal and eqc lowers it to a config object — a twin without the slot would drop it silently,
   * which is what `vocabulary-config.spec.ts` exists to refuse.
   */
  constructor(
    now: number,
    min: number,
    max: number,
    config?: { now?: number; min?: number; max?: number },
  ) {
    this.now = now;
    this.min = min;
    this.max = max;
    if (config) Object.assign(this, config);
  }

  /**
   * C# twin: `RangeValue.Number` — `now` as a reader would hear it when no words replace it. The
   * rounding matches C#'s `"0.####"`: up to four decimals, no trailing zeros, so both sides
   * announce one number rather than two spellings of it.
   *
   * THE WORDS ARE NOT HERE (#243). They moved to the NODE (`Progress.valueText`,
   * `Adjustable.valueText`), because tying them to a number meant an indeterminate bar — which has
   * no number by definition — lost them too.
   */
  get number(): string {
    return floatText(Math.fround(this.now), 4);
  }
}

/**
 * Mirror of the C# `Progress` node: the child reports how far along something is. Layout-transparent
 * and non-interactive — a slider is moved, a progress bar is read.
 */
export class Progress extends VisualNode {
  readonly nodeKind = 'progress';
  child: VisualNode;
  label = '';
  /** How far along; null or absent is INDETERMINATE, which is a state rather than an omission. */
  value?: RangeValue | null;

  /** The value IN WORDS, said INSTEAD of the number — and said even when there is no number. */
  valueText?: string | null;

  /** What a reader announces: the words when there are any, the number otherwise, neither if
   * there is neither. C# twin: `Progress.Spoken`. */
  get spoken(): string | null {
    return this.valueText ? this.valueText : (this.value?.number ?? null);
  }

  constructor(
    child: VisualNode,
    config?: SingleChildNodeConfig & { label?: string; value?: RangeValue | null; valueText?: string | null },
  ) {
    super();
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `LiveRegion` node: the platform WATCHES this subtree and announces what changes
 * inside it wherever the user happens to be, without moving focus. Layout-transparent and
 * non-interactive, like `Progress` — announcing is not labelling.
 */
export class LiveRegion extends VisualNode {
  readonly nodeKind = 'liveRegion';
  child: VisualNode;
  /** How hard the announcement interrupts. Polite by default: assertive is a cost every other
   * announcement on the page pays, so a component has to ask for it. */
  urgency: LiveRegionUrgencyValue = 'polite';
  label = '';

  constructor(child: VisualNode, config?: SingleChildNodeConfig & { urgency?: LiveRegionUrgencyValue; label?: string }) {
    super();
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `Group` node: a labelled group a reader names and then walks into. It draws
 * nothing and adds no geometry.
 */
export class Group extends VisualNode {
  readonly nodeKind = 'group';
  child: VisualNode;
  label = '';

  constructor(child: VisualNode, config?: SingleChildNodeConfig & { label?: string }) {
    super();
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `MergeSemantics` node: a subtree a reader hears as one stop. It draws nothing and adds
 * no geometry. With a `headingLevel` (1 to 6) the stop is a heading of that level, named by what the
 * subtree says, and a control inside stays a stop of its own after it; `null` is no heading.
 */
export class MergeSemantics extends VisualNode {
  readonly nodeKind = 'mergeSemantics';
  child: VisualNode;
  /** 1 to 6, or null for a merge that is no heading (C# twin: `MergeSemantics.HeadingLevel`). */
  headingLevel: number | null;

  constructor(child: VisualNode, headingLevel: number | null = null, config?: EqConfig) {
    super();
    this.child = child;
    if (config) Object.assign(this, config);
    this.headingLevel = mergeHeadingLevel(headingLevel);
  }
}

/** The merge's level: null, or a whole number 1 to 6 (C# twin: the constructor's guard). */
function mergeHeadingLevel(value: number | null | undefined): number | null {
  if (value === null || value === undefined) return null;
  if (!Number.isInteger(value) || value < 1 || value > 6) {
    throw new RangeError(
      `Heading level ${value} is not 1 to 6 — HTML has six, and null is a merge that is not a heading.`,
    );
  }
  return value;
}

/**
 * Mirror of the C# `ExcludeSemantics` node: a subtree a reader passes over while it excludes. It draws
 * nothing and adds no geometry.
 */
export class ExcludeSemantics extends VisualNode {
  readonly nodeKind = 'excludeSemantics';
  child: VisualNode;
  excluding = true;

  constructor(child: VisualNode, config?: SingleChildNodeConfig & { excluding?: boolean }) {
    super();
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `LabelPart` node (#1916): the part that names its nearest nameable, a dialog, a group, a region or
 * a field. It draws nothing and adds no geometry.
 */
export class LabelPart extends VisualNode {
  readonly nodeKind = 'labelPart';
  child: VisualNode;
  namesContainer = false;

  constructor(child: VisualNode, config?: SingleChildNodeConfig & { namesContainer?: boolean }) {
    super();
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `DescriptionPart` node (#1916): the part that describes its nearest nameable, read after its name
 * and state. It draws nothing and adds no geometry.
 */
export class DescriptionPart extends VisualNode {
  readonly nodeKind = 'descriptionPart';
  child: VisualNode;

  constructor(child: VisualNode, config?: EqConfig) {
    super();
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `Adjustable` node: the child answers to the arrow keys as ONE Tab stop. */
export class Adjustable extends VisualNode {
  readonly nodeKind = 'adjustable';
  child: VisualNode;
  onAdjust: (direction: number) => void;
  label = '';
  /** ARIA identity of the host element — 'slider' (default), 'tablist', 'radiogroup' or 'separator'. */
  role: 'slider' | 'tablist' | 'radiogroup' | 'separator' = 'slider';
  /** The axis the value moves along, which a reader hears as the orientation. C# twin: `Adjustable.Axis`. */
  axis: 'vertical' | 'horizontal' = 'horizontal';
  /** Where the value sits, for a role that has one; absent on a tablist or a radiogroup. */
  value?: RangeValue | null;

  /** The value IN WORDS, said INSTEAD of the number — and said even when there is no number. */
  valueText?: string | null;

  /** What a reader announces: the words when there are any, the number otherwise, neither if
   * there is neither. C# twin: `Adjustable.Spoken`. */
  get spoken(): string | null {
    return this.valueText ? this.valueText : (this.value?.number ?? null);
  }

  constructor(
    child: VisualNode,
    onAdjust: (direction: number) => void,
    config?: SingleChildNodeConfig & {
      // Also constructor parameters: an initializer that sets one reaches the config (#1823).
      onAdjust?: (direction: number) => void;
      label?: string;
      role?: 'slider' | 'tablist' | 'radiogroup' | 'separator';
      axis?: 'vertical' | 'horizontal';
      value?: RangeValue | null;
      valueText?: string | null;
    },
  ) {
    super();
    this.child = child;
    this.onAdjust = onAdjust;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `Navigable` node: a TWO-DIMENSIONAL composite — one Tab stop, arrows moving a
 * selection inside it. The 2-D twin of `Adjustable`: where that answers ±1 along one axis, this
 * answers rows, pages, sections and row bounds, and it is focus-scoped (the handler sits on the
 * host), which is what keeps two grids on one page from answering the same arrow.
 */
export class Navigable extends VisualNode {
  readonly nodeKind = 'navigable';
  rows: VisualNode[];
  onMove: (move: NavigableMoveValue) => void;
  /** A printable character typed while the composite holds the focus (C# `OnTextSearch`). */
  onTextSearch: ((text: string) => void) | null = null;
  label = '';
  role: 'grid' | 'tree' = 'grid';
  /** Whether rows[0] holds the column headers (a calendar's day-name row). */
  hasHeaderRow = false;
  /** The focused cell as [row, item] — announced through aria-activedescendant. A C# tuple
   * crosses as a plain array, so that is the type; the realizer reads exactly two entries. */
  activeCell: readonly number[] | null = null;

  constructor(
    onMove: (move: NavigableMoveValue) => void,
    rows: VisualNode[],
    config?: VisualNodeConfig & {
      // Also constructor parameters: an initializer that sets one reaches the config (#1823).
      rows?: VisualNode[];
      onMove?: (move: NavigableMoveValue) => void;
      onTextSearch?: ((text: string) => void) | null;
      label?: string;
      role?: 'grid' | 'tree';
      hasHeaderRow?: boolean;
      activeCell?: readonly number[] | null;
    },
  ) {
    super();
    this.onMove = onMove;
    this.rows = rows;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `CameraPreview` node: the LIVE surface. The session is whatever ICamera's
 * realization handed back — here that carries the id the lowered <video> finds its stream by.
 */
export class CameraPreview extends VisualNode {
  readonly nodeKind = 'cameraPreview';
  session: { id: string } | null;
  width: number;
  height: number;
  cornerRadius?: CornerRadii;
  label = '';

  constructor(
    session: { id: string } | null,
    width: number,
    height: number,
    config?: VisualNodeConfig & { cornerRadius?: CornerRadii; label?: string },
  ) {
    super();
    this.session = session;
    this.width = width;
    this.height = height;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `WebFrame` node: an embedded, isolated web document. `sandbox` carries the
 * [Flags] NUMBER (1 scripts · 2 same-origin · 4 forms · 8 popups · 16 payment · 32 camera ·
 * 64 microphone · 128 location · 256 fullscreen · 512 copy to clipboard · 1024 passkeys) exactly as
 * the C# enum crosses;
 * scripts-only until told otherwise, filling the parent unless given explicit dp. `onMessage` and
 * `post` are its channel to the framed document (frame-channels.ts).
 */
export class WebFrame extends VisualNode {
  readonly nodeKind = 'webFrame';
  content: WebContent;
  title: string;
  sandbox = 1;
  width: SizeValue | number = SizeValue.fill;
  height: SizeValue | number = SizeValue.fill;
  cornerRadius?: CornerRadii;
  /** What the framed document posts, from the frame's own origin only (C# `WebFrame.OnMessage`, #2078). */
  onMessage: ((message: FrameMessage) => void) | null = null;
  /** A message for the framed document, posted once per version (C# `WebFrame.Post`, #2078). */
  post: FramePost | null = null;

  constructor(
    content: WebContent,
    title: string,
    config?: VisualNodeConfig & {
      sandbox?: number;
      width?: SizeValue | number;
      height?: SizeValue | number;
      cornerRadius?: CornerRadii;
      onMessage?: ((message: FrameMessage) => void) | null;
      post?: FramePost | null;
    },
  ) {
    super();
    this.content = WebContent.from(content);
    this.title = title;
    if (config) Object.assign(this, config);
    this.width = SizeValue.from(this.width)!;
    this.height = SizeValue.from(this.height)!;
  }
}

/** Mirror of the C# `IconGlyph` record: target-neutral glyph data (write-once icon packs). */
export class IconGlyph {
  name: string;
  path: string;
  style: string;
  viewBox: string;
  strokeWidth: number;
  /** The fill's rule: even-odd where true, nonzero otherwise, as SVG's `fill-rule` (#1210). */
  evenOdd: boolean;
  /** C# `IconGlyph.MatchTextDirection` (Flutter's `IconData.matchTextDirection`): drawn mirrored where
   * its element reads right to left. */
  matchTextDirection: boolean;

  constructor(
    name: string,
    path: string,
    style = 'fill',
    viewBox = '0 0 24 24',
    strokeWidth = 2,
    evenOdd = false,
    matchTextDirection = false,
    config?: EqConfig,
  ) {
    this.name = name;
    this.path = path;
    this.style = style;
    this.viewBox = viewBox;
    this.strokeWidth = strokeWidth;
    this.evenOdd = evenOdd;
    this.matchTextDirection = matchTextDirection;
    if (config) Object.assign(this, config);
  }

  /** C# `implicit operator IconGlyph(Icons glyph)` — a curated glyph IS a glyph. eqc calls this
   * wherever the conversion applies (`Icon(Icons.Search)`), so every twin receives an `IconGlyph`
   * and no constructor has to guess what a string was meant to be. */
  static fromIcons(glyph: string): IconGlyph {
    return CuratedIcons.resolve(glyph);
  }
}

export class Icon extends VisualNode {
  readonly nodeKind = 'icon';
  glyph: IconGlyph;
  /** Null takes the box's `content.iconSize`, and 24 where none states one (C# `Icon.Size`, #1577). */
  size: number | null;
  color: ColorTokenValue | null;
  label: string | null;

  constructor(
    glyph: IconGlyph,
    size: number | null = null,
    color: ColorTokenValue | null = null,
    label: string | null = null,
    config?: EqConfig,
  ) {
    super();
    if (size !== null && size !== 16 && size !== 20 && size !== 24 && size !== 32) {
      throw new RangeError(`Icon size ${size} is not on the §07 whitelist (16/20/24/32).`);
    }
    // A curated glyph arrives through its conversion (`IconGlyph.fromIcons`), a pack glyph as the
    // glyph it is: either way, an IconGlyph.
    this.glyph = glyph;
    this.size = size;
    this.color = color;
    this.label = label;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `Vector`: the same glyph data an icon carries, at ANY size. */
export class Vector extends VisualNode {
  readonly nodeKind = 'vector';
  glyph: IconGlyph;
  size: number;
  /** The box's HEIGHT — `size` unless the author gave the shape an aspect of its own. */
  height: number;
  color: ColorTokenValue | null;
  label: string | null;

  constructor(
    glyph: IconGlyph,
    size: number,
    color: ColorTokenValue | null = null,
    label: string | null = null,
    height = 0,
    config?: EqConfig,
  ) {
    super();
    this.glyph = glyph;
    this.size = size;
    this.height = height > 0 ? height : size;
    this.color = color;
    this.label = label;
    if (config) Object.assign(this, config);
  }
}

/**
 * W3: a component draws its OWN pixels inside the box the layout gives it, once per frame.
 *
 * Everything else in the vocabulary is composed from nodes, which is right for a user interface
 * and wrong for a visualization: a sunburst of a million files, a physics-driven set of bubbles, a
 * chart recomputed from data that never stops. Those are ARITHMETIC over a box.
 *
 * Pointer events arrive in the canvas's OWN coordinates, which is what makes the hit test the
 * app's: polar for a sunburst, per-particle for a simulation. The engine hands over the point and
 * does not pretend to know what was drawn there.
 */
export class Canvas extends VisualNode {
  readonly nodeKind = 'canvas';
  draw: (painter: ICanvasPainter) => void;
  width: SizeValue;
  height: SizeValue;
  onPointerDown: ((pointer: CanvasPointer) => void) | null = null;
  onPointerMove: ((pointer: CanvasPointer) => void) | null = null;
  onPointerUp: ((pointer: CanvasPointer) => void) | null = null;
  onPointerLeave: (() => void) | null = null;
  label: string | null = null;

  constructor(
    draw: (painter: ICanvasPainter) => void,
    width?: SizeValue,
    height?: SizeValue,
    config?: EqConfig,
  ) {
    super();
    this.draw = draw;
    // Hug becomes Fill: a canvas with no stated size wants the room it is offered, which is what a
    // visualization almost always means (the C# constructor makes the same substitution).
    this.width = width && width.kind !== 'hug' ? width : SizeValue.fill;
    this.height = height && height.kind !== 'hug' ? height : SizeValue.fill;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `VectorStop` — where a colour sits along a gradient's run. */
export interface VectorStopValue {
  offset: number;
  color: ColorValue;
}

/**
 * Mirror of the C# `VectorGradient`, kept in the SVG's own terms: `userSpace` false (the default)
 * means the coordinates are FRACTIONS of the shape's box, true means they are on the viewBox grid.
 * A linear run goes (x1,y1) → (x2,y2); a radial one is centred at (x1,y1) with `radius`.
 */
export interface VectorGradientValue {
  x1: number;
  y1: number;
  x2: number;
  y2: number;
  radius: number;
  userSpace: boolean;
  stops: VectorStopValue[];
}

/**
 * Mirror of the C# `VectorStop` — CLASS and not only a shape, because a compiled page writes
 * `new VectorStop(...)`: the artwork catalog an app generates from its own `.svg` files is C# the
 * transpiler turns into these calls.
 */
export class VectorStop {
  offset: number;
  color: ColorValue;

  constructor(offset: number, color: ColorValue, config?: EqConfig) {
    this.offset = offset;
    this.color = color;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `VectorGradient`, in the SVG's own terms — see `VectorGradientValue`. */
export class VectorGradient {
  x1: number;
  y1: number;
  x2: number;
  y2: number;
  radius: number;
  userSpace: boolean;
  stops: VectorStop[];

  constructor(
    x1: number,
    y1: number,
    x2: number,
    y2: number,
    radius: number,
    userSpace: boolean,
    stops: VectorStop[],
    config?: EqConfig,
  ) {
    this.x1 = x1;
    this.y1 = y1;
    this.x2 = x2;
    this.y2 = y2;
    this.radius = radius;
    this.userSpace = userSpace;
    this.stops = stops;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `VectorPaint`. */
export class VectorPaint {
  kind: string;
  color: ColorValue;
  /** The run this paint is, when it is one — null for every other kind. */
  gradient: VectorGradientValue | null = null;

  constructor(kind: string, color: ColorValue, config?: EqConfig) {
    this.kind = kind;
    this.color = color;
    if (config) Object.assign(this, config);
  }

  // FIELDS, because that is what they are in C# — `public static readonly VectorPaint None`. eqc
  // emits the access the declaration implies, so a method here handed the component the FUNCTION:
  // the realizer read `kind` off it, found undefined, and drew nothing. It rendered perfectly from
  // the server, where the fields are real, and vanished on hydration. (`solid`/`gradients` stay
  // methods — they are methods in C# too, and they take arguments.)
  static readonly none = new VectorPaint('none', { r: 0, g: 0, b: 0, a: 0 });

  /** Tinted at full strength; a fraction of the tint is this with a lower alpha. */
  static readonly inherit = new VectorPaint('inherit', { r: 0, g: 0, b: 0, a: 255 });

  static solid(color: ColorValue): VectorPaint {
    return new VectorPaint('solid', color);
  }

  /** A run between colours: the kind says linear or radial, the gradient says the rest. */
  static gradients(kind: string, gradient: VectorGradientValue): VectorPaint {
    const first = gradient.stops.length > 0 ? gradient.stops[0].color : { r: 0, g: 0, b: 0, a: 0 };
    return new VectorPaint(kind, first, { gradient });
  }

  /** Whether this paint is a run of colours rather than one. */
  isGradient(): boolean {
    return (
      (this.kind === 'linearGradient' || this.kind === 'radialGradient') && this.gradient !== null
    );
  }
}

/** Mirror of the C# `VectorShape`: a picture, and with `onPressed` an input as well (#674). */
export class VectorShape {
  path: string;
  fill: VectorPaint;
  stroke: VectorPaint;
  strokeWidth: number;
  evenOdd: boolean;
  opacity: number;
  /** What assistive tech announces for the shape (C# `VectorShape.Label`). */
  label: string | null;
  /** Called on a press inside the path, or Enter or Space while focused; null keeps it a picture. */
  onPressed: (() => void) | null;
  /** The toggle state announced as pressed or not; null states none. */
  selected: boolean | null;
  /** The paint under the pointer: its fill, its stroke and its opacity. */
  hover: StyleDiff | null;

  constructor(
    path: string,
    fill: VectorPaint,
    stroke: VectorPaint = VectorPaint.none,
    strokeWidth = 1,
    evenOdd = false,
    opacity = 1,
    config?: EqConfig,
  ) {
    this.path = path;
    this.fill = fill;
    this.stroke = stroke;
    this.strokeWidth = strokeWidth;
    this.evenOdd = evenOdd;
    this.opacity = opacity;
    this.label = null;
    this.onPressed = null;
    this.selected = null;
    this.hover = null;
    if (config) Object.assign(this, config);
    // The C# `Hover` init's refusal, word for word, so a diff a path cannot apply fails the same way
    // on both targets.
    // Read back through its declared type: the null above is what the narrowing saw, not the config.
    const diff = this.hover as StyleDiff | null;
    if (diff && (diff.elevation != null || diff.gradient != null || diff.backdropBlur != null
      || diff.transform != null || diff.shadows != null))
      throw new RangeError(
        "A shape's hover can change its fill (Background), its stroke (BorderColor, BorderWidth) "
        + 'and its opacity, and nothing else: a path has no elevation, gradient layer, backdrop, '
        + 'transform or shadow list.');
  }

  /** Whether the shape takes a press, and with it the focus and the hover (C# `IsInput`). */
  get isInput(): boolean {
    return this.onPressed != null;
  }
}

/** Mirror of the C# `VectorDrawing` — what a `.svg` file became at build time. */
export class VectorDrawing {
  minX: number;
  minY: number;
  width: number;
  height: number;
  shapes: VectorShape[];

  constructor(
    minX: number,
    minY: number,
    width: number,
    height: number,
    shapes: VectorShape[],
    config?: EqConfig,
  ) {
    this.minX = minX;
    this.minY = minY;
    this.width = width;
    this.height = height;
    this.shapes = shapes;
    if (config) Object.assign(this, config);
  }

  get aspect(): number {
    return this.height <= 0 ? 1 : this.width / this.height;
  }
}

/** Mirror of the C# `Drawing`: vector artwork at a size the author decides. */
export class Drawing extends VisualNode {
  readonly nodeKind = 'drawing';
  artwork: VectorDrawing;
  /** The box's width: dp, or a fill of the width the parent offers. */
  width: SizeValue;
  /** The height the author decided, in dp; 0 when the artwork's aspect decides it. */
  height: number;
  tint: ColorTokenValue | null;
  label: string | null;

  constructor(
    artwork: VectorDrawing,
    width: SizeValue | number,
    height = 0,
    tint: ColorTokenValue | null = null,
    label: string | null = null,
    config?: EqConfig,
  ) {
    super();
    this.artwork = artwork;
    // A number arrives raw: the C# float → SizeValue conversion passes through to the twin. The
    // C# constructor's refusals, word for word, so a bad width fails the same way on both targets.
    // A width eqc never omits; only the vocabulary probe builds one without it.
    const size = SizeValue.from(width) ?? SizeValue.fill;
    if (size.kind === 'fixed' && !(size.value > 0)) throw new RangeError('A drawing needs a positive width.');
    if (size.kind === 'hug')
      throw new RangeError("A drawing has no content to hug: give it a width in dp, or SizeValue.Fill for its parent's.");
    if (height < 0) throw new RangeError("A drawing's height cannot be negative.");
    this.width = size;
    this.height = height;
    this.tint = tint;
    this.label = label;
    if (config) Object.assign(this, config);
  }

  /**
   * Width over height, the ratio a derived height keeps. Defensive about the artwork itself: a
   * drawing whose asset failed to generate is a page that should lose a logo, not a page that
   * throws while building its tree.
   */
  get aspect(): number {
    return artworkAspect(this.artwork);
  }

  /** The height this drawing takes at `width` dp: the decided one, or the aspect's. */
  heightAt(width: number): number {
    return this.height > 0 ? this.height : width / this.aspect;
  }
}

export class Stack extends VisualNode {
  readonly nodeKind = 'stack';
  align: string;
  width?: SizeValue;
  height?: SizeValue;
  children: VisualChild[] = [];

  constructor(
    align = 'topStart',
    config?: VisualNodeConfig & { align?: string; width?: SizeValue | number; height?: SizeValue | number },
  ) {
    super();
    this.align = align;
    // Everything the initializer set lands first; the two sizes are then NORMALIZED over it.
    if (config) Object.assign(this, config);
    if (config?.width !== undefined) this.width = SizeValue.from(config.width);
    if (config?.height !== undefined) this.height = SizeValue.from(config.height);
  }

  add(child: VisualChild): void {
    this.children.push(child);
  }

  /** C# twin of `VisualNodeExtensions.With` — add a child and hand the container back. */
  with(child: VisualChild): this {
    this.children.push(child);
    return this;
  }
}

export class Positioned extends VisualNode {
  readonly nodeKind = 'positioned';
  child: VisualChild;
  top: number | null;
  end: number | null;
  bottom: number | null;
  start: number | null;
  /** Edges as fractions of the stack (0.3 = 30%), each added to its point offset. */
  topFraction: number | null = null;
  endFraction: number | null = null;
  bottomFraction: number | null = null;
  startFraction: number | null = null;
  /** A move by fractions of the child's OWN size, after placement (-0.5 centres on the anchor). */
  shiftX = 0;
  shiftY = 0;
  /** Spec S7: explicit stacking order inside the Stack (0 = the child's own depth). */
  layer = 0;

  constructor(
    child: VisualChild,
    top: number | null = null,
    end: number | null = null,
    bottom: number | null = null,
    start: number | null = null,
    config?: SingleChildNodeConfig & {
      top?: number | null;
      end?: number | null;
      bottom?: number | null;
      start?: number | null;
      topFraction?: number | null;
      endFraction?: number | null;
      bottomFraction?: number | null;
      startFraction?: number | null;
      shiftX?: number;
      shiftY?: number;
      layer?: number;
    },
  ) {
    super();
    this.child = child;
    this.top = top;
    this.end = end;
    this.bottom = bottom;
    this.start = start;
    if (config) Object.assign(this, config);
  }
}

interface FlexibleConfig extends SingleChildNodeConfig {
  /** C#'s object initializer can set the three numbers too (they are `init` there). */
  flex?: number;
  basis?: number;
  shrink?: number;
  animateChanges?: boolean;
}

export class Flexible extends VisualNode {
  readonly nodeKind = 'flexible';
  child: VisualChild;
  /** CSS flex-grow. 0 takes no share of the leftover: the child keeps its basis, or its content. */
  flex: number;
  /** CSS flex-basis in dp — the size the line breaker measures against when the parent wraps. */
  basis: number;
  /** CSS flex-shrink. 1 matches what this realizer has always emitted. */
  shrink: number;
  animateChanges = false;

  constructor(child: VisualChild, flex = 1, basis = 0, shrink = 1, config?: FlexibleConfig) {
    super();
    this.child = child;
    this.flex = flex;
    this.basis = basis;
    this.shrink = shrink;
    if (config) Object.assign(this, config);
    // LAST, after every path that writes a number, for the reason Text checks its heading level
    // there: the trailing config is the C# object initializer, and it runs after the parameters.
    refuseFlexNumbers(this);
  }
}

/**
 * A Flexible's numbers as the C# accepts them (#680), refused where C# refuses them rather than
 * clamped: a clamp once turned `flex: 0` into an item that grew. A weight and a shrink are whole
 * numbers, zero or more; a basis is a finite size, zero or more. The lowering reads plain objects
 * and degrades instead, like Text's heading level.
 */
function refuseFlexNumbers(flexible: Flexible): void {
  const whole = (value: number) => Number.isInteger(value) && value >= 0;
  if (!whole(flexible.flex)) {
    throw new RangeError(`A flex weight is zero or more, not ${flexible.flex}.`);
  }
  if (!Number.isFinite(flexible.basis) || flexible.basis < 0) {
    throw new RangeError(`A flex basis is a size in dp, zero or more, not ${flexible.basis}.`);
  }
  if (!whole(flexible.shrink)) {
    throw new RangeError(`A flex shrink is zero or more, not ${flexible.shrink}.`);
  }
}

/** Mirror of the C# `Spinner` (spec B15): the 8-bar activity indicator, icon em-box sizes. */
export class Spinner extends VisualNode {
  readonly nodeKind = 'spinner';
  size: number;
  color: ColorTokenValue | null;

  constructor(size = 20, color: ColorTokenValue | null = null, config?: EqConfig) {
    super();
    this.size = size;
    this.color = color;
    if (config) Object.assign(this, config);
  }
}

export class Spacer extends VisualNode {
  readonly nodeKind = 'spacer';
  flex: number;
  fixedLength: number;
  /** Spec B14: weight changes animate over Motion.Base (pairs with an animated Flexible). */
  animateChanges = false;

  constructor(
    flex = 1,
    config?: VisualNodeConfig & { flex?: number; fixedLength?: number; animateChanges?: boolean },
  ) {
    super();
    this.flex = flex;
    this.fixedLength = 0;
    if (config) Object.assign(this, config);
    // LAST, after the trailing config the C# initializer becomes, as the C# accessor refuses it:
    // a weight below 1 used to be raised to 1 here without a word (#691).
    if (!Number.isInteger(this.flex) || this.flex < 1) {
      throw new RangeError(`A spacer's weight is 1 or more, not ${this.flex}.`);
    }
  }

  static fixed(length: number): Spacer {
    const spacer = new Spacer();
    // The rigid form's weight, the one zero a spacer holds, written past the constructor's check
    // as the C# writes it past the accessor's.
    spacer.flex = 0;
    spacer.fixedLength = length;
    return spacer;
  }
}

/** The twins of the vocabulary's records and structs: each hashes by its members, as `equals`
 * compares it (`ValueTwinHashTests` holds this list to the C#). */
hashesByValue(
  StyleDiff,
  TextRun,
  ShadowSpec,
  BoxStyle,
  GridTrack,
  KeyChord,
  LinearGradient,
  TransitionSpec,
  RadialGradient,
  GridPattern,
  DrawingPattern,
  ImagePattern,
  TileLength,
  OpacityStop,
  RadialExtent,
  LinearOpacityGradient,
  RadialOpacityGradient,
  RangeValue,
  IconGlyph,
  VectorStop,
  VectorGradient,
  VectorPaint,
  VectorShape,
  VectorDrawing,
);
