import type { MultiChildLayoutDelegate, SingleChildLayoutDelegate } from './layout-delegates';
import type {
  BoxConstraints,
  ContextRequest,
  FontFamily,
  Point,
  PointerEvent,
  Rect,
  Size,
  SurfaceRoom,
  TextEdit,
  TextEditingValue,
  TypeScaling,
} from './value-types';
import type { FlightPath } from './components/FlightPath';
import type { HeroPlaceholder } from './components/HeroPlaceholder';
import type { HeroShuttle } from './components/HeroShuttle';
import type { PickedFile } from './picked-file';
import type { Brush, Gradient, OpacityGradient } from './vocabulary';
import type { Border } from './value-types';
/**
 * The SHARED abstract vocabulary on the client (docs/SHARED-COMPONENTS-PLAN.md) — the JS shapes of
 * `eQuantic.UI.Primitives` nodes as the transpiler emits them (camelCase properties, enums as
 * camelCase member-name strings, record structs as plain classes). Dispatch is by `nodeKind`, the
 * wire discriminator mirrored from the C# `VisualNode.NodeKind` — class names don't survive bundling.
 */

/** sRGB color with straight alpha — mirrors `eQuantic.UI.Primitives.Color`. */
export interface ColorValue {
  r: number;
  g: number;
  b: number;
  a: number;
}

/**
 * Paired light/dark color — what a reader asks of a `ColorToken`, the twin every token in the browser is. Its legs
 * at `ContrastLevel.More` and at `ContrastLevel.Medium` answer as C#'s do, each the other level's leg where the token
 * states none and the Standard one where it states neither, and `differsAtMore` and `differsAtMedium` say whether
 * they differ: how the token keeps them is its own.
 */
export interface ColorTokenValue {
  readonly light: ColorValue;
  readonly dark: ColorValue;
  readonly moreLight: ColorValue;
  readonly moreDark: ColorValue;
  readonly differsAtMore: boolean;
  readonly mediumLight: ColorValue;
  readonly mediumDark: ColorValue;
  readonly differsAtMedium: boolean;
}

/**
 * A cubic bézier's four control points — mirrors `eQuantic.UI.Primitives.Curve`, which the browser
 * holds as the record's data and nothing else (`[TwinIsData]`): a design-system preset, a motion
 * role's curve, a transition's easing and a curve a component makes are all this shape, and the
 * lowering writes it as `cubic-bezier(x1, y1, x2, y2)`. A preset was an array and a motion role's
 * curve was declared a preset name until #518, so a component that read a point read undefined.
 */
export interface CurveValue {
  x1: number;
  y1: number;
  x2: number;
  y2: number;
}

/** The C# `MotionSpec` as it crosses in a node: a duration and the curve it runs on. */
export interface MotionSpecValue {
  durationMs: number;
  curve: CurveValue;
}

/** `SizeKind` transpiles to camelCase member strings. */
// Re-exported so every importer of './nodes' keeps the name it always had, and IMPORTED because a
// re-export alone does not bring a name into this module's own scope.
import type {
  AnimationRepeatValue,
  CrossAlignValue,
  KeyboardConventionValue,
  LiveRegionUrgencyValue,
  LoopEffectValue,
  MainAlignValue,
  NavigableMoveValue,
  PointerPhaseValue,
  HitTestBehaviorValue,
  SizeKindValue,
  TableCellRoleValue,
  TextAlignmentValue,
  TypeRoleValue,
  TableRoleValue,
  TextCommandValue,
  TextEntryKindValue,
  TraversalEdgeBehaviorValue,
  VectorPaintKindValue,
} from './enums.generated';
import type { NodeKind } from './node-kinds.generated';
import type { FocusNode } from './components/FocusNode';
import type { FocusScopeNode } from './components/FocusScopeNode';
import type { ValueAnimation } from './components/ValueAnimation';
import type { SortableTheme } from './theme-slots';

export type { NodeKind } from './node-kinds.generated';

export type { SizeKindValue, NavigableMoveValue } from './enums.generated';

export interface SizeValueValue {
  kind: SizeKindValue;
  value: number;
}

export interface EdgeInsetsValue {
  start: number;
  top: number;
  end: number;
  bottom: number;
}

export interface CornerRadiiValue {
  topStart: number;
  topEnd: number;
  bottomEnd: number;
  bottomStart: number;
}

/** `FontWeight` arrives as a member-name string (enum repr); the lowering maps it to the number. */
export interface TypeStyleValue {
  size: number;
  lineHeight: number;
  weight: string | number;
  tracking: number;
  /** How the style grows with the person's text size (C# `TypeStyle.Scaling`). */
  scaling?: TypeScaling;
  /** The MONOSPACED face (C# `TypeStyle.Mono`) — code, keys, versions. */
  mono?: boolean;
  /** The SLANTED cut (C# `TypeStyle.Italic`) — an axis, so it composes with weight and mono. */
  italic?: boolean;
  /** The FACE (C# `TypeStyle.Family`), or absent for the platform's own. */
  family?: FontFamily;
  /** A size that follows the window (C# `TypeStyle.Fluid`): `clamp(min, Nvw, max)`. */
  fluid?: { min: number; percentOfWindow: number; max: number } | null;
}

export type { MainAlignValue } from './enums.generated';
export type { CrossAlignValue } from './enums.generated';

/** Wire shape of the C# `GridTrack`. */
export interface GridTrackValue {
  kind: 'fixed' | 'fill' | 'hug';
  value: number;
  /** The narrowest an auto-fill track may be, in dp; 0 for every other track. */
  min?: number;
  /** Whether this track repeats as often as it fits (`GridTrack.AutoFill`). */
  repeats?: boolean;
}

/** Spec S7 — scroll-anchored chrome: in flow until scrolling pins it at `offset`. */
/** Wire shape of the C# `SafeArea`: which edges the system owns, plus the caller's own padding. */
/** Wire shape of the C# `Draggable`: the gesture's RULES, which the controller reads off the DOM. */
export interface DraggableNode extends VisualNodeValue {
  nodeKind: 'draggable';
  child: VisualNodeValue;
  /** DragAxis, as the camelCase name every enum lowers to: 'vertical' | 'horizontal'. */
  axis?: string;
  min?: number;
  max?: number;
  restOffset?: number;
  /** Report a FRACTION of the surface's own extent, which only the client can measure. */
  normalized?: boolean;
  /** Whether the subtree follows the finger, or the caller repaints it from `onMoved`. */
  follows?: boolean;
  onReleased?: ((offset: number) => void) | null;
  onMoved?: ((offset: number) => void) | null;
}

export interface SafeAreaNode {
  nodeKind: 'safeArea';
  child: VisualNodeValue;
  /** SafeEdges flags — Top 1, Bottom 2, Start 4, End 8, WindowControls 16 (the corner a desktop
   *  window's controls float in under a unified chrome; the browser owns its own chrome, so the
   *  web reads it as zero). */
  edges: number;
  extra?: EdgeInsetsValue | null;
}

export interface PinnedNode {
  nodeKind: 'pinned';
  key?: string | null;
  child: VisualNodeValue;
  offset: number;
  /** Floating chrome: fixed at the viewport edge, above the page (content slides underneath). */
  float?: boolean;
  /** How much of the header scrolls away before it pins (C# `Pinned.CollapseExtent`, #1558). 0 = none. */
  collapseExtent?: number;
  /** Scroll-linked diff — applies while <html> carries eq-scrolled (runtime listener). */
  scrolledStyle?: StyleDiffValue | null;
  /** Spec S6: animates the swap into/out of `scrolledStyle` (null = snap). */
  transition?: TransitionSpecValue | null;
}

/** Wave 3 placements — the four anchor corners (flip/clamp is the positioning fence). */
export type AnchorPlacementValue =
  | 'bottomStart'
  | 'bottomEnd'
  | 'topStart'
  | 'topEnd'
  | 'bottomCenter'
  | 'topCenter';

/** Wave 3 anchored overlay: floating panel positioned relative to the in-flow anchor. */
export interface AnchoredNode extends VisualNodeValue {
  nodeKind: 'anchored';
  anchor: VisualNodeValue;
  panel: VisualNodeValue;
  placement?: AnchorPlacementValue;
  /** A point of the anchor's box where the panel's corner stands instead of an edge (#1531). */
  at?: Point | null;
  gap?: number;
  open?: boolean;
  onDismiss?: (() => void) | null;
  matchAnchorWidth?: boolean;
  /** Wave 3b (Tooltip): panel shows while the anchor is hovered — pure CSS on web. */
  openOnHover?: boolean;
  /** The panel DESCRIBES the anchor (the Tooltip contract): role=tooltip + deterministic id on
   * the panel, aria-describedby on the anchor's root. Meaningful only with openOnHover. */
  describesAnchor?: boolean;
  /** What the panel IS ('none' | 'menu' | 'listbox'): role + id on the panel, numbered item rows,
   * and the anchor's half of the pattern (haspopup/controls; combobox for a listbox). */
  panelRole?: string;
  /** Which item row the keyboard is on (tree order, -1 = none) — aria-activedescendant on the
   * anchor: a highlight that is only paint says nothing to a screen reader. */
  activeIndex?: number;
  /** Paints the outside-tap scrim (mega-menu page veil) — a BoxStyle, like the C# ScrimStyle. */
  scrimStyle?: BoxStyleValue | null;
  /** Open/close motion: panel + scrim stay mounted in both states and glide between them. */
  motion?: TransitionSpecValue | null;
}

/** Spec S6 — a subtree that adapts to the window size class (up to 3 variants). */
export interface AdaptiveNodeValue {
  nodeKind: 'adaptive';
  key?: string | null;
  compact: VisualNodeValue;
  medium?: VisualNodeValue | null;
  expanded?: VisualNodeValue | null;
  /** Custom thresholds in dp (default 600/840) — a design that switches elsewhere brings its own. */
  mediumFrom?: number;
  expandedFrom?: number;
}

/**
 * Wire shape of the C# `AnimatedBuilder` (#1559): a child built from a value that moves. `start` and `update` hand
 * the node's run (the transpiled `ValueAnimation`, which both targets follow) what the node holds.
 */
export interface AnimatedBuilderValue {
  nodeKind: 'animatedBuilder';
  key?: string | null;
  value: number;
  builder: (value: number) => VisualNodeValue;
  motion: MotionSpecValue;
  from: number | null;
  repeat: AnimationRepeatValue;
  onEnd: (() => void) | null;
  /** The value the node appears at: what the server draws and the first frame hands the builder. */
  readonly arrivalValue: number;
  start(reduced: boolean, nowMs: number): ValueAnimation;
  update(animation: ValueAnimation, reduced: boolean, nowMs: number): void;
}

/** Wire shape of the C# `Hero` (#1561): a child that flies to the Hero of its tag on the next screen. */
export interface HeroNode extends VisualNodeValue {
  nodeKind: 'hero';
  tag: string;
  child: VisualNodeValue;
  motion: MotionSpecValue | null;
  path: FlightPath | null;
  shuttle: ((shuttle: HeroShuttle) => VisualNodeValue) | null;
  placeholder: ((placeholder: HeroPlaceholder) => VisualNodeValue) | null;
}

/** Wire shape of the C# `HeroPicture` (#1561): what a Hero looked like, as a flight hands it to an app's builder. */
export interface HeroPictureNode extends VisualNodeValue {
  nodeKind: 'heroPicture';
  drawing: object;
}

/** Wire shape of the C# `LayoutBuilder` (#1555): a child built for the room its box has, which the
 * browser measures after the pass and builds the child for. */
export interface LayoutBuilderValue {
  nodeKind: 'layoutBuilder';
  key?: string | null;
  builder: (constraints: BoxConstraints) => VisualNodeValue;
}

/** Wire shape of the C# `LayoutId` (#1556): the id a custom layout's delegate knows a child by. */
export interface LayoutIdValue {
  nodeKind: 'layoutId';
  key?: string | null;
  id: unknown;
  child: VisualNodeValue;
}

/** Wire shape of the C# `CustomMultiChildLayout` (#1556): children laid out by the app's delegate. */
export interface CustomMultiChildLayoutValue {
  nodeKind: 'customMultiChildLayout';
  key?: string | null;
  delegate: MultiChildLayoutDelegate;
  children?: LayoutIdValue[] | null;
}

/** Wire shape of the C# `CustomSingleChildLayout` (#1556): one child, laid out as a layout of one. */
export interface CustomSingleChildLayoutValue {
  nodeKind: 'customSingleChildLayout';
  key?: string | null;
  delegate: SingleChildLayoutDelegate;
  child: VisualNodeValue;
  multiChildDelegate: MultiChildLayoutDelegate;
  laidOutChild: LayoutIdValue;
}

/** Wire shape of the C# `KeyChord`: a DOM `KeyboardEvent.key` name plus [Flags] KeyModifiers
 * (Shift=1, Alt=2, Command=4, Control=8 — flags enums transpile numerically). */
export interface KeyChordValue {
  key: string;
  modifiers?: number;
}

/** Spec S8 — a keyboard binding that is live while this subtree is mounted. */
export interface ShortcutNode extends VisualNodeValue {
  nodeKind: 'shortcut';
  child: VisualNodeValue;
  chord: KeyChordValue;
  onPressed?: (() => void) | null;
  /** Only while the keyboard focus is inside this subtree (C# `Shortcut.FocusScoped`). */
  focusScoped?: boolean;
  /** Whether the chord answers at all (C# `Shortcut.Enabled`); absent is enabled. */
  enabled?: boolean;
  /** The keyboard tradition the chord belongs to (C# `Shortcut.Convention`); absent or null is both. */
  convention?: KeyboardConventionValue | null;
}

/** Spec S4 — the 2D grid container (auto-flow, explicit column tracks). */
export interface GridNode {
  nodeKind: 'grid';
  key?: string | null;
  columns: GridTrackValue[];
  gap: number;
  rowGap?: number | null;
  padding?: EdgeInsetsValue;
  width?: SizeValueValue;
  height?: SizeValueValue;
  children: VisualNodeValue[];
}

/** The C# `ContentStyle` (#1577): the look a box hands the text and icons inside it. */
export interface ContentStyleValue {
  caret?: ColorTokenValue | null;
  role?: TypeRoleValue | null;
  type?: TypeStyleValue | null;
  maxLines?: number | null;
  align?: TextAlignmentValue | null;
  iconSize?: number | null;
}

export interface BoxStyleValue {
  width?: SizeValueValue;
  height?: SizeValueValue;
  minWidth?: number;
  minHeight?: number;
  /** A cap: `SizeValue` (the C# twin), or a bare number from a payload written before it was one. */
  maxWidth?: SizeValueValue | number;
  maxHeight?: SizeValueValue | number;
  padding?: EdgeInsetsValue;
  /** C# `BoxStyle.Background` (#2528): a brush, a bare token being the solid C#'s conversion makes. */
  background?: Brush | ColorTokenValue | null;
  /** C# `BoxStyle.Foreground` (#614). */
  foreground?: ColorTokenValue | null;
  /** C# `BoxStyle.Content` (#1577): what a text and an icon that name none take from this box. */
  content?: ContentStyleValue | null;
  cornerRadius?: CornerRadiiValue;
  /** C# `BoxStyle.Border` (#712): four sides, where it sits and whether it is drawn over the box. */
  border?: Border;
  /** Elevation level 0-5 (§05) — resolved through the active theme's ShadowSpec. */
  elevation?: number;
  /** Clip children to the rrect (native PushClip / CSS overflow:hidden) — loop-motion container. */
  clip?: boolean;
  /** Spec S1 group opacity 0–1 (one composited layer — CSS opacity / native PushLayer). */
  opacity?: number | null;
  /** Spec S3 frosted glass: backdrop blur radius in logical px (CSS backdrop-filter / native pass split). */
  backdropBlur?: number;
  /** The box's own shadows, the first on top, inner and outer (C# `BoxStyle.Shadows`, #2482). */
  shadows?: ShadowSpecValue[] | null;
  /** Element blur (blur-3xl glow washes): this box's own pixels — CSS filter: blur(). */
  blur?: number;
  /** Spec S1 static transform, center-anchored, paint-only (CSS transform twin). */
  transform?: TransformValue | null;
  /** Spec S1 width ÷ height constraint; one determined axis derives the other. 0/undefined = none. */
  aspectRatio?: number;
  /** Spec S6: animates changes to the covered channels (CSS transition). null = snap. */
  transition?: TransitionSpecValue | null;
  /** Spec S5: style diff while hovered (CSS :hover — never fires on touch). */
  hover?: StyleDiffValue | null;
  /** Spec S5: style diff while the control the box is inside has keyboard focus (C# `BoxStyle.Focus`). */
  focus?: StyleDiffValue | null;
  /** Style diff while the control the box is inside is pressed (C# `BoxStyle.Pressed`). */
  pressed?: StyleDiffValue | null;
  /** Style diff while the nearest pinned header around the box is scrolled (C# `BoxStyle.Scrolled`, #1769). */
  scrolled?: StyleDiffValue | null;
  /** Style diff while the control holds text (C# `BoxStyle.Populated`, #3010). */
  populated?: StyleDiffValue | null;
  /** Style diff the box blends into as the nearest collapsing header collapses (C# `BoxStyle.Collapsed`, #1558). */
  collapsed?: StyleDiffValue | null;
  /** CSS cursor mirror — the C# PointerCursor member name in camelCase ('crosshair', 'colResize'). */
  cursor?: string;
}

/** Wire shape of the C# `StyleDiff` — only set members override the base. */
export interface StyleDiffValue {
  type?: TypeStyleValue | null;
  /** Replaces the base's whole fill while active. */
  background?: Brush | ColorTokenValue | null;
  /** C# `StyleDiff.Foreground` (#614). */
  foreground?: ColorTokenValue | null;
  /** The border while active, replacing the base's (C# `StyleDiff.Border`, #712). */
  border?: Border | null;
  elevation?: number | null;
  opacity?: number | null;
  /** Backdrop blur radius while active (the scrolled header's frosted veil). */
  backdropBlur?: number | null;
  /** The transform while active, replacing the base's (C# `StyleDiff.Transform`). */
  transform?: TransformValue | null;
  /** The box's own shadows while active, replacing the base's `shadows` (C# `StyleDiff.Shadows`). */
  shadows?: ShadowSpecValue[] | null;
  /** The box's corners while active, replacing the base's (C# `StyleDiff.CornerRadius`, #2569). */
  cornerRadius?: CornerRadiiValue | null;
  /** The box's width while active, about its centre (C# `StyleDiff.Width`, #2569). */
  width?: number | null;
  /** The box's height while active (C# `StyleDiff.Height`, #2569). */
  height?: number | null;
  /** How a change glides into the state, laid over the box's by channel (C# `StyleDiff.Transition`, #3012). */
  transition?: TransitionSpecValue | null;
}

/** Wire shape of the C# `ShadowSpec`. */
export interface ShadowSpecValue {
  offsetX: number;
  offsetY: number;
  blur: number;
  spread: number;
  color: ColorTokenValue;
  /** Inside the padding box, CSS `inset`. */
  inner?: boolean;
}

/** Wire shape of the C# `Transform2D`: components applied translate → rotate → scale. */
export interface TransformValue {
  translateX?: number;
  translateY?: number;
  rotationDegrees?: number;
  scaleX?: number;
  scaleY?: number;
  /** Fractions of the box's own width and height (C# `TranslateFractionX`, #614). */
  translateFractionX?: number;
  translateFractionY?: number;
}

/** Wire shape of the C# `TransitionSpec` (spec S6). `channels` carries the [Flags] StyleChannels
 * bits (the transpiler emits flags enums numerically); `easing` is the curve's own data. */
export interface TransitionSpecValue {
  channels: number;
  durationMs?: number;
  delayMs?: number;
  easing?: CurveValue;
  /** C# `TransitionSpec.Others`: the entries after this one, none holding a list of its own (#2728). */
  others?: readonly TransitionSpecValue[] | null;
}

/** The C# `TileLength`: auto, dp, or a fraction of the placing area. */
export interface TileLengthValue {
  readonly value: number;
  readonly isFraction: boolean;
  readonly isAuto: boolean;
}

/** Base shape every abstract node carries. */
/** A shared component instance sitting in a child slot — the lowering expands it via build(). */
export interface ComponentChild {
  build(context: unknown): unknown;
}

export interface VisualNodeValue {
  /**
   * The C# `VisualNode.Bookmark` — a named place a link can reach, which becomes the element's
   * `id`. Distinct from `key`, which is reconciler identity and need only be unique among siblings;
   * and not called `anchor`, a word `Anchored` already spends on popover positioning.
   */
  bookmark?: string | null;
  /** The wire discriminator, CLOSED: every kind the C# vocabulary declares, generated from it. A
   *  `string` here would make `lowerNodeKind`'s switch look exhaustive while a kind it has never
   *  heard of walked past. */
  nodeKind: NodeKind;
  key?: string | null;
  /** Spec S4: grid column span (parent-interpreted; 0/1 = one column). */
  gridSpan?: number;
  /** Spec S1 align-self: overrides the parent flex container's cross alignment for this child. */
  alignSelf?: CrossAlignValue | null;
}

export interface BoxNode extends VisualNodeValue {
  nodeKind: 'box';
  style: BoxStyleValue;
  child?: VisualNodeValue | null;
}

export interface FlexNodeValue extends VisualNodeValue {
  nodeKind: 'row' | 'column';
  gap: number;
  main: MainAlignValue;
  cross: CrossAlignValue;
  /** Spec S3: children wrap onto new lines when the main extent overflows. */
  wrap?: boolean;
  /** Spec S3: spacing between wrapped lines; undefined = same as gap. */
  runGap?: number | null;
  padding?: EdgeInsetsValue;
  width?: SizeValueValue;
  height?: SizeValueValue;
  background?: Brush | ColorTokenValue | null;
  cornerRadius?: CornerRadiiValue;
  children: VisualNodeValue[];
}

export interface TextNode extends VisualNodeValue {
  nodeKind: 'text';
  content: string;
  /** Where this text sits in the document's OUTLINE — 1..6, 0 for text that is not a heading. */
  headingLevel?: number;
  /** Drawn and never read: a reader passes over it (C# `Text.ExcludeFromSemantics`). */
  excludeFromSemantics?: boolean;
  /** `TypeRole` as a camelCase member string ('display' | 'heading' | … | 'bodyL' | 'caption'). */
  role?: string | null;
  color?: ColorTokenValue | null;
  /** Null takes the box's (C# `Text.MaxLines`, #1577). */
  maxLines?: number | null;
  styleOverride?: TypeStyleValue | null;
  /** Fills the glyphs with a gradient instead of `color` (background-clip: text). */
  gradient?: Gradient | null;
  /** Line alignment within the paragraph ('start' | 'center' | 'end') — CSS text-align twin. */
  align?: string | null;
  /** Monospace face (code, versions) — the platform mono stack on web. */
  /** Tabular figures (tnum) — a changing number must not shift its row. */
  tabular?: boolean;
  mono?: boolean;
  /** The SLANTED cut for the whole paragraph (C# `Text.Italic`). */
  italic?: boolean;
  /** Rich inline runs — rendered instead of `content` when present (wire of C# Text.Spans). */
  spans?: TextRunValue[] | null;
  /** Spec S6: animates color changes (the design's transition-colors). null = snap. */
  transition?: TransitionSpecValue | null;
}

/** Wire shape of the C# `TextRun` — one inline run of a rich Text. */
export interface TextRunValue {
  content: string;
  color?: ColorTokenValue | null;
  mono?: boolean;
  /** The SLANTED cut for this run (C# `TextRun.Italic`) — markdown's `*single asterisk*`. */
  italic?: boolean;
  /** Inline emphasis (C# `TextRun.Weight`) — the camelCased FontWeight name. */
  weight?: string | null;
  /**
   * A SIZE of its own (C# `TextRun.StyleOverride`) — inline code at 13.5 inside a 16 paragraph.
   * Only the size is taken: the run keeps the paragraph's line box, which is what makes it a run.
   */
  styleOverride?: TypeStyleValue | null;
  /**
   * Where the run LINKS to (C# `TextRun.Href`). A link inside a sentence has to live on a run: a
   * Link around the Text makes the whole paragraph one link, and a Row of Texts breaks between RUNS
   * instead of between words.
   */
  destination?: string | null;
}

/** Wire shape of the C# `DropTarget` — an area a person drops files onto. */
export interface DropTargetNode extends VisualNodeValue {
  nodeKind: 'dropTarget';
  child: VisualNodeValue;
  onDropped?: (files: PickedFile[]) => void;
  /** true while files are carried over the area, false when they leave or land. */
  onDragOverChanged?: ((over: boolean) => void) | null;
  enabled?: boolean;
}

/** Wire shape of the C# `ContextTarget` (#1531): what a person can ask the menu of. */
export interface ContextTargetNode extends VisualNodeValue {
  nodeKind: 'contextTarget';
  child: VisualNodeValue;
  /** Where in the target's box the menu was asked for; `at` is null when the keyboard asked. */
  onRequested: (request: ContextRequest) => void;
  enabled?: boolean;
}

/** Wire shape of the C# `Listener` (#1562): what hears the raw pointer over its child. */
export interface ListenerNode extends VisualNodeValue {
  nodeKind: 'listener';
  child: VisualNodeValue;
  onPointerDown?: ((event: PointerEvent) => void) | null;
  onPointerMove?: ((event: PointerEvent) => void) | null;
  onPointerUp?: ((event: PointerEvent) => void) | null;
  onPointerCancel?: ((event: PointerEvent) => void) | null;
  onPointerHover?: ((event: PointerEvent) => void) | null;
  onPointerScroll?: ((event: PointerEvent) => void) | null;
  onPointerPanZoomStart?: ((event: PointerEvent) => void) | null;
  onPointerPanZoomUpdate?: ((event: PointerEvent) => void) | null;
  onPointerPanZoomEnd?: ((event: PointerEvent) => void) | null;
  /** Whether it has any of the three: a trackpad's movement is then told as a gesture, and not as a scroll too (#1662). */
  hearsPanZoom?: boolean;
  behavior?: HitTestBehaviorValue;
  /** Whether a mouse drag that went down on the listener holds the pointer until its end (#1664). */
  holdsPointer?: boolean;
}

/** Wire shape of the C# `RawGestureDetector` (#1563): gestures of the app's own over its child. */
export interface RawGestureDetectorNode extends VisualNodeValue {
  nodeKind: 'rawGestureDetector';
  child: VisualNodeValue;
  gestures?: readonly unknown[];
  behavior?: HitTestBehaviorValue;
}

/**
 * Wire shape of the C# `Focus` and `FocusScope` (#1897) as far as layout is concerned: a child the host stands in for.
 * What each asks of the focus manager's driver is in `FocusValueNode` and `FocusScopeValueNode`.
 */
export interface FocusWrapperNode extends VisualNodeValue {
  nodeKind: 'focus' | 'focusScope';
  child: VisualNodeValue;
  autofocus?: boolean;
  onFocusChange?: ((hasFocus: boolean) => void) | null;
}

/** Wire shape of the C# `Focus` (#1897): the node the app holds, or none for one kept at its position, and its knobs. */
export interface FocusValueNode extends FocusWrapperNode {
  nodeKind: 'focus';
  focusNode?: FocusNode | null;
  canRequestFocus?: boolean | null;
  skipTraversal?: boolean | null;
}

/** Wire shape of the C# `FocusScope` (#1897): the scope the app holds, or none for one kept at its position. */
export interface FocusScopeValueNode extends FocusWrapperNode {
  nodeKind: 'focusScope';
  node?: FocusScopeNode | null;
  traversalEdgeBehavior?: TraversalEdgeBehaviorValue | null;
  directionalTraversalEdgeBehavior?: TraversalEdgeBehaviorValue | null;
}

/** The value a C# `SortDrop` crosses as (value-types.ts `SortDrop`). */
export interface SortDropValue {
  readonly item: string;
  readonly from: string;
  readonly to: string;
  readonly index: number;
  readonly into: string | null;
  readonly depth: number | null;
}

/** The value a C# `SortAnnouncements` crosses as (#1564): the words a reader hears while the keyboard sorts,
 * the record's transpiled twin (`components/SortAnnouncements`). */
export interface SortAnnouncementsValue {
  readonly instructions: string;
  readonly pickedUp: string;
  readonly moved: string;
  readonly movedInto: string;
  readonly refused: string;
  readonly dropped: string;
  readonly droppedInto: string;
  readonly putBack: string;
}

/** Wire shape of the C# `Sortable` (#1535) — a list whose items a pointer puts in order. */
export interface SortableNode extends VisualNodeValue {
  nodeKind: 'sortable';
  child: VisualNodeValue;
  id: string;
  onDropped: (drop: SortDropValue) => void;
  announcements?: SortAnnouncementsValue | null;
  /** The list's own look of a carried item (C# `Sortable.Style`, #1602). */
  style?: SortableTheme | null;
  group?: string;
  axis?: string;
  nests?: boolean;
  /** How far across the axis one depth of the items is indented (C# `Sortable.Indent`, #1594); 0, no depths. */
  indent?: number;
  label?: string;
  onHovered?: ((drop: SortDropValue | null) => void) | null;
  accepts?: ((drop: SortDropValue) => boolean) | null;
  enabled?: boolean;
}

/** Wire shape of the C# `SortableItem` (#1535) — one item a pointer picks up. */
export interface SortableItemNode extends VisualNodeValue {
  nodeKind: 'sortableItem';
  child: VisualNodeValue;
  id: string;
  enabled?: boolean;
  /** The name the keyboard's steps say (C# `SortableItem.Name`); empty, what the item's subtree says. */
  name?: string;
  /** The item's depth in a list whose items have depths (C# `SortableItem.Depth`, #1594). */
  depth?: number;
}

/** The value a C# `ZoneDrop` crosses as (value-types.ts `ZoneDrop`, #2117). */
export interface ZoneDropValue {
  readonly item: string;
  readonly from: string;
  readonly to: string;
  readonly position: { readonly x: number; readonly y: number };
  readonly pointer: { readonly x: number; readonly y: number };
}

/** The value a C# `ZoneAnnouncements` crosses as (#2117): the words a reader hears while the keyboard carries an item
 * over a zone. */
export interface ZoneAnnouncementsValue {
  readonly instructions: string;
  readonly pickedUp: string;
  readonly moved: string;
  readonly refused: string;
  readonly dropped: string;
  readonly putBack: string;
}

/** Wire shape of the C# `DropZone` (#2117) — an area items are carried over and dropped on wherever in it. */
export interface DropZoneNode extends VisualNodeValue {
  nodeKind: 'dropZone';
  child: VisualNodeValue;
  id: string;
  onDropped: (drop: ZoneDropValue) => void;
  announcements?: ZoneAnnouncementsValue | null;
  group?: string;
  /** The app's steps, across and down (C# `DropZone.Step`); 0 on an axis without one. */
  step?: { readonly width: number; readonly height: number } | null;
  onHovered?: ((drop: ZoneDropValue | null) => void) | null;
  accepts?: ((drop: ZoneDropValue) => boolean) | null;
  describes?: ((drop: ZoneDropValue) => string) | null;
  label?: string;
  enabled?: boolean;
}

/** Wire shape of the C# `DragItem` (#2117) — one item carried over a zone. */
export interface DragItemNode extends VisualNodeValue {
  nodeKind: 'dragItem';
  child: VisualNodeValue;
  id: string;
  enabled?: boolean;
  /** The name the keyboard's steps say (C# `DragItem.Name`); empty, what the item's subtree says. */
  name?: string;
}

/** Wire shape of the C# `Hoverable` — pointer-presence callback (S5 programmable hover). */
export interface HoverableNode extends VisualNodeValue {
  nodeKind: 'hoverable';
  child: VisualNodeValue;
  /** true = pointer entered, false = pointer left. */
  onChanged?: (entered: boolean) => void;
}

/**
 * Wire shape of the C# `Simulated` — draws its subtree AS IF it were in these states. The flags are
 * the C# `SimulatedState` by VALUE (Hovered 1, Pressed 2, Focused 4), because that is what a
 * [Flags] enum transpiles to.
 */
export interface SimulatedNode extends VisualNodeValue {
  nodeKind: 'simulated';
  state: number;
  child: VisualNodeValue;
}

/**
 * Wire shape of the C# `OpacityMask` (#1938) — fades its subtree along a gradient of opacities, composited as one group.
 * Layout-transparent, and it changes no hit test.
 */
export interface OpacityMaskNode extends VisualNodeValue {
  nodeKind: 'opacityMask';
  gradient: OpacityGradient;
  child: VisualNodeValue;
}

/** Wire shape of the C# `InFlow` — draws an overlay where it stands, without its layer. */
export interface InFlowNode extends VisualNodeValue {
  nodeKind: 'inFlow';
  child: VisualNodeValue;
}

/** Wire shape of the C# `InheritedComponent`: a value for its subtree, drawn as its child alone. */
export interface InheritedNode extends VisualNodeValue {
  nodeKind: 'inherited';
  child: VisualNodeValue;
}

/** Wire shape of the C# `Measured`: reports the size its child was laid out at, the first included. */
export interface MeasuredNode extends VisualNodeValue {
  nodeKind: 'measured';
  child: VisualNodeValue;
  onChanged?: (size: Size) => void;
}

/** Wire shape of the C# `InView` — reports when its child comes on screen, and when it leaves. */
export interface InViewNode extends VisualNodeValue {
  nodeKind: 'inView';
  child: VisualNodeValue;
  onChanged?: (visible: boolean) => void;
  /** How much has to show before it counts, 0–1: of the child, or of what it can take of a surface it is larger than. */
  threshold?: number;
}

export interface PressableNode extends VisualNodeValue {
  nodeKind: 'pressable';
  child: VisualNodeValue;
  onPressed?: (() => void) | null;
  disabled?: boolean;
  label?: string | null;
  /** Selection for a toggling/picking button — lowers to aria-pressed. null = not selectable. */
  selected?: boolean | null;
  /** PARTLY selected — the "select all" over a mixed set. Checkbox role only (ARIA's own rule);
   * wins over selected. */
  mixed?: boolean;
  /** This pressable OPENS something (accordion header, select field, menu trigger) — lowers to
   * aria-expanded. null = controls no disclosure at all. */
  expanded?: boolean | null;
  /** False: a press leaves the keyboard where it is (Flutter's canRequestFocus), and the pressable
   * leaves the Tab order. */
  canRequestFocus?: boolean;
  /** Composite-item role ('button' | 'radio' | 'checkbox' | 'switch' | 'tab' | 'menuItem' |
   * 'option'): radio and tab lower with roving tabindex (the wrapping Adjustable is the one
   * stop); menuItem/option leave the tab order too (the keyboard lives on the trigger, the
   * highlight rides aria-activedescendant); checkbox/switch keep their own stop. */
  role?: string;
  /** Where a tree item stands (C# `Pressable.TreePlace`): level, position in its set and the set's
   * size, all from one. */
  treePlace?: TreePlaceValue | null;
}

/** The value a C# `TreePlace` crosses as (value-types.ts `TreePlace`). */
export interface TreePlaceValue {
  readonly level: number;
  readonly positionInSet: number;
  readonly sizeOfSet: number;
}

export interface FlexibleNode extends VisualNodeValue {
  nodeKind: 'flexible';
  child: VisualNodeValue;
  /** CSS flex-grow. 0 takes no share of the leftover: the child keeps its basis, or its content. */
  flex: number; /** Spec B14: weight changes animate Base/standard; omitted on a regression (snap). */
  /** CSS flex-basis in dp. Absent or 0 = no basis: a weighted child is sized purely from its weight
   * (the historical shape), a child of weight 0 by its content. */
  basis?: number;
  /** CSS flex-shrink. Absent = 1, which is what this realizer has always emitted. */
  shrink?: number;
  /** Never narrower than its content on one line (#814). Absent = false. */
  keepsContent?: boolean;
  animateChanges?: boolean;
}

export interface SpacerNode extends VisualNodeValue {
  nodeKind: 'spacer';
  flex: number;
  fixedLength: number;
  /** Spec B14: weight changes animate Base/standard; omitted on a regression (snap). */
  animateChanges?: boolean;
}

export type AlignmentValue =
  | 'topStart'
  | 'topCenter'
  | 'topEnd'
  | 'centerStart'
  | 'center'
  | 'centerEnd'
  | 'bottomStart'
  | 'bottomCenter'
  | 'bottomEnd';

/** Spec §06 loop motion: a transform-only translate loop around one child. Offsets are fractions
 * of the node's OWN width (CSS translateX(%) base == the native realizer's offset math). */
export interface LoopMotionNode extends VisualNodeValue {
  nodeKind: 'loopMotion';
  child: VisualNodeValue;
  effect: LoopEffectValue;
  /** Where each period starts and ends, in the effect's unit (#713): a fraction of the width, a factor, an opacity. */
  from: number;
  to: number;
  durationMs: number;
  /** The curve each period moves on; linear when null. */
  curve?: CurveValue | null;
  /** `restart` or `reverse`: a loop never stops. */
  repeat?: AnimationRepeatValue;
  /** How far into its period the loop is ahead, at least 0 and below 1. */
  phase?: number;
  /** Reduce Motion policy: decorative loops hide entirely at rest (Skeleton shimmer, a pulse ring). */
  hideAtRest?: boolean;
}

/** Spec B15: the canonical activity indicator — 8 phase-staggered rrect bars, 800ms/rev. */
export interface SpinnerNode extends VisualNodeValue {
  nodeKind: 'spinner';
  size: number;
  color?: ColorTokenValue | null;
}

/** Phase C viewport layer: the child escapes the page flow (fixed inset-0 stacking layer). */
export interface OverlayNode extends VisualNodeValue {
  nodeKind: 'overlay';
  child: VisualNodeValue;
  /** false = non-modal layer (Toast): pointer events pass through outside the child. */
  modal?: boolean;
  /** The dialog's accessible NAME (aria-label) — a Dialog passes its title. */
  label?: string | null;
  /** An ALERT dialog (destructive confirm) — role="alertdialog", announced assertively. */
  alert?: boolean;
  /** Visibility while `motion` is set — a closed layer stays mounted and animates out. */
  open?: boolean;
  /** Open/close motion: the layer stays mounted in both states and fades between them. */
  motion?: TransitionSpecValue | null;
}

/** Spec §06 enter motion: the subtree animates IN when it first appears ('fade' | 'slideUp'). */
export interface PresenceNode extends VisualNodeValue {
  nodeKind: 'presence';
  child: VisualNodeValue;
  enter?: string;
}

/** Navigation semantics: the child becomes a link to destination (web <a>; native host seam). */
export interface LinkNode extends VisualNodeValue {
  nodeKind: 'link';
  destination: string;
  child: VisualNodeValue;
  label?: string | null;
  /** Keeps the reader where they are instead of starting the new page at its top (C# twin). */
  keepsPosition?: boolean;
  /** This link points at the page the reader is ON — aria-current="page" (C# twin). */
  current?: boolean;
  /** Opens the destination beside the page, in a new tab (C# `Link.OpensBeside`, #941). */
  opensBeside?: boolean;
}

/** Gestures v2: vertical drag-to-dismiss — the child follows a downward drag; releasing past the
 * threshold fires onDismiss, short of it glides back. */
export interface DragDismissNode extends VisualNodeValue {
  nodeKind: 'dragDismiss';
  child: VisualNodeValue;
  onDismiss?: (() => void) | null;
}

/**
 * The C# `ITextInputFormatter` (#1966), member for member: the rule a text entry's edits pass through before they
 * land, and the door its undo, redo and overwrite commands reach. A transpiled class (a mask's `MaskFormatter`) or an
 * app's own satisfies it structurally.
 */
export interface ITextInputFormatter {
  /** The field's state after the edit, or `current` itself when the edit is refused. */
  format(current: TextEditingValue, edit: TextEdit): TextEditingValue;
  /** The field's state after the command, or null when the formatter does not take it. */
  command(current: TextEditingValue, command: TextCommandValue): TextEditingValue | null;
  /** Whether what the field takes is prose. */
  readonly prose: boolean;
  /** Whether a typed character replaces the one after the caret. */
  readonly overwriting: boolean;
  /** Whether the character at `index` of `text` is the formatter's own rather than one that was entered. */
  isLiteral(text: string, index: number): boolean;
}

/** Spec B9/B10 primitive: single-line text entry — a real chrome-less <input> on web. */
export interface TextEntryNode extends VisualNodeValue {
  nodeKind: 'textEntry';
  value: string;
  onChanged?: ((value: string) => void) | null;
  placeholder?: string | null;
  /** The accessible name (aria-label web / AX label native) — a placeholder is only a hint. */
  label?: string | null;
  /** Helper/error caption text — associated (describedby) and announced (polite live region)
   * through the entry's sr-only twin; the visible caption is a sibling the entry can't reference. */
  description?: string | null;
  /** The value fails validation — surfaced as aria-invalid, never worded into the name. */
  invalid?: boolean;
  onSubmit?: (() => void) | null;
  disabled?: boolean;
  obscure?: boolean;
  /** What the field takes (C# `TextEntryKind`): its keyboard, its autofill, and that a value is no prose. */
  kind?: TextEntryKindValue;
  /** The rule every edit passes through before it lands (C# `Formatter`, #1966); null takes edits as made. */
  formatter?: ITextInputFormatter | null;
  role?: TypeRoleValue | null;
  /** False where the field draws the placeholder itself (C# `TextEntry.DrawsPlaceholder`, #3010). */
  drawsPlaceholder?: boolean;
  /** Read and not changed (C# `TextEntry.ReadOnly`, #3010). */
  readOnly?: boolean;
  /** Selects all of the text whenever the entry takes the keyboard, by autofocus or Tab; a press
   * inside it still puts the caret where it pressed. */
  selectOnFocus?: boolean;
  /** Line count: 1 (default) is the single-line input, more makes it a textarea that tall. */
  lines?: number;
}

export interface ScrollViewNode extends VisualNodeValue {
  nodeKind: 'scrollView';
  child: VisualNodeValue;
  /** ScrollAxis as camelCase member string ('vertical' | 'horizontal'). */
  axis: string;
  width?: SizeValueValue;
  height?: SizeValueValue;
  /** Programmatic scroll position in dp (applied once, on adoption — the browser owns it after). */
  offset?: number;
  /** Where it is asked to go after that, honoured once per version (C# `ScrollRequest`). */
  request?: { readonly version: number; readonly offset: number } | null;
  /** Where it IS, whenever that changes — what a windowed list reads to know what to build. */
  onScrolled?: ((offset: number) => void) | null;
  /** The viewport's size, both extents of the room inside the scroller, reported after the pass mounts it and
   * again whenever either changes (C# `ScrollView.OnViewportChanged`, an `Action<Size>`). */
  onViewportChanged?: ((viewport: { width: number; height: number }) => void) | null;
  /** The content is never smaller than the viewport (C# `ScrollView.FillViewport`). */
  fillViewport?: boolean;
  /** What the content before the offset has grown by, as a running total whose changes the view moves by
   * (C# `ScrollView.OffsetCorrection`), or null for a view that takes none. */
  offsetCorrection?: number | null;
}

/** One axis of a table (the C# `TableSpans`): how many, how far each reaches, where each starts. */
export interface TableSpansLike {
  readonly count: number;
  readonly total: number;
  extentOf(index: number): number;
  offsetOf(index: number): number;
  indexAt(offset: number): number;
}

/** A rectangle in a table viewport's own coordinates, as the scroll model answers it. */
export interface TableRectValue {
  x: number;
  y: number;
  width: number;
  height: number;
}

/**
 * The scroll behind a table viewport as a realizer sees it (the C# `ITableScrollModel`): what a host
 * may tell it, and the offset it reads back. Every decision about a movement is its answer.
 */
export interface TableScrollModelLike {
  readonly offset: { across: number; down: number };
  readonly reach: { across: number; down: number };
  readonly viewport: { width: number; height: number };
  arrange(
    window: Size,
    gridAcross: number,
    gridDown: number,
    pinnedAcross: number,
    pinnedDown: number,
    reduceMotion: boolean,
  ): { width: number; height: number };
  wheel(across: number, down: number, stepped: boolean, modifiers: number): { across: number; down: number };
  pointer(phase: PointerPhaseValue, position: Point, kind: string, time: number): boolean;
  advance(time: number): boolean;
  trackOf(axis: string): TableRectValue | null;
  thumbOf(axis: string): TableRectValue | null;
  apply(request: unknown, rows: TableSpansLike, columns: TableSpansLike, pinnedRows: number, pinnedColumns: number): boolean;
  reveal(area: Rect, across: boolean, down: boolean): boolean;
  goTo(offset: { across: number; down: number }, animated: boolean): void;
  key(key: string, modifiers: number): boolean;
  autoScroll(pointer: Point | null): void;
}

export interface TableViewCellNode extends VisualNodeValue {
  nodeKind: 'tableViewCell';
  child: VisualNodeValue;
  row: number;
  column: number;
  rows: number;
  columns: number;
  mark: boolean;
  /** How a keyed mark moves to another range (C# `TableViewCell.Glide`), or null to stand at once. */
  glide?: MotionSpecValue | null;
  /** What the cell is in a table or a grid (C# `TableViewCell.Role`); a cell when absent. */
  role?: TableCellRoleValue;
  /** In a grid, whether the cell is in the selection (C# `TableViewCell.Selected`). */
  selected?: boolean;
  /** In a grid, whether the cell is the current one (C# `TableViewCell.Current`). */
  current?: boolean;
}

export interface TableViewportNode extends VisualNodeValue {
  nodeKind: 'tableViewport';
  rows: TableSpansLike;
  columns: TableSpansLike;
  scroll: TableScrollModelLike;
  pinnedRows: number;
  pinnedColumns: number;
  width?: SizeValueValue;
  height?: SizeValueValue;
  request?: unknown;
  onScrolled?: ((offset: { across: number; down: number }) => void) | null;
  onViewportChanged?: ((viewport: { width: number; height: number }) => void) | null;
  label?: string | null;
  /** False: no Tab stop of its own and no keys (the C# `CanRequestFocus`). */
  canRequestFocus?: boolean;
  /** What the viewport is to a reader (C# `TableViewport.Role`); a group when absent. */
  role?: TableRoleValue;
  cells: TableViewCellNode[];
}

/**
 * What a surface OFFERS and EXPLAINS over what it draws (C# `CodeSurface` and `SheetSurface`, which give the four
 * members one meaning): a list of options at a point of its own coordinates, the option the keyboard is on, and notes
 * at points of its own coordinates. Lowered by one function for both (`lowering/offers.ts`).
 */
export interface SurfaceOffers {
  /** What the surface offers at its caret: drawn over what it draws and its caret at `optionsOrigin`, the door
   * naming it and pointing at `highlightedOption`. */
  options?: VisualNodeValue | null;
  /** Where the options stand: their top left, in the surface's coordinates. */
  optionsOrigin?: { readonly x: number; readonly y: number } | null;
  /** The option row the keyboard is on, in tree order over the options' option rows, or -1. */
  highlightedOption?: number;
  /** What the surface explains: positioned nodes, each at its start and top in the surface's coordinates, drawn over
   * what it draws and its carets. A note takes the pointer: over one, the model hears nothing, and a press on it is
   * its own. */
  notes?: readonly VisualNodeValue[] | null;
  /** Told how much room there is for the options and the notes, once a pass is written and while something shows
   * (C# `OnRoomChanged`). */
  onRoomChanged?: ((room: SurfaceRoom) => void) | null;
}

export interface SheetSurfaceNode extends VisualNodeValue, SurfaceOffers {
  nodeKind: 'sheetSurface';
  child: VisualNodeValue;
  /** The live engine (the C# `ISheetSurfaceModel`) — a transpiled class, not a copy of its state. */
  model: SheetSurfaceModelLike;
  onChanged?: (() => void) | null;
  label?: string | null;
  /** The entry's caret ink (C# `SheetSurface.CaretColor`), the cell text's: the realizer paints the
   * carets over what the child drew. */
  caretColor?: ColorTokenValue | null;
  /** What the grid says now (C# `SheetSurface.Announcement`), published as a polite announcement. */
  announcement?: string;
}

/**
 * The spreadsheet's engine as a realizer sees it (the C# `ISheetSurfaceModel`): everything a host may
 * tell it, and the code surface's text door beside it. What a key or a press MEANS is its answer, and the
 * cells, the band and the cell's editor are drawn by the component above the surface, so a realizer
 * paints only the entry's carets, which blink.
 */
export interface SheetSurfaceModelLike extends TextDoorModelLike {
  /** The entry's carets while the cell's editor holds them, the primary first; none otherwise. */
  readonly carets: readonly SurfaceRectLike[];
  /** Where the platform's text input stands: the primary caret while editing, the active cell before. */
  readonly inputBounds: SurfaceRectLike;
  /** A press is about to take the keyboard for the surface: said before the keyboard moves to it and before the press is
   * handed to `handlePointer`, so the engine tells the blur this press causes from any other. */
  pressBegins(): void;
  handlePointer(
    phase: PointerPhaseValue,
    position: Point,
    modifiers: number,
    clicks: number,
    kind: string,
  ): boolean;
  /** What the pointer looks like resting at a point: a PointerCursor member name ('crosshair'). */
  cursorAt(position: Point): string;
}

/** Arrow-key adjustment semantics — one Tab stop wrapping a slider-like control. */
export interface AdjustableNode extends VisualNodeValue {
  nodeKind: 'adjustable';
  child: VisualNodeValue;
  onAdjust?: (direction: number) => void;
  label?: string;
  /** ARIA identity of the host — 'slider' (default), 'tablist', 'radiogroup' or 'separator'. */
  role?: 'slider' | 'tablist' | 'radiogroup' | 'separator';
  /** The axis the value moves along (C# `Adjustable.Axis`), 'horizontal' unless said: what a reader
   * hears as the orientation of a slider or a separator. */
  axis?: 'vertical' | 'horizontal';
  /** Where the value sits, for a role that has one; absent on a tablist or a radiogroup. */
  value?: RangeValueValue | null;
  /** The value IN WORDS, said INSTEAD of the number — for a role that HAS one (#243). */
  valueText?: string | null;
}

/**
 * A bar REPORTING how far along something is (C# twin: Progress). Not a control — no tab index and
 * no handler; `value` absent means INDETERMINATE, which is a state the role exists to announce
 * rather than a value that went missing.
 */
export interface ProgressNode extends VisualNodeValue {
  nodeKind: 'progress';
  child: VisualNodeValue;
  label?: string;
  /** How far along, over the range it covers; absent when indeterminate. */
  value?: RangeValueValue | null;
  /** The value IN WORDS, said INSTEAD of the number — and said even when there is none (#243). */
  valueText?: string | null;
}

/**
 * A region the platform WATCHES (C# twin: LiveRegion) — what changes inside it is announced
 * wherever the user happens to be, and focus never moves. Announcing is not labelling: a label says
 * what a thing IS and is read on arrival, a live region says what just HAPPENED.
 */
export interface LiveRegionNode extends VisualNodeValue {
  nodeKind: 'liveRegion';
  child: VisualNodeValue;
  /** How hard the announcement interrupts; 'polite' when absent, as on the C# side. */
  urgency?: LiveRegionUrgencyValue;
  /** What the region is FOR, when the subtree alone does not say it. */
  label?: string;
}

export type { LiveRegionUrgencyValue } from './enums.generated';

/** One control of several nodes (C# twin: Control): the boxes inside it follow its states. */
export interface ControlNode extends VisualNodeValue {
  populated?: boolean | null;
  nodeKind: 'control';
  child: VisualNodeValue;
  disabled?: boolean;
}

/** A labelled group (C# twin: Group) — a reader names it by its label and then walks into it. */
export interface GroupNode extends VisualNodeValue {
  nodeKind: 'group';
  child: VisualNodeValue;
  /** The group's name; none is announced when absent or empty. */
  label?: string;
}

/** A subtree a reader hears as one stop (C# twin: MergeSemantics). */
export interface MergeSemanticsNode extends VisualNodeValue {
  nodeKind: 'mergeSemantics';
  child: VisualNodeValue;
  /** 1 to 6 when the stop is a heading, else null or absent (a payload may predate the field). */
  headingLevel?: number | null;
}

/** A subtree a reader passes over (C# twin: ExcludeSemantics). */
export interface ExcludeSemanticsNode extends VisualNodeValue {
  nodeKind: 'excludeSemantics';
  child: VisualNodeValue;
  /** Whether it is passed over now; absent reads as true, the C# default. */
  excluding?: boolean;
}

/** The part that names its nearest nameable (C# twin: LabelPart, #1916). */
export interface LabelPartNode extends VisualNodeValue {
  nodeKind: 'labelPart';
  child: VisualNodeValue;
  /** Whether it names only the container around it, never a control beside it; absent reads as false. */
  namesContainer?: boolean;
}

/** The child a border makes way for (C# twin: BorderCutout, #3011). */
export interface BorderCutoutNode extends VisualNodeValue {
  nodeKind: 'borderCutout';
  child: VisualNodeValue;
  /** How far the gap reaches past each end of the child; absent reads as 0. */
  padding?: number;
}

/** The part that describes its nearest nameable (C# twin: DescriptionPart, #1916). */
export interface DescriptionPartNode extends VisualNodeValue {
  nodeKind: 'descriptionPart';
  child: VisualNodeValue;
}

/** A part named by its author (C# twin: Semantics, #1935). */
export interface SemanticsNode extends VisualNodeValue {
  nodeKind: 'semantics';
  child: VisualNodeValue;
  /** The part's name; absent or empty names nothing, the C# default. */
  label?: string;
}

/**
 * Wire shape of the C# `RangeValue`: the trio ARIA calls now/min/max. One object rather than three
 * fields because `role="slider"` REQUIRES a now, and a now without its bounds is read against ARIA's
 * own 0-100 default — wrong for every slider in this system.
 *
 * THE WORDS ARE NOT HERE (#243). They sit on the NODE (`valueText`), because tying them to a number
 * meant an indeterminate bar — which has none by definition — lost them too.
 */
export interface RangeValueValue {
  now: number;
  min: number;
  max: number;
}

/**
 * A TWO-DIMENSIONAL composite (C# twin: Navigable) — one Tab stop, arrows moving inside it. The
 * host reads the keys and reports an abstract MOVE; the composite decides what a move means. Rows
 * are structural: a grid whose cells are not inside rows is an invalid accessibility tree, and the
 * realizer emits them `display:contents` so layout never sees them.
 */
export interface NavigableNode extends VisualNodeValue {
  nodeKind: 'navigable';
  rows: VisualNodeValue[];
  onMove?: (move: NavigableMoveValue) => void;
  /** A printable character typed while the composite holds the focus (C# `OnTextSearch`). */
  onTextSearch?: ((text: string) => void) | null;
  label?: string;
  role?: 'grid' | 'tree';
  /** Whether rows[0] holds the column headers (a calendar's day-name row). */
  hasHeaderRow?: boolean;
  /** The focused cell as [row, item] — announced through aria-activedescendant. A C# tuple
   * crosses as a plain array and the transpiler cannot promise its arity, so the type is what a
   * tuple actually becomes; the realizer reads exactly two entries. */
  activeCell?: readonly number[] | null;
}

/**
 * An EDITABLE code surface: the child draws the lines, this adds the carets, the selection and a
 * keyboard. Everything a key or a click MEANS, and where every mark goes, lives in the MODEL, which
 * is transpiled from the same C# the native host calls — so the two surfaces cannot drift on what
 * ⌥← does or where column 12 is.
 */
export interface CodeSurfaceNode extends VisualNodeValue, SurfaceOffers {
  nodeKind: 'codeSurface';
  child: VisualNodeValue;
  /** The live engine (the C# `ICodeSurfaceModel`) — a transpiled class, not a copy of its state. */
  model: CodeSurfaceModelLike;
  onChanged?: (() => void) | null;
  label?: string | null;
  /** Why the text is invalid, or how to fill it (C# `CodeSurface.Description`): the door's description,
   * through the surface's hidden twin, as a text entry's. */
  description?: string | null;
  /** What the surface holds fails validation (C# `CodeSurface.Invalid`): the door's `aria-invalid`. */
  invalid?: boolean;
  /** The caret's ink (C# `CodeSurface.CaretColor`) — an editor on an inverse slab writes with an
   * ink of its own, and the page theme's would vanish into the slab. The selection needs none here:
   * the component draws it, in the code's own layers. */
  caretColor?: ColorTokenValue | null;
}

/** A rectangle the model answers, in the surface's own coordinates. */
export interface SurfaceRectLike {
  readonly x: number;
  readonly y: number;
  readonly width: number;
  readonly height: number;
}

/** The C# `TextReading`: the text a reader hears as a field's value, and the selection in it, in UTF-16
 * code units of that text. */
export interface TextReadingLike {
  readonly text: string;
  readonly anchor: number;
  readonly focus: number;
}

/**
 * What a surface that keeps its text to itself is told of a key, some text, a composition, the clipboard's events
 * and focus: the members `ICodeSurfaceModel` and `ISheetSurfaceModel` share, which the text door feeds.
 */
export interface TextDoorModelLike {
  /** `unmodified` is the key with no modifier held, given where one changed the character `key` names, as Option does on
   * a Mac. A sheet's keymap has no chord it would change, and reads `key` alone. */
  handleKey(
    key: string,
    modifiers: number,
    convention: KeyboardConventionValue,
    clipboard: unknown,
    unmodified?: string | null,
  ): boolean;
  handleText(text: string): boolean;
  setComposition(text: string): boolean;
  copyText(): string;
  cut(): string;
  paste(text: string): boolean;
  /** The node the surface's focus is (#1900): the app asks it for the keyboard, and the model hears it. */
  readonly focusNode: FocusNode;
  /** Whether Escape pressed now would be the surface's own (an edit to cancel, a list, a card, a snippet or a second
   * caret to close), asked before a binding of Escape around it fires (#1181). */
  claimsEscape(convention: KeyboardConventionValue): boolean;
}

/**
 * The C# `ICodeSurfaceModel`, member for member: what a realizer may TELL the engine and ASK it.
 * The transpiled controller satisfies it structurally. Nothing here turns a column into pixels or
 * decides what a click means — that is the point of the interface.
 */
export interface CodeSurfaceModelLike extends TextDoorModelLike {
  /** Every caret, the primary first — the one mark the realizer paints, on top, and blinks. */
  readonly carets: readonly SurfaceRectLike[];
  /** Changes whenever the primary caret should be brought into view. */
  readonly revealVersion: number;
  /** What a screen reader hears the surface hold, and where its caret stands in it (#1333). */
  readonly reading: TextReadingLike;
  handlePointer(
    phase: PointerPhaseValue,
    position: Point,
    modifiers: number,
    clicks: number,
  ): boolean;
  /** What the pointer looks like resting at a point: a PointerCursor member name ('text', 'pointer'). */
  cursorAt(position: Point): string;
}

/** A live camera surface — the session id names the MediaStream the runtime attaches. */
export interface CameraPreviewNode extends VisualNodeValue {
  nodeKind: 'cameraPreview';
  session?: { id: string } | null;
  width: number;
  height: number;
  cornerRadius?: CornerRadiiValue | null;
  label?: string;
}

/**
 * An embedded, isolated web document (C# twin: `WebFrame`). `sandbox` crosses as the [Flags]
 * NUMBER — 1 scripts, 2 same-origin, 4 forms, 8 popups loosen the isolation; 16 payment, 32 camera,
 * 64 microphone, 128 location, 256 fullscreen, 512 copy to clipboard, 1024 passkeys hand the document
 * something of the page's — and the lowering spells `sandbox` and `allow`.
 */
export interface WebFrameNode extends VisualNodeValue {
  nodeKind: 'webFrame';
  /** An address or an inline document — never both. See WebContent in value-types.ts. */
  content?: { value: string; isInline: boolean } | null;
  sandbox: number;
  title?: string;
  width?: SizeValueValue;
  height?: SizeValueValue;
  cornerRadius?: CornerRadiiValue | null;
  /** What the framed document posts, from the frame's own origin only (C# `FrameMessage`, #2078). */
  onMessage?: ((message: FrameMessageValue) => void) | null;
  /** A message for the framed document, posted once per version (C# `FramePost`, #2078). */
  post?: { readonly version: number; readonly kind: string; readonly data: string } | null;
}

/** One message between a page and the page it frames (C# `FrameMessage`, #2078). */
export interface FrameMessageValue {
  readonly kind: string;
  readonly data: string;
  readonly origin: string;
}

export interface ImageNode extends VisualNodeValue {
  nodeKind: 'image';
  source: ImageSourceValue;
  /** The DARK-mode artwork (C# `Image.DarkSource`); null = one image serves both. */
  darkSource?: ImageSourceValue | null;
  /** C# `Image.Width` and `Height`: dp, a fill, the window less an inset, or the hug of an axis left out (#682). */
  width: SizeValueValue;
  height: SizeValueValue;
  /** C# `Image.AspectRatio`: width over height, 0 when the source's own decides. */
  aspectRatio?: number;
  /** C# `Image.Aspect`, `HeightAt` and `WidthAt`, which the lowering derives a size left out by. */
  readonly aspect: number;
  heightAt(width: number): number;
  widthAt(height: number): number;
  /** ImageFit as camelCase member string ('contain' | 'cover' | 'stretch'). */
  fit: string;
  label: string;
  cornerRadius?: CornerRadiiValue;
  /** C# `Image.FocalPoint`: the picture's point held at the same fraction of the box (#1785); the
   * centre when absent. */
  focalPoint?: Point | null;
  /** C# `Image.Zoom`: how much closer than its fit, around the focal point; 1 when absent. */
  zoom?: number;
}

/** Wire shape of the C# `ImageSource`: where a picture is, and the size its file states (0 when not known). */
export interface ImageSourceValue {
  location: string;
  width: number;
  height: number;
}

/** Wire shape of the C# `IconGlyph`: target-neutral path data (any pack or the curated set). */
export interface IconGlyphValue {
  name: string;
  path: string;
  style?: string;
  viewBox?: string;
  strokeWidth?: number;
  /** The fill's rule: even-odd where true, nonzero otherwise (#1210). */
  evenOdd?: boolean;
  /** C# `IconGlyph.MatchTextDirection`: the glyph is drawn mirrored where its element reads right to left. */
  matchTextDirection?: boolean;
}

export interface IconNode extends VisualNodeValue {
  nodeKind: 'icon';
  /** The RESOLVED glyph — curated names resolve at construction, pack glyphs arrive whole. */
  glyph: IconGlyphValue;
  /** Null takes the box's `content.iconSize`, and 24 where none states one (C# `Icon.Size`, #1577). */
  size?: number | null;
  color?: ColorTokenValue | null;
  label?: string | null;
}

/** A vector shape at ANY size — the same path data an icon carries. */
export interface VectorNode extends VisualNodeValue {
  nodeKind: 'vector';
  /** The RESOLVED glyph — curated names resolve at construction, pack glyphs arrive whole. */
  glyph: IconGlyphValue;
  /** The box's WIDTH in dp (C# `Vector.Size`). */
  size: number;
  /** The box's HEIGHT in dp — `size` unless the author gave the shape an aspect of its own. */
  height?: number;
  color?: ColorTokenValue | null;
  label?: string | null;
}

/**
 * W3: a component draws its OWN shapes inside the box the layout gives it, once per frame — a
 * sunburst, a simulation, a chart recomputed from data that never stops. The painter's vocabulary
 * is the ENGINE's (rects, circles, annular sectors, strokes), so the same calls draw on both
 * targets; here they become inline SVG.
 */
export interface CanvasNodeValue extends VisualNodeValue {
  nodeKind: 'canvas';
  draw: (painter: ICanvasPainter) => void;
  width?: SizeValueValue;
  height?: SizeValueValue;
  onPointerDown?: ((pointer: CanvasPointerValue) => void) | null;
  onPointerMove?: ((pointer: CanvasPointerValue) => void) | null;
  onPointerUp?: ((pointer: CanvasPointerValue) => void) | null;
  onPointerLeave?: (() => void) | null;
  onPointerCancel?: (() => void) | null;
  label?: string | null;
}

/**
 * The C# `ICanvasPainter` twin — the shapes a canvas can draw, in its own coordinates.
 *
 * A BOX is a `Rect` and a POINT is a `Point`, exactly as on the C# side: a page's draw callback is
 * TRANSPILED into calls against this, so the two shapes have to be the same one. The four-float
 * spelling this replaces was the version that made the vocabulary's own words decorative.
 */
export interface ICanvasPainter {
  readonly size: Size;
  fillRect(box: Rect, color: ColorTokenValue, cornerRadius?: number): void;
  strokeRect(box: Rect, color: ColorTokenValue, strokeWidth: number, cornerRadius?: number): void;
  fillCircle(center: Point, radius: number, color: ColorTokenValue): void;
  fillAnnularSector(center: Point, innerRadius: number, outerRadius: number, startAngle: number, endAngle: number, color: ColorTokenValue, cornerSmoothing?: number): void;
  line(from: Point, to: Point, color: ColorTokenValue, strokeWidth: number): void;
}

/** A pointer event in a canvas's own coordinates (the C# `CanvasPointer` twin). */
export interface CanvasPointerValue {
  x: number;
  y: number;
  pressed: boolean;
  modifiers: number;
}

/** `VectorPaintKind` transpiles to camelCase member strings. */
export type { VectorPaintKindValue } from './enums.generated';

/** One stop of a gradient: where it sits along the run (0 to 1) and the colour there. */
export interface VectorStopValue {
  offset: number;
  color: ColorValue;
}

/**
 * Mirrors `VectorGradient`, in the SVG's own terms. `userSpace` false (the default) makes the
 * coordinates FRACTIONS of the shape's own box; true makes them coordinates on the viewBox grid.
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

/** Mirrors `VectorPaint`: not painted, painted in whatever tints me, a colour of its own, or a RUN
 * of colours — each a different answer, and a null could only have been one of them. */
export interface VectorPaintValue {
  kind: VectorPaintKindValue;
  color: ColorValue;
  gradient?: VectorGradientValue | null;
}

/** One shape of a drawing — path data on the artwork's own grid, plus how it paints. */
export interface VectorShapeValue {
  path: string;
  fill: VectorPaintValue;
  stroke: VectorPaintValue;
  strokeWidth: number;
  evenOdd: boolean;
  opacity: number;
  /** What assistive tech announces for the shape (#674). */
  label?: string | null;
  /** A press inside the path, or Enter or Space while focused; absent keeps the shape a picture. */
  onPressed?: (() => void) | null;
  /** The toggle state, announced as pressed or not. */
  selected?: boolean | null;
  /** The paint under the pointer: fill (`background`), stroke (`borderColor`, `borderWidth`), opacity. */
  hover?: StyleDiffValue | null;
}

/** Mirrors `VectorDrawing`: what a `.svg` FILE became, read once at build time. */
export interface VectorDrawingValue {
  minX: number;
  minY: number;
  width: number;
  height: number;
  shapes: VectorShapeValue[];
}

/** Vector ARTWORK: several shapes, each in the colour its designer chose. */
export interface DrawingNode extends VisualNodeValue {
  nodeKind: 'drawing';
  artwork: VectorDrawingValue;
  /** The box's WIDTH: dp, or a fill of the width the parent offers. */
  width: SizeValueValue;
  /** The height the author decided, in dp; 0 when the artwork's aspect decides it. */
  height: number;
  /** What answers the shapes the file left as `currentColor`. */
  tint?: ColorTokenValue | null;
  label?: string | null;
}

export interface StackNode extends VisualNodeValue {
  nodeKind: 'stack';
  align: AlignmentValue;
  width?: SizeValueValue;
  height?: SizeValueValue;
  children: VisualNodeValue[];
}

export interface PositionedNode extends VisualNodeValue {
  nodeKind: 'positioned';
  child: VisualNodeValue;
  top?: number | null;
  end?: number | null;
  bottom?: number | null;
  start?: number | null;
  /** Edges as fractions of the stack (0.3 = 30%), each added to its point offset. */
  topFraction?: number | null;
  endFraction?: number | null;
  bottomFraction?: number | null;
  startFraction?: number | null;
  /** A move by fractions of the child's OWN size, after placement (-0.5 centres on the anchor). */
  shiftX?: number;
  shiftY?: number;
  /** Spec S7: explicit stacking inside the Stack — higher paints on top; 0 = flow order. */
  layer?: number;
}

/** A shared component: the lowering expands it by calling `build(context)` (pure, mode-free). */
export interface ComponentNode extends VisualNodeValue {
  nodeKind: 'component';
  build(context: unknown): VisualNodeValue;
}
