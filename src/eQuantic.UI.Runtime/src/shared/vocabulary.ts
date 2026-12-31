/**
 * Runtime classes for the shared vocabulary's NODES — what transpiled component code instantiates
 * (`new Box(new BoxStyle({ … }), content)`, `new Row(gap, { height: SizeValue.fill })`,
 * `content.add(label)`). Instances ARE the `nodes.ts` shapes (`nodeKind` discriminators, camelCase
 * fields), so `lowerVisualNode` consumes them as-is — and every node carries `render(): HtmlNode`
 * that self-lowers with the ambient Photon context, which is what slots an abstract tree into the
 * existing web component pipeline (a page's `build()` can return one directly; the framework calls
 * `render()` like on any other component; the reconciler never learns about abstract nodes).
 */

import type {
  AnchorPlacementValue,
  ITextInputFormatter,
  NavigableMoveValue,
  PositionedNode,
  StyleDiffValue,
  VectorGradientValue,
  VisualNodeValue,
} from './nodes';
import type { NodeKind } from './node-kinds.generated';
import type { GlobalKey } from './components/GlobalKey';
import type {
  AnimationRepeatValue,
  BoxAreaValue,
  GradientDirectionValue,
  ImageFitValue,
  KeyboardConventionValue,
  LoopEffectValue,
  RadialExtentKindValue,
  TextDirectionValue,
  TextEntryKindValue,
  TileAttachmentValue,
  TileRepeatValue,
} from './enums.generated';
import type { HtmlNode } from '../core/types';
import type { AppTheme, ContextRequest, Size } from './value-types';
import { iconPaths, iconsMatchingTextDirection } from './icons.generated';
import { exception, receiver } from '../utils/exceptions';
import {
  invalidArgument,
  refused,
  refusedInt32,
  refusedSingle,
  refusedValue,
  singleText,
  throwIfNull,
} from '../utils/guards';
import { requireStatedSize } from './stated-size';
import type {
  BoxStyleValue,
  ColorTokenValue,
  ColorValue,
  CrossAlignValue,
  CurveValue,
  EdgeInsetsValue,
  LiveRegionUrgencyValue,
  MainAlignValue,
  SpaceLike,
  TypeStyleValue,
} from './nodes';
import type { PickedFile } from './picked-file';
import { floatText } from './css-values';
import { initialize, type Settled } from '../utils/initializer';
import { listAdd, listWalk } from '../utils/list-version';
import { lowerVisualNode } from './lowering';
import { requireCollapsedShape } from './lowering/borders';
import { ambientLoweringContext, registerDirectionalityNode, registerThemeNode } from './photon-context';
import {
  artworkAspect,
  Border,
  ColorToken,
  Color,
  CornerRadii,
  EdgeInsets,
  ImageSource,
  NO_CURVE,
  Point,
  ScrollRequest,
  ShadowSpec,
  SizeValue,
  Space,
  StyleChannels,
  TreePlace,
} from './value-types';
import { Curve, Motion } from './design-system.generated';
import { bindStyleClasses } from './theme-slots';
import type { ContentStyle } from './content-style';
import { requireIconSize } from './icon-size';
import type { MotionSpec } from './primitive-values';
import { valueTwins } from './value-twins';
import { hydrate, type HydrationSpec } from '../utils/hydrate';
import { twinJson } from '../utils/twin-json';

export { Border, BorderSide, ShadowSpec, StyleChannels } from './value-types';

/** Base of every abstract node: the wire discriminator + self-lowering into the web pipeline. */
/**
 * The TRAILING CONFIG every vocabulary constructor accepts. eqc lowers a C# object initializer
 * (`new T(a) { P = … }`) to `new T(a, …, { p: … })`, so a twin without this parameter silently
 * DROPS whatever the initializer set — the member stays at its default after hydration while SSR
 * rendered it. Cross-pinned by vocabulary-config.spec.ts.
 */
export type EqConfig = Record<string, unknown>;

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
  /** Spec S4: how many grid COLUMNS this child spans, 0 and 1 being its own alone. */
  gridSpan = 0;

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
export class StyleDiff implements Settled {
  /** The fill while active, replacing the base's whole (C# `StyleDiff.Background`). */
  background?: Brush | null;
  /** The foreground while active (C# `StyleDiff.Foreground`, #614). */
  foreground?: StyleDiffValue['foreground'];
  /** The border while active, replacing the box's (C# `StyleDiff.Border`, #712). */
  border?: Border | null;
  elevation?: StyleDiffValue['elevation'];
  opacity?: StyleDiffValue['opacity'];
  backdropBlur?: StyleDiffValue['backdropBlur'];
  /** The transform while active, replacing the base's (C# `StyleDiff.Transform`). */
  transform?: StyleDiffValue['transform'];
  /** The box's own shadows while active, replacing the base's (C# `StyleDiff.Shadows`). */
  shadows?: StyleDiffValue['shadows'];
  /** The box's corners while active (C# `StyleDiff.CornerRadius`, #2569). */
  cornerRadius?: StyleDiffValue['cornerRadius'];
  /** The box's width while active, about its centre (C# `StyleDiff.Width`, #2569). */
  width?: StyleDiffValue['width'];
  /** The box's height while active (C# `StyleDiff.Height`, #2569). */
  height?: StyleDiffValue['height'];
  /** The type the box hands down while active (C# `StyleDiff.Type`, #3010). */
  type?: StyleDiffValue['type'];

  constructor(config?: StyleDiffValue) {
    if (config) initialize(this, config);
  }

  /** A bare token passed through C#'s conversion is the solid C# made, and a tile sized by neither is refused, as
   * a shadow no target could draw is. */
  $settle(): void {
    if (this.background !== undefined) this.background = sized(Brush.from(this.background));
    drawable(this.shadows as ShadowSpec[] | null | undefined);
  }

  /** Whether the state changes nothing (C# `StyleDiff.IsEmpty`): every member is null. */
  get isEmpty(): boolean {
    return Object.values(this).every((member) => member == null);
  }

  /** C# `StyleDiff.ChangesType`: whether a state of `style` changes the type the box hands down (#3010). */
  static changesType(style: BoxStyle): boolean {
    return (style.hover?.type ?? style.focus?.type ?? style.pressed?.type ?? style.scrolled?.type ?? style.populated?.type)
      != null;
  }

  /** C# `StyleDiff.RequireStatedSize` (`stated-size.ts`). */
  static requireStatedSize(style: BoxStyle): boolean {
    return requireStatedSize(style as unknown as BoxStyleValue);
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
  /** A size of its own, for a run that is not the size of the text around it (C# `TextRun.StyleOverride`). */
  styleOverride: TypeStyleValue | null = null;
  /** Where the run links to (C# `TextRun.Destination`). */
  destination: string | null = null;

  constructor(
    content: string,
    color: ColorTokenValue | null = null,
    mono = false,
  ) {
    this.content = content;
    this.color = color;
    this.mono = mono;
  }
}

/**
 * What an object initializer may set on every node: the C# `VisualNode` members a transpiled initializer reaches, which
 * each node's config extends, or intersects when the constructor writes it in place. Each config repeated a few of them
 * by hand and lacked the rest, so `new Grid(…) { Key = k }` would have failed the runtime's tsc the first time a
 * component wrote it (#1823). `Origin` and `OriginLabel` are left out on purpose: only a design-mode compilation sets
 * them, on the C# tree the design host reads.
 */
export interface VisualNodeConfig {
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
export interface SingleChildNodeConfig extends VisualNodeConfig {
  child?: VisualChild;
}

/**
 * A node's trailing config, written where its wire shape is (`nodes.ts`): every member of the shape, each one optional,
 * less what every node has (`VisualNodeConfig` holds those) and what the constructor or the config says in the class's
 * own types (`Taken`). A member is declared ONCE, so the shape and the class that builds it cannot disagree on it.
 */
export type ConfigOf<Wire extends VisualNodeValue, Taken extends keyof Wire = never> = Partial<
  Omit<Wire, keyof VisualNodeValue | Taken>
>;

/**
 * What a C# initializer hands a `BoxStyle`: every member of the class, each one optional, and the two sizes and the two
 * caps also as the number C#'s implicit float conversion leaves, which the constructor turns into a fixed size. It is
 * written from the class, as `ConfigOf` is from a wire shape, so a member is declared ONCE and the two cannot disagree
 * on it.
 */
type BoxStyleConfig = Partial<Omit<BoxStyle, 'width' | 'height' | 'maxWidth' | 'maxHeight' | 'background'>> & {
  background?: Brush | ColorTokenValue | null;
  width?: SizeValue | number;
  height?: SizeValue | number;
  /** A SizeValue in C# (a cap can be the window less an inset), or the number its implicit float
   * conversion leaves, which the constructor makes the fixed size C# made. */
  maxWidth?: SizeValue | number;
  maxHeight?: SizeValue | number;
};

/** Mirror of the C# `BoxStyle` record — constructed from the transpiled initializer config object.
 * Raw numbers normalize to fixed sizes (C#'s implicit float→SizeValue conversion). */
export class BoxStyle implements Settled {
  width: SizeValue = SizeValue.hug;
  height: SizeValue = SizeValue.hug;
  minWidth = 0;
  minHeight = 0;
  /** The C# `SizeValue` caps, Hug (unbounded) unless set. A number is the size its float converts to, a zero
   * included: C# makes `MaxWidth = 0` a box zero wide, and so does the twin (#2418). */
  maxWidth: SizeValue = SizeValue.hug;
  maxHeight: SizeValue = SizeValue.hug;
  padding: EdgeInsetsValue = new EdgeInsets();
  /** What the box is filled with (C# `BoxStyle.Background`): null paints nothing. */
  background?: Brush | null;
  /** What the text and icons inside that name no colour inherit (C# `BoxStyle.Foreground`, #614). */
  foreground?: ColorTokenValue | null;
  /** What the text and icons inside that name no role, line limit, alignment or size take (C# `BoxStyle.Content`, #1577). */
  content?: ContentStyle | null;
  cornerRadius: CornerRadii = new CornerRadii();
  /** The box's border (C# `BoxStyle.Border`, #712). */
  border: Border = new Border();
  elevation = 0;
  clip = false;
  /** Spec S1 group opacity (null = opaque). */
  opacity?: number | null;
  /** Spec S3 frosted glass (0 = none). */
  backdropBlur = 0;
  /** The box's own shadows, the first on top (C# `BoxStyle.Shadows`, #2482); null = none. */
  shadows: ShadowSpec[] | null = null;
  /** Element blur (this box's own pixels). */
  blur = 0;
  /** Spec S1 static transform (the Transform2D wire shape). */
  transform?: unknown;
  /** Spec S1 aspect-ratio constraint (0 = none). */
  aspectRatio = 0;
  /** Spec S6: animates changes to the covered channels (null = snap). */
  transition?: TransitionSpec | null;
  /** Spec S5 state diffs: the box's own hover, and its control's focus and press. */
  hover?: StyleDiff | null;
  focus?: StyleDiff | null;
  pressed?: StyleDiff | null;
  /** While the control holds text (C# `BoxStyle.Populated`, #3010). */
  populated?: StyleDiff | null;
  /** The nearest pinned header's scroll (C# `BoxStyle.Scrolled`, #1769). */
  scrolled?: StyleDiff | null;
  /** The nearest collapsing header's collapse (C# `BoxStyle.Collapsed`, #1558). */
  collapsed?: StyleDiff | null;
  /** CSS cursor mirror — the C# PointerCursor member name in camelCase ('crosshair', 'colResize'). */
  cursor = 'default';

  constructor(config?: BoxStyleConfig) {
    if (config) initialize(this, config);
  }

  /** C# `BoxStyle.RequireCollapsedBorder`: a collapsed border of another shape than the box's own is refused. */
  requireCollapsedBorder(): void {
    if (this.collapsed?.border != null) requireCollapsedShape(this.border, this.collapsed.border);
  }

  $settle(set?: object): void {
    // A number arrives raw: C#'s float to SizeValue conversion passes through, and the twin makes it the size C#
    // made (SizeSeamsTests holds every member a number reaches this way, #2418).
    this.width = SizeValue.from(this.width);
    this.height = SizeValue.from(this.height);
    this.maxWidth = SizeValue.from(this.maxWidth);
    this.maxHeight = SizeValue.from(this.maxHeight);
    // A bare token passed through C#'s conversion is the solid C# made, and a tile sized by neither is refused.
    if (this.background !== undefined) this.background = sized(Brush.from(this.background));
    drawable(this.shadows);
    // The C# `Collapsed` init accessor's refusals: only one plain colour interpolates, and a border width moves layout.
    const collapsed = this.collapsed?.background;
    if (collapsed != null && !(collapsed.brushKind === 'solid' && collapsed.area === 'border' && collapsed.clipTo === 'border')) {
      throw invalidArgument(
        "A collapsed look's Background is one plain colour: a gradient or artwork does not interpolate between two looks, and neither does where a fill is laid or clipped.",
        'Background',
      );
    }
    // A collapsed border blends colours alone, so whichever of the two is written second is checked against the other.
    if (!this.border.isNone || (set != null && 'border' in set && !('collapsed' in set))) this.requireCollapsedBorder();
    if (this.collapsed?.type != null) {
      throw invalidArgument(
        'A collapsed look cannot set Type: a text set again moves layout, and a collapse moves only paint.',
        'Collapsed',
      );
    }
    if (this.collapsed?.width != null || this.collapsed?.height != null) {
      throw exception(
        'System.ArgumentException',
        `A collapsed look cannot set ${this.collapsed.width != null ? 'Width' : 'Height'}: ` +
          "a state's size lays the box's content out again, and a collapse moves only paint. (Parameter 'Collapsed')",
      );
    }
  }

  /** C# `default(BoxStyle)`: a style built with no arguments, whose C# struct starts no member with a value of its own. */
  static $zero(): BoxStyle {
    return new BoxStyle();
  }
}

export class Box extends VisualNode {
  readonly nodeKind = 'box';
  style: BoxStyle;
  child: VisualChild | null;

  constructor(
    style: BoxStyle = BoxStyle.$zero(),
    child: VisualChild | null = null,
    config?: EqConfig,
  ) {
    super();
    this.style = style;
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/**
 * Each distance of `node` as the `Space` its C# member is, where the node states it. Called once the node's config is laid
 * over it: an initializer hands the number a literal crosses as (`[ConversionPassesThrough]`), and a member read back has
 * to answer the same on both sides.
 */
export function distances<T extends VisualNode>(node: T, names: readonly (keyof T)[]): void {
  const held = node as Record<keyof T, SpaceLike | null | undefined>;
  for (const name of names) if (held[name] != null) held[name] = Space.from(held[name]);
}

/**
 * What an object initializer sets on a node with a width and a height, each of which arrives as the number C#'s
 * conversion took and is held as the size it made.
 */
export function assignSized(node: { width: SizeValue; height: SizeValue }, config: object | null | undefined): void {
  if (!config) return;
  Object.assign(node, config);
  node.width = SizeValue.from(node.width);
  node.height = SizeValue.from(node.height);
}

interface FlexConfig extends VisualNodeConfig {
  /** Also a constructor parameter: an initializer that sets it reaches the config (#1823). */
  gap?: SpaceLike;
  main?: MainAlignValue;
  cross?: CrossAlignValue;
  wrap?: boolean;
  runGap?: SpaceLike | null;
  padding?: EdgeInsetsValue;
  width?: SizeValue | number;
  height?: SizeValue | number;
  background?: Brush | ColorTokenValue | null;
  cornerRadius?: CornerRadii;
}

/**
 * What the nodes that hold a list of children share: `Row`, `Column`, `Grid` and `Stack`. A `foreach` over a container
 * walks its children, as the C# `IEnumerable<VisualNode>` of a flex node and of a grid does.
 */
abstract class ContainerNode extends VisualNode {
  children: VisualChild[] = [];

  add(child: VisualChild): void {
    listAdd(this.children, child);
  }

  /** C# twin of `VisualNodeExtensions.With` — add a child and hand the container back. */
  with(child: VisualChild): this {
    this.add(child);
    return this;
  }

  getEnumerator(): IterableIterator<VisualChild> {
    return listWalk(this.children);
  }

  [Symbol.iterator](): IterableIterator<VisualChild> {
    return this.getEnumerator();
  }
}

abstract class FlexNode extends ContainerNode {
  gap: Space;
  /** Spec S3 flow wrapping (children keep natural size; lines stack with runGap). */
  wrap = false;
  runGap?: Space | null;
  main: MainAlignValue = 'start';
  /** Per-subclass default (Row=center, Column=stretch — spec A2), set by the BASE ctor: a derived
   * field initializer would run AFTER super() and silently overwrite the config's explicit value
   * (the ES2022 class-field order) — the exact hydration bug the e2e identity test caught. */
  cross: CrossAlignValue;
  padding: EdgeInsetsValue = new EdgeInsets();
  width: SizeValue = SizeValue.hug;
  height: SizeValue = SizeValue.hug;
  background?: Brush | null;
  cornerRadius: CornerRadii = new CornerRadii();

  protected constructor(gap: SpaceLike, defaultCross: CrossAlignValue, config?: FlexConfig) {
    super();
    this.gap = Space.from(gap);
    this.cross = defaultCross;
    assignSized(this, config);
    distances<FlexNode>(this, ['gap', 'runGap']);
    // A bare token passed through C#'s conversion is the solid C# made.
    if (this.background !== undefined) this.background = sized(Brush.from(this.background));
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
  gap: Space;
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
  scrimStyle: BoxStyle | BoxStyleValue | null = null;
  /** Open/close motion (C# twin): panel + scrim stay MOUNTED and glide between states. */
  motion: TransitionSpec | null = null;

  // Every knob is a constructor parameter, in the C# order, as the factory mirrors it (#2140).
  constructor(
    anchor: VisualChild,
    panel: VisualChild,
    placement: AnchorPlacementValue | string = 'bottomStart',
    at: Point | null = null,
    // Null is `Space.S1`, the number 4 while that is a constant, as the C# constructor reads it.
    gap: SpaceLike | null = null,
    open = false,
    onDismiss: (() => void) | null = null,
    matchAnchorWidth = false,
    openOnHover = false,
    panelRole = 'none',
    activeIndex = -1,
    describesAnchor = false,
    scrimStyle: BoxStyle | BoxStyleValue | null = null,
    motion: TransitionSpec | null = null,
    config?: VisualNodeConfig & {
      // Also constructor parameters: an initializer that sets one reaches the config (#1823).
      anchor?: VisualChild;
      panel?: VisualChild;
    },
  ) {
    super();
    this.anchor = anchor;
    this.panel = panel;
    this.placement = placement;
    this.at = at;
    this.gap = Space.from(gap ?? 4);
    this.open = open;
    this.onDismiss = onDismiss;
    this.matchAnchorWidth = matchAnchorWidth;
    this.openOnHover = openOnHover;
    this.panelRole = panelRole;
    this.activeIndex = activeIndex;
    this.describesAnchor = describesAnchor;
    this.scrimStyle = scrimStyle;
    this.motion = motion;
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

  // Every knob is a constructor parameter, in the C# order, as the factory mirrors it (#2149).
  constructor(
    readonly child: VisualChild,
    onReleased: ((offset: number) => void) | null = null,
    axis = 'vertical',
    min = 0,
    max = 0,
    restOffset = 0,
    onMoved: ((offset: number) => void) | null = null,
    normalized = false,
    follows = true,
    config?: SingleChildNodeConfig,
  ) {
    super();
    this.onReleased = onReleased;
    this.axis = axis;
    this.min = min;
    this.max = max;
    this.restOffset = restOffset;
    this.onMoved = onMoved;
    this.normalized = normalized;
    this.follows = follows;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `SafeArea` — the system's own margins, which only the host knows. */
export class SafeArea extends VisualNode {
  readonly nodeKind = 'safeArea';
  extra: EdgeInsets = EdgeInsets.zero;

  constructor(
    readonly child: VisualChild,
    readonly edges = 15,
    config?: SingleChildNodeConfig & { edges?: number; extra?: EdgeInsets },
  ) {
    super();
    if (config) Object.assign(this, config);
  }
}

export class Pinned extends VisualNode implements Settled {
  /** C# `Pinned.ScrolledThreshold`: how far, in dp, a header's surface scrolls before its scrolled style applies. */
  static readonly scrolledThreshold = 8;
  readonly nodeKind = 'pinned';
  float = false;
  /** C# `Pinned.CollapseExtent`: how much of the header scrolls away before it pins (dp). */
  collapseExtent = 0;
  scrolledStyle: StyleDiff | null = null;
  /** Spec S6: animates the swap into/out of `scrolledStyle` (null = snap). */
  transition: TransitionSpec | null = null;

  readonly offset: Space;

  constructor(
    readonly child: VisualChild,
    offset: SpaceLike = 0,
    config?: SingleChildNodeConfig & {
      // Also constructor parameters: an initializer that sets one reaches the config (#1823).
      offset?: SpaceLike;
      float?: boolean;
      collapseExtent?: number;
      scrolledStyle?: StyleDiff | null;
      transition?: TransitionSpec | null;
    },
  ) {
    super();
    this.offset = Space.from(offset);
    initialize(this, config);
  }

  $settle(): void {
    distances<Pinned>(this, ['offset']);
    // The C# `CollapseExtent` init accessor's refusal: NaN and infinity are no distance either.
    if (!Number.isFinite(this.collapseExtent) || this.collapseExtent < 0) {
      throw refusedSingle('CollapseExtent', this.collapseExtent, 'A header collapses by a distance of zero or more, and never by less than none.');
    }
    // And the C# `ScrolledStyle` init accessor's: a header hands no type down.
    if (this.scrolledStyle?.type != null) {
      throw invalidArgument(
        "A header's scrolled style cannot set Type: a header hands no type down. " +
          'A box inside it sets one in its own Scrolled look.',
        'ScrolledStyle',
      );
    }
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
    throwIfNull(id, 'id');
    throwIfNull(child, 'child');
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `GridTrack` statics. */
export class GridTrack {
  /** The narrowest a flexible or an auto-fill track may be, in dp; 0 for every other track. */
  readonly min: number = 0;
  /** Whether this track repeats as often as it fits (`autoFill`). */
  readonly repeats: boolean = false;

  constructor(
    readonly kind: 'fixed' | 'fill' | 'hug',
    readonly value: number,
  ) {}

  static fixed(dp: number): GridTrack {
    return new GridTrack('fixed', dp);
  }
  static flex(weight = 1, min = 0): GridTrack {
    // The C# refusal, word for word.
    if (!(min >= 0) || !Number.isFinite(min)) throw refused('min', 'A flexible track needs a finite minimum of at least 0dp.');
    return Object.assign(new GridTrack('fill', weight), { min });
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
    if (!(min >= 1) || !Number.isFinite(min)) throw refused('min', 'An auto-fill track needs a finite minimum of at least 1dp.');
    if (!(weight >= 1) || !Number.isFinite(weight)) throw refused('weight', 'An auto-fill track needs a finite weight of at least 1.');
    return Object.assign(new GridTrack('fill', weight), { min, repeats: true });
  }

  /** C# `default(GridTrack)`. */
  static $zero(): GridTrack {
    return new GridTrack('hug', 0);
  }
}

interface GridConfig extends VisualNodeConfig {
  /** Also a constructor parameter: an initializer that sets it reaches the config (#1823). */
  gap?: SpaceLike;
  rowGap?: SpaceLike | null;
  padding?: EdgeInsetsValue;
  width?: SizeValue | number;
  height?: SizeValue | number;
}

/** Mirror of the C# `Grid` (spec S4). */
export class Grid extends ContainerNode {
  readonly nodeKind = 'grid';
  columns: GridTrack[];
  gap: Space;
  rowGap?: Space | null;
  padding: EdgeInsetsValue = new EdgeInsets();
  width: SizeValue = SizeValue.hug;
  height: SizeValue = SizeValue.hug;

  constructor(columns: GridTrack[], gap: SpaceLike = 0, rowGap: SpaceLike | null = null, config?: GridConfig) {
    super();
    // The C# constructor's refusal, word for word: an auto-fill track is the whole column list.
    if (receiver(columns).length > 1 && columns.some((c) => c.repeats))
      throw invalidArgument(
        "An auto-fill track (GridTrack.AutoFill) is the grid's whole column list; it cannot stand beside another track.",
        'columns',
      );
    this.columns = columns;
    this.gap = Space.from(gap);
    this.rowGap = rowGap === null ? null : Space.from(rowGap);
    assignSized(this, config);
    distances<Grid>(this, ['gap', 'rowGap']);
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
  runGap: SpaceLike | null | undefined,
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
    gap: SpaceLike = 0,
    main?: string | FlexConfig,
    cross?: string,
    wrap?: boolean,
    runGap?: SpaceLike | null,
    padding?: EdgeInsetsValue | null,
    config?: FlexConfig,
  ) {
    super(gap, 'center', flexArgs(main, cross, wrap, runGap, padding, config));
  }
}

export class Column extends FlexNode {
  readonly nodeKind = 'column';

  constructor(
    gap: SpaceLike = 0,
    main?: string | FlexConfig,
    cross?: string,
    wrap?: boolean,
    runGap?: SpaceLike | null,
    padding?: EdgeInsetsValue | null,
    config?: FlexConfig,
  ) {
    super(gap, 'stretch', flexArgs(main, cross, wrap, runGap, padding, config));
  }
}

/** What `Text` and `MergeSemantics` say of a level that no heading has. */
const HEADING_LEVELS =
  "A heading level is 1 to 6 — HTML has six, and every other target's outline is read from the same number.";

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
  /** Tabular figures (tnum) — a changing number must not shift its row. */
  tabular?: boolean;
  /** Line alignment within the paragraph ('start' | 'center' | 'end'). */
  align?: string;
  // Italic, the semantics exclusion, the runs, the gradient and the transition are constructor parameters only, as
  // C# has no initializer for them (#2147).
}

export class Text extends VisualNode implements Settled {
  readonly nodeKind = 'text';
  content: string;
  /** Null takes the role of the box around it, and `bodyL` where none states one (C# `Text.Role`, #1577). */
  role: string | null;
  color: ColorTokenValue | null;
  /** Null takes the box's line limit, and none where none states one. */
  maxLines: number | null;
  styleOverride: TypeStyleValue | null = null;
  gradient: Gradient | null = null;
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
   *
   * The shapes are exclusive: a config in the `align` slot ends the positional list, so no knob after
   * it is read (#2147). Italic, the semantics exclusion, the runs, the gradient and the transition
   * are positional only, since C# has no initializer for them.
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
    // The knobs after the heading level are constructor parameters too, in the C# order (#2147).
    italic?: boolean,
    excludeFromSemantics?: boolean,
    spans?: import('./nodes').TextRunValue[] | null,
    gradient?: Gradient | null,
    transition?: TransitionSpec | null,
    config?: TextConfig,
  ) {
    super();
    this.content = content;
    this.role = role;
    this.color = color;
    this.maxLines = maxLines;
    if (typeof align === 'object' && align !== null) {
      initialize(this, align);
    } else {
      if (align !== undefined) this.align = align;
      if (mono !== undefined) this.mono = mono;
      if (tabular !== undefined) this.tabular = tabular;
      if (styleOverride !== undefined && styleOverride !== null) this.styleOverride = styleOverride;
      if (headingLevel !== undefined) this.headingLevel = headingLevel;
      if (italic !== undefined) this.italic = italic;
      if (excludeFromSemantics !== undefined) this.excludeFromSemantics = excludeFromSemantics;
      if (spans !== undefined) this.spans = spans;
      if (gradient !== undefined) this.gradient = gradient;
      if (transition !== undefined) this.transition = transition;
      initialize(this, config);
    }
  }

  /**
   * A heading level as the C# `Text` accepts it, 1 to 6, or 0 for text that is not a heading, whichever path wrote it:
   * the positional argument, the config in the align slot or the trailing one the C# object initializer becomes. The
   * lowering is the other half and behaves differently on purpose: it reads plain objects that may predate the field,
   * so it degrades rather than taking the page down.
   */
  $settle(): void {
    const level = this.headingLevel;
    if (!Number.isInteger(level) || level < 0 || level > 6) {
      throw refusedInt32('HeadingLevel', level, `${HEADING_LEVELS} 0 is text that is not a heading.`);
    }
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
  /** False: a press leaves the keyboard where it is, and the pressable leaves the Tab order. */
  canRequestFocus = true;
  role = 'button';
  /** Where a tree item stands (C# `Pressable.TreePlace`), or null. */
  treePlace: TreePlace | null = null;

  // Every knob is a constructor parameter, in the C# order, as the factory mirrors it (#2143).
  constructor(
    child: VisualChild,
    onPressed: (() => void) | null = null,
    label: string | null = null,
    selected: boolean | null = null,
    disabled = false,
    expanded: boolean | null = null,
    role = 'button',
    canRequestFocus = true,
    mixed = false,
    treePlace: TreePlace | null = null,
    config?: SingleChildNodeConfig,
  ) {
    super();
    this.child = child;
    this.onPressed = onPressed;
    this.label = label;
    this.selected = selected;
    this.disabled = disabled;
    this.expanded = expanded;
    this.role = role;
    this.canRequestFocus = canRequestFocus;
    this.mixed = mixed;
    this.treePlace = treePlace;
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
    throwIfNull(child, 'child');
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
    throwIfNull(value, 'value');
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
export class InView extends VisualNode implements Settled {
  readonly nodeKind = 'inView';
  child: VisualChild;
  onChanged: (visible: boolean) => void;
  threshold = 0;

  constructor(child: VisualChild, onChanged: (visible: boolean) => void, config?: EqConfig) {
    super();
    this.child = child;
    this.onChanged = onChanged;
    initialize(this, config);
  }

  $settle(): void {
    // The C# `Threshold` init accessor's refusal, NaN's included: a browser's observer throws at any other, in the commit that
    // attaches every InView of the page.
    if (!(this.threshold >= 0 && this.threshold <= 1)) {
      throw refusedSingle('Threshold', this.threshold, 'A threshold is the part of the child that has to show, from 0, any sliver of it, to 1, all of it.');
    }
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

  // Every knob is a constructor parameter, in the C# order, as the factory mirrors it (#2143).
  constructor(
    destination: string,
    child: VisualChild,
    label: string | null = null,
    current = false,
    opensBeside = false,
    keepsPosition = false,
    config?: SingleChildNodeConfig,
  ) {
    super();
    this.destination = destination;
    this.child = child;
    this.label = label;
    this.current = current;
    this.opensBeside = opensBeside;
    this.keepsPosition = keepsPosition;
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

// `value`, `onChanged` and the rest of the constructor's parameters are also here: an initializer that sets one reaches
// the config (#1823).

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
  disabled = false;
  obscure = false;
  /** What the field takes: its keyboard, its autofill, and that a value is no prose. */
  kind: TextEntryKindValue = 'text';
  /** The rule every edit passes through before it lands (#1966); null takes edits as made. */
  formatter: ITextInputFormatter | null = null;
  /** The type role it names, else the box's (C# `TextEntry.Role`, #3010). */
  role: string | null = null;
  selectOnFocus = false;
  lines = 1;
  /** False where the field draws the placeholder itself (C# `TextEntry.DrawsPlaceholder`). */
  drawsPlaceholder = true;
  /** Read and not changed (C# `TextEntry.ReadOnly`). */
  readOnly = false;

  /** Every knob is a parameter, as the C# constructor takes it (#2142); the config carries only a node's own. */
  constructor(
    value: string,
    onChanged: ((value: string) => void) | null = null,
    label: string | null = null,
    placeholder: string | null = null,
    disabled = false,
    obscure = false,
    description: string | null = null,
    invalid = false,
    onSubmit: (() => void) | null = null,
    kind: TextEntryKindValue = 'text',
    formatter: ITextInputFormatter | null = null,
    role: string | null = null,
    selectOnFocus = false,
    lines = 1,
    drawsPlaceholder = true,
    readOnly = false,
    config?: VisualNodeConfig,
  ) {
    super();
    this.value = value;
    this.onChanged = onChanged;
    this.label = label;
    this.placeholder = placeholder;
    this.disabled = disabled;
    this.obscure = obscure;
    this.description = description;
    this.invalid = invalid;
    this.onSubmit = onSubmit;
    this.kind = kind;
    this.formatter = formatter;
    this.role = role;
    this.selectOnFocus = selectOnFocus;
    this.lines = lines;
    this.drawsPlaceholder = drawsPlaceholder;
    this.readOnly = readOnly;
    if (config) Object.assign(this, config);
  }
}

/** Mirror of the C# `KeyChord` record struct: a DOM key name + [Flags] KeyModifiers (numeric). */
export class KeyChord {
  key: string;
  modifiers: number;

  constructor(key: string, modifiers = 0) {
    this.key = key;
    this.modifiers = modifiers;
  }

  /** C# twin: `KeyChord.Command("k")` — ⌘K on Apple, Ctrl+K elsewhere. */
  static command(key: string): KeyChord {
    return new KeyChord(key, KeyModifiers.command);
  }

  static readonly escape = new KeyChord('Escape');
  static readonly enter = new KeyChord('Enter');
  static readonly arrowUp = new KeyChord('ArrowUp');
  static readonly arrowRight = new KeyChord('ArrowRight');
  static readonly arrowDown = new KeyChord('ArrowDown');
  static readonly arrowLeft = new KeyChord('ArrowLeft');

  /** C# `default(KeyChord)`. */
  static $zero(): KeyChord {
    return new KeyChord(null!);
  }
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
  onPressed: () => void;
  /** Only while the keyboard focus is inside this subtree: a component's own chord. */
  focusScoped = false;
  /** Whether the chord answers at all (C# `Shortcut.Enabled`): off, it stays in the tree and the key
   * goes on to whatever else would take it. */
  enabled = true;
  /** The keyboard tradition the chord belongs to (C# `Shortcut.Convention`); null for both. */
  convention: KeyboardConventionValue | null = null;

  constructor(
    child: VisualChild,
    chord: KeyChord,
    onPressed: () => void,
    focusScoped = false,
    enabled = true,
    convention: KeyboardConventionValue | null = null,
    config?: EqConfig,
  ) {
    super();
    this.child = child;
    this.chord = chord;
    this.onPressed = onPressed;
    this.focusScoped = focusScoped;
    this.enabled = enabled;
    this.convention = convention;
    if (config) Object.assign(this, config);
  }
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
  ) {
    this.channels = channels;
    this.durationMs = durationMs;
    this.delayMs = delayMs;
  }

  /** C# twin: `TransitionSpec.Of(channels, Motion.Press)` — a NAMED role, duration AND curve. */
  static of(channels: number, motion: MotionSpec): TransitionSpec {
    return Object.assign(new TransitionSpec(channels, motion.durationMs, 0), { easing: motion.curve });
  }

  /** C# twin: `TransitionSpec.Colors()` — the ubiquitous hover-tint glide (fast feedback). */
  static colors(durationMs: number = Motion.fastMs): TransitionSpec {
    return new TransitionSpec(StyleChannels.colors, durationMs);
  }

  /** C# twin: `TransitionSpec.All(200)`. */
  static all(durationMs: number = Motion.baseMs): TransitionSpec {
    return new TransitionSpec(StyleChannels.all, durationMs);
  }

  /** C# `default(TransitionSpec)`: no channel, no time and the curve of four zeros. */
  static $zero(): TransitionSpec {
    return Object.assign(new TransitionSpec(0, 0), { easing: NO_CURVE });
  }
}

/** Which kind a brush is (the C# `BrushKind`, written by EqJson): what the lowering switches on, with an exhaustive
 * check, so a kind added to the set fails the type check until it is drawn, as the C# visitor fails the build. */
type BrushKindName = 'solid' | 'linear' | 'radial' | 'grid' | 'drawing' | 'image' | 'layered';

/** A copy of `brush`, of its own class, with `patch` written through it: what `with` does to a C# brush. */
function patched<T extends Brush>(brush: T, patch: object): T {
  return Object.assign(Object.create(Object.getPrototypeOf(brush)) as T, brush, patch);
}

/**
 * Mirror of the C# `Brush` (#2528): what a box, a flex container or a text is filled with — a colour, a gradient,
 * repeating artwork, or several over one another. A CLOSED set, told apart by `brushKind`.
 *
 * A colour is a brush: C#'s conversion from a `ColorToken` passes through into the construction of a twin, so
 * `BoxStyle`, `StyleDiff` and `FlexNode` take what they are handed through {@link Brush.from}, which makes a bare token
 * a solid. `area` and `clipTo` are accessors over `$` stores, so a layered brush can set them on its layers.
 */
export abstract class Brush {
  abstract readonly brushKind: BrushKindName;

  protected $area: BoxAreaValue = 'border';
  protected $clipTo: BoxAreaValue = 'border';

  /** Where the brush is placed: the whole box by default, the padding area for a pattern. */
  get area(): BoxAreaValue {
    return this.$area;
  }

  set area(value: BoxAreaValue) {
    this.$area = value;
  }

  /** Where the brush is clipped: the whole box by default. */
  get clipTo(): BoxAreaValue {
    return this.$clipTo;
  }

  set clipTo(value: BoxAreaValue) {
    this.$clipTo = value;
  }

  /**
   * What the browser sends a server action (C# `EqJson`): the members under their names, the areas among them, which the
   * twin keeps in stores behind accessors so a layered brush can set them on its layers.
   */
  toJSON(): Record<string, unknown> {
    return twinJson(this);
  }

  /**
   * Every colour the brush paints with, in its own order (C# `Brush.Colors`): the one a solid and a grid hold in `color`,
   * and none for an image. A kind that holds its colours elsewhere answers for itself.
   */
  get colors(): ColorToken[] {
    // By the member and not by its value: `default(ColorToken)` is a colour the brush paints with, and crosses as undefined.
    return 'color' in this ? [this.color as ColorToken] : [];
  }

  /** The same brush painting with `colors`, given in {@link colors}' order, everything else kept. */
  withColors(colors: readonly ColorToken[]): Brush {
    throwIfNull(colors, 'colors');
    const painted = this.colors.length;
    if (colors.length !== painted) {
      throw invalidArgument(`This brush paints with ${painted} colour(s), and ${colors.length} were given.`, 'colors');
    }
    return this.repaint(colors);
  }

  /** The kind's half of {@link withColors}, handed as many colours as it paints with. */
  protected repaint(colors: readonly ColorToken[]): Brush {
    return colors.length === 0 ? this : patched(this, { color: colors[0] });
  }

  /** The brush with every colour's alpha scaled by `opacity` (C# `Brush.WithOpacity`). */
  withOpacity(opacity: number): Brush {
    return this.repaint(this.colors.map((color) => color.withOpacity(opacity)));
  }

  /** A value where a brush is taken: a brush as it is, a bare token as a solid, and nothing as nothing. */
  static from(value: Brush | ColorTokenValue | null | undefined): Brush | null | undefined {
    if (value == null) return value;
    return value instanceof Brush ? value : new SolidBrush(value as ColorToken);
  }

  /** C#'s conversion from a `ColorToken` and from a `ColorToken?`, which eqc calls wherever no twin takes the token. */
  static fromColorToken(color: ColorToken | null): SolidBrush | null {
    return color == null ? null : new SolidBrush(color);
  }

  /** C# `Brush.Solid`. */
  static solid(color: ColorToken): SolidBrush {
    return new SolidBrush(color);
  }

  /** C# `Brush.Linear`. */
  static linear(line: GradientLine, stops: readonly GradientStop[]): LinearGradient {
    return new LinearGradient(line, stops);
  }

  /** C# `Brush.Radial`, both of them: with a centre and an extent, or the middle out to the farthest corner. */
  static radial(first: Point | readonly GradientStop[], extent?: RadialExtent, stops?: readonly GradientStop[]): RadialGradient {
    return first instanceof Point
      ? new RadialGradient(first, extent!, stops!)
      : new RadialGradient(new Point(0.5, 0.5), RadialExtent.farthestCorner, first);
  }

  /** C# `Brush.Layered`. */
  static layered(layers: readonly Brush[]): LayeredBrush {
    return new LayeredBrush(layers);
  }

  /** Which twin a payload is, from the kind it carries as data (#1938, #2528). */
  static $kindOf(value: Readonly<Record<string, unknown>>) {
    switch (value.brushKind) {
      case 'solid':
        return SolidBrush;
      case 'linear':
        return LinearGradient;
      case 'radial':
        return RadialGradient;
      case 'grid':
        return GridPattern;
      case 'drawing':
        return DrawingPattern;
      case 'image':
        return ImagePattern;
      case 'layered':
        return LayeredBrush;
      default:
        return undefined;
    }
  }

  /**
   * A payload that is no kind's object: a solid, which crosses as the token it holds, so the bytes of a fill written
   * before a fill was a brush did not change. Undefined for a payload that names its kind.
   */
  static $revive(value: unknown): SolidBrush | undefined {
    if (typeof value !== 'object' || value === null || 'brushKind' in value) return undefined;
    return new SolidBrush(hydrate(value, ColorToken) as ColorToken);
  }
}

/** A point of a brush as it comes back from the wire: its coordinates the singles C# holds. */
function pointSpec(): HydrationSpec {
  return { members: { x: 'single', y: 'single' }, of: Point };
}

/** Mirror of the C# `SolidBrush`: one colour. */
export class SolidBrush extends Brush {
  static get $hydration(): Readonly<Record<string, HydrationSpec>> {
    return { color: ColorToken };
  }

  readonly brushKind = 'solid' as const;
  readonly color: ColorToken;

  constructor(color: ColorToken) {
    super();
    this.color = color;
  }
}

/** Mirror of the C# `GradientStop`: a colour, and where along the gradient it stands, or null for CSS's place. */
export class GradientStop {
  static get $hydration(): Readonly<Record<string, HydrationSpec>> {
    return { color: ColorToken, offset: 'single' };
  }

  readonly color: ColorToken;
  readonly offset: number | null;

  constructor(color: ColorToken = new ColorToken({ r: 0, g: 0, b: 0, a: 0 }), offset: number | null = null) {
    this.color = color;
    this.offset = offset == null ? null : Math.fround(offset);
  }

  /** C#'s conversion from a colour: a stop with no offset of its own. */
  static fromColorToken(color: ColorToken): GradientStop {
    return new GradientStop(color);
  }

  /** C# `default(GradientStop)`. */
  static $zero(): GradientStop {
    return new GradientStop();
  }
}

/** Mirror of the C# `GradientLine`: toward a side or corner (the default, toward right), at an angle, or between two
 * points of the box. */
export class GradientLine {
  static get $hydration(): Readonly<Record<string, HydrationSpec>> {
    return { degrees: 'single', start: pointSpec(), end: pointSpec() };
  }

  readonly kind: 'direction' | 'angle' | 'between' = 'direction';
  readonly direction: GradientDirectionValue = 'toRight';
  readonly degrees: number = 0;
  readonly start: Point = new Point(0, 0);
  readonly end: Point = new Point(0, 0);

  constructor(config?: EqConfig) {
    if (config) Object.assign(this, config);
  }

  /** C# `GradientLine.Angle`: degrees clockwise from toward the top. */
  static angle(degrees: number): GradientLine {
    const single = Math.fround(degrees);
    if (!OpacityGradient.holds(single)) {
      throw refusedSingle('degrees', single, "A gradient's angle is a finite number of degrees, clockwise from toward the top, at most a million either way.");
    }
    return new GradientLine({ kind: 'angle', degrees: single });
  }

  /** C# `GradientLine.Between`: from one point of the box to another, as fractions of it. */
  static between(start: Point, end: Point): GradientLine {
    for (const [point, name] of [[start, 'start'], [end, 'end']] as const) {
      if (!(OpacityGradient.holds(point.x) && OpacityGradient.holds(point.y))) {
        throw refusedPoint(name, point, "A gradient's point is a finite fraction of the box on each axis, at most a million either way.");
      }
    }
    if (start.x === end.x && start.y === end.y) {
      throw refusedPoint('end', end, "A gradient's line needs two different points: between one point and itself there is no direction to change along.");
    }
    return new GradientLine({ kind: 'between', start, end });
  }

  /** C#'s conversion from a side or corner. */
  static fromGradientDirection(direction: GradientDirectionValue): GradientLine {
    return new GradientLine({ direction });
  }

  /** C# `default(GradientLine)`: toward the right. */
  static $zero(): GradientLine {
    return new GradientLine();
  }
}

/** Mirror of the C# `Gradient`: a brush whose colour changes along a list of stops. */
export abstract class Gradient extends Brush {
  /** The stops as they were written. */
  readonly stops: GradientStop[];

  protected constructor(stops: readonly GradientStop[]) {
    super();
    throwIfNull(stops, 'stops');
    if (stops.length === 0) {
      throw exception('System.ArgumentOutOfRangeException', 'A gradient needs at least one stop: with none there is no colour to give any point.', {
        paramName: 'stops',
        actualValue: stops,
      });
    }
    for (const { offset } of stops) {
      if (offset != null && !OpacityGradient.holds(offset)) {
        throw refusedSingle('stops', offset, "A gradient's stop sits at a finite offset along the gradient, at most a million either way.");
      }
    }
    this.stops = [...stops];
  }

  /**
   * The stops after CSS's fix-up, each with its offset (C# `Gradient.Resolved`, in the same float arithmetic): the
   * ends at 0 and 1, nothing before what came earlier, and the runs with no offset spread between the placed stops.
   * Derived from `stops`, so a gradient rebuilt from the wire answers it from the stops it was given.
   */
  get resolved(): GradientStop[] {
    const offsets: (number | null)[] = this.stops.map((stop) => stop.offset);
    const last = offsets.length - 1;
    offsets[0] ??= 0;
    offsets[last] ??= 1;
    let floor = Number.NEGATIVE_INFINITY;
    for (let i = 0; i <= last; i++) {
      const offset = offsets[i];
      if (offset == null) continue;
      floor = Math.max(floor, offset);
      offsets[i] = floor;
    }
    let placed = 0;
    for (let i = 1; i <= last; i++) {
      const next = offsets[i];
      if (next == null) continue;
      const from = offsets[placed]!;
      const steps = i - placed;
      for (let j = 1; j < steps; j++) {
        offsets[placed + j] = Math.fround(from + Math.fround(Math.fround(Math.fround(next - from) * j) / steps));
      }
      placed = i;
    }
    return this.stops.map((stop, i) => new GradientStop(stop.color, offsets[i]));
  }

  override get colors(): ColorToken[] {
    return this.stops.map((stop) => stop.color);
  }

  protected override repaint(colors: readonly ColorToken[]): Brush {
    return patched(this, { stops: this.stops.map((stop, i) => new GradientStop(colors[i], stop.offset)) });
  }
}

/** Mirror of the C# `LinearGradient`: a gradient along a straight line. */
export class LinearGradient extends Gradient {
  static get $hydration(): Readonly<Record<string, HydrationSpec>> {
    return { line: GradientLine, stops: [GradientStop] };
  }

  readonly brushKind = 'linear' as const;
  readonly line: GradientLine;

  constructor(line: GradientLine, stops: readonly GradientStop[]) {
    super(stops);
    this.line = line;
  }
}

/** Mirror of the C# `RadialGradient`: a gradient out from a centre, given as fractions of the box, along an ellipse. */
export class RadialGradient extends Gradient {
  static get $hydration(): Readonly<Record<string, HydrationSpec>> {
    return { center: pointSpec(), extent: RadialExtent, stops: [GradientStop] };
  }

  readonly brushKind = 'radial' as const;
  readonly center: Point;
  readonly extent: RadialExtent;

  constructor(center: Point, extent: RadialExtent, stops: readonly GradientStop[]) {
    super(stops);
    if (!(OpacityGradient.holds(center.x) && OpacityGradient.holds(center.y))) {
      throw refusedPoint(
        'center',
        center,
        "A radial gradient's centre is a finite fraction of the box on each axis, at most a million either way: (0.5, 0.5) is its middle.",
      );
    }
    this.center = center;
    this.extent = extent;
  }
}

/**
 * Mirror of the C# `LayeredBrush`: brushes over one another, the last on top, one level deep. An `area` or a `clipTo`
 * set on it is set on every layer. The setters push only where the field already holds a value, which a brush built by
 * its constructor or copied does: one rebuilt from the wire adopts its members onto an empty object, and its layers
 * arrive with their own.
 */
export class LayeredBrush extends Brush {
  static get $hydration(): Readonly<Record<string, HydrationSpec>> {
    return { layers: [Brush] };
  }

  readonly brushKind = 'layered' as const;
  readonly layers: Brush[];

  constructor(layers: readonly Brush[]) {
    super();
    throwIfNull(layers, 'layers');
    const flat: Brush[] = [];
    for (const layer of layers) {
      if (layer == null) {
        throw exception('System.ArgumentNullException', 'A layer of a layered brush is null.', { paramName: 'layers' });
      }
      if (layer instanceof LayeredBrush) flat.push(...layer.layers);
      else flat.push(sized(Brush.from(layer))!);
    }
    if (flat.length === 0) {
      throw exception('System.ArgumentOutOfRangeException', 'A layered brush needs at least one layer: with none there is nothing to paint.', {
        paramName: 'layers',
        actualValue: layers,
      });
    }
    this.layers = flat;
  }

  override get area(): BoxAreaValue {
    return this.$area;
  }

  override set area(value: BoxAreaValue) {
    const push = this.$area !== undefined && this.layers !== undefined;
    this.$area = value;
    if (push) this.placeLayers({ area: value });
  }

  override get clipTo(): BoxAreaValue {
    return this.$clipTo;
  }

  override set clipTo(value: BoxAreaValue) {
    const push = this.$clipTo !== undefined && this.layers !== undefined;
    this.$clipTo = value;
    if (push) this.placeLayers({ clipTo: value });
  }

  private placeLayers(placement: { area?: BoxAreaValue; clipTo?: BoxAreaValue }): void {
    (this as { layers: Brush[] }).layers = this.layers.map((layer) => patched(layer, placement));
  }

  override get colors(): ColorToken[] {
    return this.layers.flatMap((layer) => layer.colors);
  }

  override withOpacity(opacity: number): Brush {
    return patched(this, { layers: this.layers.map((layer) => layer.withOpacity(opacity)) });
  }

  protected override repaint(colors: readonly ColorToken[]): Brush {
    let taken = 0;
    const layers = this.layers.map((layer) => {
      const count = layer.colors.length;
      const painted = layer.withColors(colors.slice(taken, taken + count));
      taken += count;
      return painted;
    });
    return patched(this, { layers });
  }
}

/**
 * Mirror of the C# `Pattern` (#1937): a brush of repeating artwork, placed in the padding area by default, as CSS
 * places a background image.
 */
export abstract class Pattern extends Brush {
  /** What the pattern is placed against: its box by default, or the window. */
  attachment: TileAttachmentValue = 'box';

  constructor() {
    super();
    this.$area = 'padding';
  }
}

/**
 * Mirror of the C# `GridPattern`: repeating hairline grid (square cell, token line color). The C#
 * init accessors' refusals run once the config is applied, word for word.
 */
export class GridPattern extends Pattern implements Settled {
  static get $hydration(): Readonly<Record<string, HydrationSpec>> {
    return { cell: 'single', color: ColorToken, lineWidth: 'single' };
  }

  readonly brushKind = 'grid' as const;
  cell: number;
  color: ColorToken;
  lineWidth: number;

  constructor(cell: number, color: ColorToken, lineWidth = 1) {
    super();
    this.cell = cell;
    this.color = color;
    this.lineWidth = lineWidth;
    this.$settle();
  }

  $settle(): void {
    if (!(this.cell > 0 && Number.isFinite(this.cell))) {
      throw refusedSingle('Cell', this.cell, "A grid's cell is the distance between its rules in dp, a finite number above 0.");
    }
    if (!(this.lineWidth > 0 && Number.isFinite(this.lineWidth))) {
      throw refusedSingle('LineWidth', this.lineWidth, "A grid's rule is a line in dp, a finite number above 0.");
    }
  }
}

/**
 * Mirror of the C# `TileLength` (#1937): one side of a tile — auto (the default), dp, or a fraction
 * of the placing area. A number IS dp: the C# conversion passes the number through, and
 * `TileLength.from` normalizes it here, refusing what the conversion refuses.
 */
export class TileLength {
  static get $hydration(): Readonly<Record<string, HydrationSpec>> {
    return { value: 'single' };
  }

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
      throw refusedSingle('fraction', fraction, "A tile's fraction is a part of the area it is placed in, above 0 and at most 1.");
    }
    return TileLength.of(fraction, true);
  }

  /**
   * C#'s `implicit operator TileLength(float dp)`, which eqc calls wherever a number lands in code it writes (#2425),
   * refusing what the operator refuses. A number handed straight to a pattern twin passes through, and `from` takes it.
   */
  static fromFloat(dp: number): TileLength {
    return TileLength.from(dp);
  }

  /** A side as the twin receives it: a number (dp, the C# conversion's operand), a length, or nothing (auto). */
  static from(length: TileLength | number | null | undefined): TileLength {
    if (length == null) return new TileLength();
    if (typeof length !== 'number') return length;
    if (!(length >= 0 && Number.isFinite(length))) {
      throw refusedSingle('dp', length, "A tile's length in dp is a finite number, zero or more.");
    }
    return TileLength.of(length, false);
  }

  /** C# `default(TileLength)`. */
  static $zero(): TileLength {
    return new TileLength();
  }
}

/** `new ArgumentOutOfRangeException(paramName, point, message)`, the point written as its record writes it. */
function refusedPoint(paramName: string, value: Point, message: string): Error {
  return refusedValue(paramName, value, message, String);
}

/** What an image tile says of a source that names nothing (C# `ImagePattern.EmptySource`). */
const EMPTY_SOURCE = "A tile's image source names the image it repeats, so it is never empty.";

/** Why a tile with neither a length nor a fit is refused (C# `ArtworkPattern.Unsized`). */
const UNSIZED_TILE =
  "A tile needs a width, a height or a Fit: it is never sized by its artwork's own pixels, which are not dp.";

/** A fill about to be kept (C# `Brush.Sized`): a tile sized by neither a length nor a fit is refused where it enters a
 * box, a flex or a layered brush, the first place both are known. */
function sized<T extends Brush | null | undefined>(brush: T): T {
  if (brush instanceof ArtworkPattern && !brush.isSized) {
    throw exception('System.ArgumentOutOfRangeException', UNSIZED_TILE, { paramName: 'Fit', actualValue: brush });
  }
  return brush;
}

/** A list of shadows about to be kept (C# `ShadowSpec.Drawable`): a blur below zero, or one that is not a number, is
 * refused where the list enters a box or a state's diff. */
function drawable<T extends readonly ShadowSpec[] | null | undefined>(shadows: T): T {
  for (const shadow of shadows ?? []) {
    if (!(shadow.blur >= 0)) {
      throw refused('Shadows', "A shadow's blur is zero or more.");
    }
  }
  return shadows;
}

/**
 * Mirror of the C# `ArtworkPattern` (#1937): what a drawing tile and an image tile share — the size,
 * the repetition per axis and the position. The C# init accessors' refusals run once the config is
 * applied, word for word, so a page refuses in the browser what it refuses on the server.
 */
export abstract class ArtworkPattern extends Pattern implements Settled {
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

  $settle(): void {
    if (this.fit != null && !(this.width.isAuto && this.height.isAuto)) {
      throw refusedValue('Fit', this.fit, 'A tile is sized by a fit or by its lengths, never both: a fit beside a width or a height has nothing left to decide.', (fit) => fit.charAt(0).toUpperCase() + fit.slice(1));
    }
    const { x, y } = this.anchor;
    if (!(x >= 0 && x <= 1) || !(y >= 0 && y <= 1)) {
      throw refusedPoint('Anchor', this.anchor, "A tile's anchor is a fraction of the area it is placed in on each axis, from 0 to 1.");
    }
    if (!Number.isFinite(this.offset.x) || !Number.isFinite(this.offset.y)) {
      throw refusedPoint('Offset', this.offset, "A tile's offset is a finite distance in dp on each axis.");
    }
  }
}

/** Mirror of the C# `DrawingPattern` (#1937): a vector drawing repeated behind a box. */
export class DrawingPattern extends ArtworkPattern {
  static get $hydration(): Readonly<Record<string, HydrationSpec>> {
    return {
      artwork: VectorDrawing,
      tint: ColorToken,
      opacity: 'single',
      width: TileLength,
      height: TileLength,
      anchor: pointSpec(),
      offset: pointSpec(),
    };
  }

  readonly brushKind = 'drawing' as const;
  artwork: VectorDrawing;
  tint: ColorToken | null;
  opacity = 1;

  constructor(
    artwork: VectorDrawing,
    width?: TileLength | number | null,
    height?: TileLength | number | null,
    tint: ColorToken | null = null,
  ) {
    super(width, height);
    throwIfNull(artwork, 'artwork');
    this.artwork = artwork;
    this.tint = tint;
    this.$settle();
  }

  $settle(): void {
    super.$settle();
    if (!(this.opacity >= 0 && this.opacity <= 1)) {
      throw refusedSingle('Opacity', this.opacity, "A tile's opacity is a fraction from 0 (nothing shows) to 1 (fully opaque).");
    }
  }

  override get colors(): ColorToken[] {
    return this.tint == null ? [] : [this.tint];
  }

  /** The tile fades as a whole (C# `DrawingPattern.WithOpacity`). */
  override withOpacity(opacity: number): Brush {
    return patched(this, { opacity: Math.min(Math.max(Math.fround(this.opacity * Math.fround(opacity)), 0), 1) });
  }

  protected override repaint(colors: readonly ColorToken[]): Brush {
    return this.tint == null ? this : patched(this, { tint: colors[0] });
  }
}

/** Mirror of the C# `ImagePattern` (#1937): a raster image repeated behind a box, with its dark pair. */
export class ImagePattern extends ArtworkPattern {
  static get $hydration(): Readonly<Record<string, HydrationSpec>> {
    return { width: TileLength, height: TileLength, anchor: pointSpec(), offset: pointSpec() };
  }

  readonly brushKind = 'image' as const;
  source: string;
  darkSource: string | null = null;

  constructor(source: string, width?: TileLength | number | null, height?: TileLength | number | null) {
    super(width, height);
    if (!source) {
      throw refusedValue('source', source, EMPTY_SOURCE, String);
    }
    this.source = source;
    this.$settle();
  }

  $settle(): void {
    super.$settle();
    if (this.darkSource === '') {
      throw refusedValue('DarkSource', this.darkSource, EMPTY_SOURCE, String);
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
  ) {}

  /** C# `default(OpacityStop)`. */
  static $zero(): OpacityStop {
    return new OpacityStop();
  }
}

/**
 * Mirror of the C# `RadialExtent` (#1938): how large a radial mask's ellipse is — a fraction of the box on each
 * axis, dp on each axis, or one of the four sizes CSS Images 3 names. The default is the farthest corner, as the
 * C# `default(RadialExtent)` is, and a bare `new RadialExtent()` is it.
 */
export class RadialExtent {
  static get $hydration(): Readonly<Record<string, HydrationSpec>> {
    return { x: 'single', y: 'single' };
  }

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
      throw refusedSingle(
        parameter,
        single,
        "An ellipse's radius is a finite number above 0 and at most a million: a radius of nothing has no ellipse to fade along.",
      );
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

  /** The circle that reaches the closest side. */
  static get closestSideCircle(): RadialExtent {
    return RadialExtent.of('closestSideCircle', 0, 0);
  }

  /** The circle that reaches the farthest side. */
  static get farthestSideCircle(): RadialExtent {
    return RadialExtent.of('farthestSideCircle', 0, 0);
  }

  /** The circle that reaches the closest corner. */
  static get closestCornerCircle(): RadialExtent {
    return RadialExtent.of('closestCornerCircle', 0, 0);
  }

  /** The circle that reaches the farthest corner. */
  static get farthestCornerCircle(): RadialExtent {
    return RadialExtent.of('farthestCornerCircle', 0, 0);
  }

  /** Radii that are fractions of the box's width and height, refused unless each is a finite number above 0. */
  static fraction(x: number, y: number): RadialExtent {
    return RadialExtent.of('fraction', RadialExtent.positive(x, 'x'), RadialExtent.positive(y, 'y'));
  }

  /** Radii in dp on each axis, refused unless each is a finite number above 0. */
  static dp(x: number, y: number): RadialExtent {
    return RadialExtent.of('dp', RadialExtent.positive(x, 'x'), RadialExtent.positive(y, 'y'));
  }

  /** C# `default(RadialExtent)`. */
  static $zero(): RadialExtent {
    return new RadialExtent();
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
    throwIfNull(stops, 'stops');
    if (stops.length === 0) {
      throw exception('System.ArgumentOutOfRangeException', 'A gradient needs at least one stop: with none there is no opacity to give any point.', {
        paramName: 'stops',
        actualValue: stops,
      });
    }
    for (const stop of stops) {
      if (!OpacityGradient.holds(stop.offset)) {
        throw refusedSingle('stops', stop.offset, "A mask's stop sits at a finite offset along its gradient's ray, at most a million either way.");
      }
      if (!(stop.opacity >= 0 && stop.opacity <= 1)) {
        throw refusedSingle('stops', stop.opacity, "A mask's stop keeps an opacity from 0 (nothing shows) to 1 (all of it shows).");
      }
    }
    this.stops = [...stops];
  }
}

/** Mirror of the C# `LinearOpacityGradient` (#1938): opacity along a straight line, the angle in degrees clockwise from "toward the top". */
export class LinearOpacityGradient extends OpacityGradient {
  readonly gradientKind = 'linear' as const;
  readonly angle: number;

  constructor(angle: number, stops: OpacityStop[]) {
    super(stops);
    if (!OpacityGradient.holds(angle)) {
      throw refusedSingle('angle', angle, "A linear mask's angle is a finite number of degrees, clockwise from toward the top, at most a million either way.");
    }
    this.angle = angle;
  }
}

/** Mirror of the C# `RadialOpacityGradient` (#1938): opacity outward from a centre (fractions of the box) along an ellipse. */
export class RadialOpacityGradient extends OpacityGradient {
  readonly gradientKind = 'radial' as const;
  readonly center: Point;
  readonly extent: RadialExtent;

  constructor(center: Point, extent: RadialExtent, stops: OpacityStop[]) {
    super(stops);
    if (!OpacityGradient.holds(center.x) || !OpacityGradient.holds(center.y)) {
      throw refusedPoint('center', center, "A radial mask's centre is a finite fraction of the box on each axis, at most a million either way: (0.5, 0.5) is its middle.");
    }
    this.center = center;
    this.extent = extent;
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
    throwIfNull(gradient, 'gradient');
    this.gradient = gradient;
    this.child = child;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `LoopMotion` (spec §06, #713): a child that moves for as long as it is on screen, by one effect,
 * every argument a constructor parameter as in C#, which refuses a loop that does not repeat and a phase outside 0
 * up to 1.
 */
export class LoopMotion extends VisualNode {
  readonly nodeKind = 'loopMotion';

  constructor(
    readonly child: VisualChild,
    readonly effect: LoopEffectValue,
    readonly from: number,
    readonly to: number,
    readonly durationMs: number,
    readonly curve: CurveValue | null = null,
    readonly repeat: AnimationRepeatValue = 'restart',
    readonly phase: number = 0,
    readonly hideAtRest: boolean = false,
    config?: EqConfig,
  ) {
    super();
    if (repeat === 'none') {
      throw invalidArgument('A loop repeats: Restart or Reverse, never None.', 'repeat');
    }
    if (!(phase >= 0 && phase < 1)) {
      throw refusedSingle('phase', phase, "A loop's phase is at least 0 and below 1.");
    }
    if (config) Object.assign(this, config);
  }
}

export class ScrollView extends VisualNode {
  readonly nodeKind = 'scrollView';
  child: VisualChild;
  axis: string;
  width: SizeValue = SizeValue.hug;
  height: SizeValue = SizeValue.hug;
  offset = 0;
  /** Where it is asked to go, honoured once per version (C# `ScrollView.Request`). */
  request: ScrollRequest | null = null;
  /** Where it IS, whenever that changes — what a windowed list reads to know what to build. */
  onScrolled: ((offset: number) => void) | null = null;
  /** The viewport's size, both extents of the room inside the scroller, once layout knows and whenever
   * either changes (C# `ScrollView.OnViewportChanged`, an `Action<Size>`). */
  onViewportChanged: ((viewport: Size) => void) | null = null;
  /** The content is never smaller than the viewport (C# `ScrollView.FillViewport`). */
  fillViewport = false;
  /** What the content before the offset has grown by, as a running total (C# `ScrollView.OffsetCorrection`), or null
   * for a view that takes none. */
  offsetCorrection: number | null = null;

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
      onViewportChanged?: ((viewport: Size) => void) | null;
      fillViewport?: boolean;
      offsetCorrection?: number | null;
    },
  ) {
    super();
    this.child = child;
    this.axis = axis;
    assignSized(this, config);
  }
}

export class Image extends VisualNode {
  readonly nodeKind = 'image';
  source: ImageSource;
  width: SizeValue;
  height: SizeValue;
  fit: string;
  label: string;
  cornerRadius: CornerRadii = new CornerRadii();
  darkSource: ImageSource | null;
  /** C# `Image.FocalPoint` (#1785): fractions of the picture, 0..1 on each axis; the centre by default. */
  focalPoint: Point = new Point(0.5, 0.5);
  /** C# `Image.Zoom` (#1785): 1, the fit, or closer. */
  zoom = 1;
  /** C# `Image.AspectRatio` (#682): width over height, 0 when the source's own decides. */
  aspectRatio: number;

  constructor(
    source: ImageSource | string,
    width?: SizeValue | number | null,
    height?: SizeValue | number | null,
    fit = 'cover',
    label = '',
    // Every knob is a constructor parameter, in the C# order, as the factory mirrors it (#2147).
    darkSource: ImageSource | string | null = null,
    cornerRadius?: CornerRadii | null,
    focalPoint: Point | null = null,
    zoom = 1,
    aspectRatio = 0,
    config?: VisualNodeConfig & {
      // Also constructor parameters: an initializer that sets one reaches the config (#1823).
      fit?: string;
      label?: string;
    },
  ) {
    super();
    throwIfNull(source, 'source');
    this.source = ImageSource.from(source)!;
    this.width = sizedInDp(width, 'width');
    this.height = sizedInDp(height, 'height');
    this.fit = fit;
    this.label = label;
    this.darkSource = ImageSource.from(darkSource);
    if (cornerRadius) this.cornerRadius = cornerRadius;
    // The C# constructor's rules, in its order, so a page refuses in the browser what it refuses on the server.
    const ratio = Math.fround(aspectRatio);
    if (!(ratio >= 0) || ratio === Infinity) {
      throw refusedSingle('aspectRatio', ratio, 'An aspect ratio is a width over a height, zero or more and finite; 0 declares none.');
    }
    this.aspectRatio = ratio;
    const focal = focalPoint ?? this.focalPoint;
    if (!(focal.x >= 0 && focal.x <= 1) || !(focal.y >= 0 && focal.y <= 1)) {
      throw refusedPoint('focalPoint', focal, 'A focal point is a fraction of the picture on each axis, from 0 to 1.');
    }
    if (!(zoom >= 1) || !Number.isFinite(zoom)) {
      throw refusedSingle('zoom', zoom, 'A zoom draws the picture at its fit (1) or closer, never farther.');
    }
    this.focalPoint = focal;
    this.zoom = zoom;
    this.requireABox();
    this.requireOneShape();
    if (config) Object.assign(this, config);
  }

  /** C# `Image.Aspect`: the ratio an axis derives with, declared or the source's own, else 0. */
  get aspect(): number {
    return this.aspectRatio > 0 ? this.aspectRatio : this.source.aspect;
  }

  /** C# `Image.HeightAt`: the given number, or the aspect's at that width, and 0 where no aspect is known. */
  heightAt(width: number): number {
    if (this.height.kind === 'fixed') return this.height.value;
    return this.aspect > 0 ? Math.fround(width / this.aspect) : 0;
  }

  /** C# `Image.WidthAt`: the given number, or the aspect's at that height, and 0 where no aspect is known. */
  widthAt(height: number): number {
    return this.width.kind === 'fixed' ? this.width.value : Math.fround(height * this.aspect);
  }

  private requireABox(): void {
    const widthLeftOut = this.width.kind === 'hug';
    const heightLeftOut = this.height.kind === 'hug';
    const location = this.source.location;
    if (widthLeftOut && heightLeftOut && this.source.width <= 0) {
      throw invalidArgument(
        `The image "${location}" has neither a width nor a height, and its source states no size. ` +
          'Give it a width or a height, or a source that states its size: a member of Images, or ' +
          'new ImageSource(location, width, height).',
        'width',
      );
    }
    if ((widthLeftOut || heightLeftOut) && this.aspect <= 0) {
      const axis = widthLeftOut ? 'width' : 'height';
      throw invalidArgument(
        `The image "${location}" leaves its ${axis} out, and nothing states its aspect. ` +
          `Declare an aspectRatio, give the ${axis}, or hand it a source that states its size: a member of Images, ` +
          'or new ImageSource(location, width, height).',
        'aspectRatio',
      );
    }
  }

  private requireOneShape(): void {
    const { source, darkSource: dark } = this;
    if (this.aspectRatio > 0 || (this.width.kind !== 'hug' && this.height.kind !== 'hug')) return;
    if (!dark || source.aspect <= 0 || dark.aspect <= 0) return;
    if (Math.abs(Math.fround(dark.aspect - source.aspect)) <= Math.fround(source.aspect / 100)) return;
    throw invalidArgument(
      `The dark artwork of "${source.location}" is ${singleText(dark.width)} by ${singleText(dark.height)}, and the light one is ` +
        `${singleText(source.width)} by ${singleText(source.height)}: one box cannot hold both without cropping one of them. ` +
        'Export the two at one shape, or declare an aspectRatio.',
      'darkSource',
    );
  }
}

/** A box's size on one axis, as C#'s constructor takes it: a number in dp is zero or more, and finite. */
function sizedInDp(value: SizeValue | number | null | undefined, paramName: string): SizeValue {
  const size = SizeValue.from(typeof value === 'number' ? Math.fround(value) : value);
  if (size.kind === 'fixed' && (!(size.value >= 0) || size.value === Infinity)) {
    throw refusedSingle(paramName, size.value, 'A size in dp is zero or more, and finite.');
  }
  return size;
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

  constructor(
    now: number,
    min: number,
    max: number,
  ) {
    this.now = now;
    this.min = min;
    this.max = max;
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

  /** C# `default(RangeValue)`. */
  static $zero(): RangeValue {
    return new RangeValue(0, 0, 0);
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
 * Mirror of the C# `Control` node: one control of several nodes, whose boxes follow its states (#2602). It draws
 * nothing and adds no geometry.
 */
export class Control extends VisualNode {
  readonly nodeKind = 'control';
  child: VisualNode;
  disabled = false;
  /** Whether it is populated, said; null asks its entries (C# `Control.Populated`, #3010). */
  populated: boolean | null = null;

  constructor(child: VisualNode, disabled: boolean = false, populated: boolean | null = null, config?: EqConfig) {
    super();
    this.child = child;
    this.disabled = disabled;
    this.populated = populated;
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
    throw refusedInt32('headingLevel', value, `${HEADING_LEVELS} null is a merge that is not a heading.`);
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

  constructor(child: VisualNode, namesContainer = false, config?: SingleChildNodeConfig) {
    super();
    this.child = child;
    this.namesContainer = namesContainer;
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

/**
 * Mirror of the C# `Semantics` node (#1935): a part named by its author, heard as one stop, a picture named by its
 * label, with nothing it holds heard besides. It draws nothing and adds no geometry.
 */
export class Semantics extends VisualNode {
  readonly nodeKind = 'semantics';
  child: VisualNode;
  label = '';

  constructor(child: VisualNode, config?: SingleChildNodeConfig & { label?: string }) {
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

  // Every knob is a constructor parameter, in the C# order, as the factory mirrors it (#2149).
  constructor(
    child: VisualNode,
    onAdjust: (direction: number) => void,
    value: RangeValue | null = null,
    role: 'slider' | 'tablist' | 'radiogroup' | 'separator' = 'slider',
    valueText: string | null = null,
    axis: 'vertical' | 'horizontal' = 'horizontal',
    label = '',
    config?: SingleChildNodeConfig,
  ) {
    super();
    this.child = child;
    this.onAdjust = onAdjust;
    this.value = value;
    this.role = role;
    this.valueText = valueText;
    this.axis = axis;
    this.label = label;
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

  // Every knob is a constructor parameter, in the C# order, as the factory mirrors it (#2145).
  constructor(
    onMove: (move: NavigableMoveValue) => void,
    rows: VisualNode[],
    label = '',
    role: 'grid' | 'tree' = 'grid',
    hasHeaderRow = false,
    activeCell: readonly number[] | null = null,
    onTextSearch: ((text: string) => void) | null = null,
    config?: VisualNodeConfig,
  ) {
    super();
    this.onMove = onMove;
    this.rows = rows;
    this.label = label;
    this.role = role;
    this.hasHeaderRow = hasHeaderRow;
    this.activeCell = activeCell;
    this.onTextSearch = onTextSearch;
    if (config) Object.assign(this, config);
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
  ) {
    this.name = name;
    this.path = path;
    this.style = style;
    this.viewBox = viewBox;
    this.strokeWidth = strokeWidth;
    this.evenOdd = evenOdd;
    this.matchTextDirection = matchTextDirection;
  }

  /** C# `implicit operator IconGlyph(Icons glyph)` — a curated glyph IS a glyph. eqc calls this
   * wherever the conversion applies (`Icon(Icons.Search)`), so every twin receives an `IconGlyph`
   * and no constructor has to guess what a string was meant to be. */
  static fromIcons(glyph: string): IconGlyph {
    return CuratedIcons.resolve(glyph);
  }

  /** C# `default(IconGlyph)`. */
  static $zero(): IconGlyph {
    return new IconGlyph(null!, null!, 'fill', null!, 0);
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
    if (size !== null) requireIconSize(size, 'size');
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
    if (!Number.isFinite(size) || size <= 0) throw refused('size', 'A vector needs a positive size.');
    if (!Number.isFinite(height) || height < 0) throw refused('height', "A vector's height cannot be negative.");
    this.glyph = glyph;
    this.size = size;
    this.height = height > 0 ? height : size;
    this.color = color;
    this.label = label;
    if (config) Object.assign(this, config);
  }
}

/**
 * Mirror of the C# `VectorStop` — CLASS and not only a shape, because a compiled page writes
 * `new VectorStop(...)`: the artwork catalog an app generates from its own `.svg` files is C# the
 * transpiler turns into these calls.
 */
export class VectorStop {
  offset: number;
  color: ColorValue;

  constructor(offset: number, color: ColorValue) {
    this.offset = offset;
    this.color = color;
  }

  /** C# `default(VectorStop)`. */
  static $zero(): VectorStop {
    return new VectorStop(0, Color.transparent);
  }
}

/** Mirror of the C# `VectorGradient`, in the SVG's own terms — see `VectorGradientValue`. */
export class VectorGradient {
  x1: VectorGradientValue['x1'];
  y1: VectorGradientValue['y1'];
  x2: VectorGradientValue['x2'];
  y2: VectorGradientValue['y2'];
  radius: VectorGradientValue['radius'];
  userSpace: VectorGradientValue['userSpace'];
  stops: VectorStop[];

  constructor(
    x1: number,
    y1: number,
    x2: number,
    y2: number,
    radius: number,
    userSpace: boolean,
    stops: VectorStop[],
  ) {
    this.x1 = x1;
    this.y1 = y1;
    this.x2 = x2;
    this.y2 = y2;
    this.radius = radius;
    this.userSpace = userSpace;
    this.stops = stops;
  }

  /** C# `default(VectorGradient)`. */
  static $zero(): VectorGradient {
    return new VectorGradient(0, 0, 0, 0, 0, false, null!);
  }
}

/** Mirror of the C# `VectorPaint`. */
export class VectorPaint {
  kind: string;
  color: ColorValue;
  /** The run this paint is, when it is one — null for every other kind. */
  gradient: VectorGradientValue | null = null;

  constructor(kind: string, color: ColorValue) {
    this.kind = kind;
    this.color = color;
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
    return Object.assign(new VectorPaint(kind, first), { gradient });
  }

  /** Whether this paint is a run of colours rather than one. */
  get isGradient(): boolean {
    return (
      (this.kind === 'linearGradient' || this.kind === 'radialGradient') && this.gradient !== null
    );
  }

  get paints(): boolean {
    return this.kind !== 'none';
  }

  /** How much of its colour the paint applies (C# `VectorPaint.Alpha`). */
  get alpha(): number {
    return this.paints ? Math.fround(this.color.a / 255) : 0;
  }

  /** The colour to draw with under a tint (C# `VectorPaint.Resolve`): the tint answers for `inherit` alone. */
  resolve(tint: ColorValue): ColorValue {
    if (this.kind === 'inherit') return Color.withOpacity(tint, this.alpha);
    return this.paints ? this.color : Color.transparent;
  }

  /** C# `default(VectorPaint)`: `None`. */
  static $zero(): VectorPaint {
    return new VectorPaint('none', { r: 0, g: 0, b: 0, a: 0 });
  }
}

/** Mirror of the C# `VectorShape`: a picture, and with `onPressed` an input as well (#674). */
export class VectorShape implements Settled {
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
    this.$settle();
  }

  $settle(): void {
    // The C# `Hover` init's refusal, word for word, so a diff a path cannot apply fails the same way
    // on both targets.
    const diff = this.hover;
    const hoverFill = Brush.from(diff?.background);
    const border = diff?.border;
    if (border != null && !(border.isUniform && border.start.line === 'solid' && border.align === 'inside' && !border.overlay))
      throw invalidArgument(
        "A shape's hover strokes its path with one solid line: its Border has four sides alike, solid, with no "
          + 'alignment and no overlay.',
        'Border');
    // Every member but the three a path has, whatever a state learns to change next.
    const { background: _fill, border: _stroke, opacity: _opacity, ...others } = diff ?? {};
    if ((hoverFill != null && hoverFill.brushKind !== 'solid') || Object.values(others).some((member) => member != null))
      throw invalidArgument(
        "A shape's hover can change its fill (Background, one colour), its stroke (Border) "
          + 'and its opacity, and nothing else: a path has no elevation, gradient fill, backdrop, '
          + 'transform, shadow list, corners, size or text.',
        'Hover');
  }

  /** Whether the shape takes a press, and with it the focus and the hover (C# `IsInput`). */
  get isInput(): boolean {
    return this.onPressed != null;
  }

  /** C# `default(VectorShape)`. */
  static $zero(): VectorShape {
    return new VectorShape(null!, VectorPaint.none, VectorPaint.none, 0, false, 0);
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
  ) {
    this.minX = minX;
    this.minY = minY;
    this.width = width;
    this.height = height;
    this.shapes = shapes;
  }

  static readonly empty = new VectorDrawing(0, 0, 0, 0, []);

  get aspect(): number {
    return this.height <= 0 ? 1 : Math.fround(this.width / this.height);
  }

  get isEmpty(): boolean {
    return this.shapes.length === 0 || this.width <= 0 || this.height <= 0;
  }

  /** The grid as an SVG attribute (C# `VectorDrawing.ViewBox`), four decimals a number. */
  get viewBox(): string {
    return [this.minX, this.minY, this.width, this.height].map((side) => floatText(side, 4)).join(' ');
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
    const size = width == null ? SizeValue.fill : SizeValue.from(width);
    if (size.kind === 'fixed' && size.value <= 0) throw refused('width', 'A drawing needs a positive width.');
    if (size.kind === 'hug')
      throw refused('width', "A drawing has no content to hug: give it a width in dp, or SizeValue.Fill for its parent's.");
    if (height < 0) throw refused('height', "A drawing's height cannot be negative.");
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
    return this.height > 0 ? this.height : Math.fround(width / this.aspect);
  }
}

export class Stack extends ContainerNode {
  readonly nodeKind = 'stack';
  align: string;
  width: SizeValue = SizeValue.hug;
  height: SizeValue = SizeValue.hug;

  constructor(
    align = 'topStart',
    config?: VisualNodeConfig & { align?: string; width?: SizeValue | number; height?: SizeValue | number },
  ) {
    super();
    this.align = align;
    assignSized(this, config);
  }
}

export class Positioned extends VisualNode {
  readonly nodeKind = 'positioned';
  child: VisualChild;
  top: Space | null = null;
  end: Space | null = null;
  bottom: Space | null = null;
  start: Space | null = null;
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
    top: SpaceLike | null = null,
    end: SpaceLike | null = null,
    bottom: SpaceLike | null = null,
    start: SpaceLike | null = null,
    config?: SingleChildNodeConfig & ConfigOf<PositionedNode, 'child'>,
  ) {
    super();
    this.child = child;
    Object.assign(this, { top, end, bottom, start }, config);
    distances<Positioned>(this, ['top', 'end', 'bottom', 'start']);
  }

  // Whether each edge is given, as a point or as a fraction.
  get anchorsStart(): boolean {
    return this.start != null || this.startFraction != null;
  }

  get anchorsEnd(): boolean {
    return this.end != null || this.endFraction != null;
  }

  get anchorsTop(): boolean {
    return this.top != null || this.topFraction != null;
  }

  get anchorsBottom(): boolean {
    return this.bottom != null || this.bottomFraction != null;
  }
}

interface FlexibleConfig extends SingleChildNodeConfig {
  /** C#'s object initializer can set the three numbers too (they are `init` there). */
  flex?: number;
  basis?: number;
  shrink?: number;
  animateChanges?: boolean;
}

export class Flexible extends VisualNode implements Settled {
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
    initialize(this, config);
  }

  /**
   * A Flexible's numbers as the C# accepts them (#680), refused where C# refuses them rather than
   * clamped: a clamp once turned `flex: 0` into an item that grew. A weight and a shrink are whole
   * numbers, zero or more; a basis is a finite size, zero or more. The lowering reads plain objects
   * and degrades instead, like Text's heading level.
   */
  $settle(): void {
    const whole = (value: number) => Number.isInteger(value) && value >= 0;
    if (!whole(this.flex)) {
      throw refusedInt32(
        'Flex',
        this.flex,
        'A flex weight is zero or more. Zero takes no share of the leftover: the child keeps its basis, or its own size when it has none.',
      );
    }
    if (!Number.isFinite(this.basis) || this.basis < 0) {
      throw refusedSingle('Basis', this.basis, 'A flex basis is a size in dp, zero or more, and zero is no basis.');
    }
    if (!whole(this.shrink)) {
      throw refusedInt32('Shrink', this.shrink, 'A flex shrink is zero or more, and zero refuses to give space back.');
    }
  }
}

/** Mirror of the C# `Spinner` (spec B15): the 8-bar activity indicator, icon em-box sizes. */
export class Spinner extends VisualNode {
  readonly nodeKind = 'spinner';
  size: number;
  color: ColorTokenValue | null;

  constructor(size = 20, color: ColorTokenValue | null = null, config?: EqConfig) {
    super();
    requireIconSize(size, 'size');
    this.size = size;
    this.color = color;
    if (config) Object.assign(this, config);
  }
}

export class Spacer extends VisualNode implements Settled {
  readonly nodeKind = 'spacer';
  flex: number;
  fixedLength: Space = Space.from(0);
  /** Spec B14: weight changes animate over Motion.Base (pairs with an animated Flexible). */
  animateChanges = false;

  constructor(
    flex = 1,
    config?: VisualNodeConfig & { flex?: number; fixedLength?: SpaceLike; animateChanges?: boolean },
  ) {
    super();
    this.flex = flex;
    initialize(this, config);
  }

  $settle(): void {
    distances<Spacer>(this, ['fixedLength']);
    // A weight below 1 used to be raised to 1 here without a word (#691).
    if (!Number.isInteger(this.flex) || this.flex < 1) {
      throw refusedInt32(
        'Flex',
        this.flex,
        "A spacer's weight is 1 or more: a spacer with no share has no size. A rigid gap is Spacer.Fixed(length), Gap(length) through the factories.",
      );
    }
  }

  static fixed(length: SpaceLike, key: string | null = null): Spacer {
    const spacer = new Spacer();
    // The rigid form's weight, the one zero a spacer holds, written past the constructor's check
    // as the C# writes it past the accessor's.
    spacer.flex = 0;
    spacer.fixedLength = Space.from(length);
    // The node's key, as `Spacer.Fixed(length, key)` gives it (#2500).
    spacer.key = key;
    return spacer;
  }
}

/** The twins of the vocabulary's records and structs: each hashes by its members, as `equals`
 * compares it (`ValueTwinHashTests` holds this list to the C#). */
valueTwins({
  StyleDiff,
  TextRun,
  BoxStyle,
  GridTrack,
  KeyChord,
  SolidBrush,
  GradientStop,
  GradientLine,
  LinearGradient,
  RadialGradient,
  LayeredBrush,
  TransitionSpec,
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
});

/** A part look builds boxes and diffs, and cannot import this module (it is imported by the design system it is part of). */
bindStyleClasses({ BoxStyle, StyleDiff, Brush, SolidBrush });
