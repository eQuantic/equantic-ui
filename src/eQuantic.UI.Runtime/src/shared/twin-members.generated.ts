/**
 * GENERATED — do not edit. Every member a page may read of a C# vocabulary type, named on its twin, so
 * `tsc` fails on one the twin lacks or holds in another shape: a member JavaScript does not find is
 * `undefined`, and nothing else says so. Nothing imports this module, so it ships nothing.
 * Regenerate: EQ_UPDATE_TWIN_MEMBERS_TS=1 dotnet test eQuantic.UI.Web.Tests
 * (TwinMembersTsGeneratorTests pins this file byte-for-byte against the generator).
 *
 * An error here names the member: write it on the twin, or mark it `[ServerOnly]` in C# where a page has
 * no use for it, and eqc refuses the read (EQ2010).
 */
import type { StatefulComponent, StatelessComponent, UiComponent } from '../core/component';
import type { Navigator } from '../router/navigator';
import type { AnimatedBuilder } from './animated-builder-node';
import type { CalendarNames } from './calendar-names';
import type { CameraPreview } from './camera-preview-node';
import type { Canvas } from './canvas-node';
import type { CanvasPointer } from './canvas-pointer';
import type { CodeSurface } from './code-surface-node';
import type { ContentStyle } from './content-style';
import type { CultureCalendar } from './culture-calendar';
import type { CustomMultiChildLayout, CustomSingleChildLayout } from './custom-layout-nodes';
import type { DataPalette, DivergingScale, StatusScale } from './data-palette';
import type { MotionRoles, PhotonTheme, Sizing } from './design-system.generated';
import type { DevelopmentNotices } from './development-notices';
import type { AppLifecycleRelay } from './devices/app-lifecycle';
import type { UiDispatcher } from './devices/ui-dispatcher';
import type { Focus, FocusScope } from './focus-nodes';
import type { Hero, HeroPicture } from './hero-node';
import type { CuratedIcons, IconGlyph } from './icon-glyph';
import type { LayoutBuilder } from './layout-builder-node';
import type { MultiChildLayoutDelegate, SingleChildLayoutDelegate } from './layout-delegates';
import type { Listener } from './listener-node';
import type { Measured } from './measured-node';
import type { Curve, Motion } from './motion.generated';
import type { Overlay } from './overlay-nodes';
import type { ComponentContext } from './photon-context';
import type { PickedFile } from './picked-file';
import type { FileFilter, GeoLocation, ImageData, MotionReading, MotionSpec, MotionVector, NetworkState, PasskeyResult, ServerConnection, ServerTopic, ServerTopicRefusal, SpringSpec, UploadPolicy, UploadedFile, WindowSizeClasses } from './primitive-values';
import type { RawGestureDetector } from './raw-gesture-detector-node';
import type { ReferenceTones } from './reference-tones';
import type { RouteValues } from './route-values';
import type { SheetSurface } from './sheet-surface-node';
import type { SheetTheme } from './sheet-theme';
import type { Sortable, SortableItem } from './sortable-nodes';
import type { TableViewCell, TableViewport } from './table-nodes';
import type { AppThemeExtensions, BadgeTheme, ButtonTheme, CalendarTheme, CardTheme, CheckboxParts, CheckboxTheme, ChipStyles, ChipTheme, ColorRoleExtensions, ControlsTheme, DensityLadder, FieldParts, IconButtonStyles, IconButtonTheme, InputTheme, ListTheme, MarkdownTheme, MenuTheme, ModalTheme, NavigationTheme, NoticeTheme, PartDiff, PartStyle, ProgressParts, ProgressSizes, ProgressTheme, RadioParts, RadioTheme, SegmentedTheme, SelectionControlsTheme, SizeLadder, SizeStyles, SliderTheme, SortableTheme, StepperParts, SwitchParts, SwitchTheme, TableTheme, ThemeBorder, ThemeBorderSide, ThemeBrush, ThemeColor, ThemeShadow, VariantStyles } from './theme-slots';
import type { TransitionSpec } from './transition-spec';
import type { Upload } from './upload';
import type { Border, BorderSide, BoxConstraints, Color, ColorToken, ContextRequest, CornerRadii, EdgeInsets, FaceName, FluidSize, FontFamily, FontFile, FrameMessage, FramePost, ImageSource, LayoutMetrics, Point, PointerEvent, Rect, ResolvedInsets, ScrollRequest, ShadowSpec, Size, SizeValue, SortAnnouncements, SortDrop, Space, SpaceScale, SurfaceRoom, TableOffset, TableRange, TableScrollRequest, TextEdit, TextEditingValue, TextReading, ThemeValues, Transform2D, TreePlace, TypeScale, TypeScaling, TypeStop, TypeStyle, VariantColors, WebContent, ZoneAnnouncements, ZoneDrop } from './value-types';
import type { VisualNodeExtensions } from './visual-node-extensions';
import type { AdaptiveNode, Adjustable, Anchored, ArtworkPattern, BorderCutout, Box, BoxStyle, Brush, Column, ContextTarget, Control, DescriptionPart, Directionality, DragDismiss, Draggable, Drawing, DrawingPattern, DropTarget, ExcludeSemantics, Flexible, Gradient, GradientLine, GradientStop, Grid, GridPattern, GridTrack, Group, Hoverable, Icon, Image, ImagePattern, InFlow, InView, InheritedComponent, KeyChord, LabelPart, LayeredBrush, LayoutId, LinearGradient, LinearOpacityGradient, Link, LiveRegion, LoopMotion, MergeSemantics, Navigable, OpacityGradient, OpacityMask, OpacityStop, Pattern, Pinned, Positioned, Presence, Pressable, Progress, RadialExtent, RadialGradient, RadialOpacityGradient, RangeValue, Row, SafeArea, ScrollView, Semantics, Shortcut, Simulated, SolidBrush, Spacer, Spinner, Stack, StyleDiff, TableSpans, Text, TextEntry, TextRun, Theme, TileLength, Vector, VectorDrawing, VectorGradient, VectorPaint, VectorShape, VectorStop, VisualNode } from './vocabulary';
import type { WebFrame } from './web-frame-node';
import type { DragItem, DropZone } from './zone-nodes';

type Callable = (...args: never[]) => unknown;

/** Whether a member may hold nothing. One whose type is `unknown` says nothing of it, and is taken. */
type MayBeNothing<V> = unknown extends V ? false : undefined extends V ? true : null extends V ? true : false;

/** Members C# reads as values and never finds null: a method in their place hands the page the function itself, and
 * an optional member reads as undefined, where C# finds the type's default. */
type Reads<T, K extends { [M in keyof T]-?: MayBeNothing<T[M]> extends true ? never : Extract<T[M], Callable> extends never ? M : never }[keyof T]> = T[K];

/** Members C# reads as values that may be null, and a page asks for one with `is null`, which finds undefined too. */
type MayRead<T, K extends { [M in keyof T]-?: Extract<T[M], Callable> extends never ? M : never }[keyof T]> = T[K];

/** Members C# calls: a value in their place is no function. */
type Calls<T, K extends { [M in keyof T]-?: T[M] extends Callable ? M : never }[keyof T]> = T[K];

/** Members that hold a delegate, a value that is a function on both sides, and never null in C#. */
type Holds<T, K extends { [M in keyof T]-?: MayBeNothing<T[M]> extends true ? never : M }[keyof T]> = T[K];

/** Members that hold a delegate or null. */
type MayHold<T, K extends keyof T> = T[K];

export type AdaptiveNodeMembers = [
    Reads<AdaptiveNode, 'compact' | 'expandedFrom' | 'gridSpan' | 'mediumFrom' | 'nodeKind'>,
    MayRead<AdaptiveNode, 'alignSelf' | 'bookmark' | 'expanded' | 'globalKey' | 'key' | 'medium'>,
    Calls<AdaptiveNode, 'resolveIndex' | 'resolveWidth'>,
];

export type AdjustableMembers = [
    Reads<Adjustable, 'axis' | 'child' | 'gridSpan' | 'label' | 'nodeKind' | 'role'>,
    MayRead<Adjustable, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'spoken' | 'value' | 'valueText'>,
    Holds<Adjustable, 'onAdjust'>,
];

export type AnchoredMembers = [
    Reads<Anchored, 'activeIndex' | 'anchor' | 'describesAnchor' | 'gap' | 'gridSpan' | 'matchAnchorWidth' | 'nodeKind' | 'open' | 'openOnHover' | 'panel' | 'panelRole' | 'placement'>,
    MayRead<Anchored, 'alignSelf' | 'at' | 'bookmark' | 'globalKey' | 'key' | 'motion' | 'scrimStyle'>,
    MayHold<Anchored, 'onDismiss'>,
];

export type AnimatedBuilderMembers = [
    Reads<AnimatedBuilder, 'arrivalValue' | 'gridSpan' | 'motion' | 'nodeKind' | 'repeat' | 'value'>,
    MayRead<AnimatedBuilder, 'alignSelf' | 'bookmark' | 'from' | 'globalKey' | 'key'>,
    MayHold<AnimatedBuilder, 'onEnd'>,
    Holds<AnimatedBuilder, 'builder'>,
    Calls<AnimatedBuilder, 'start' | 'update'>,
];

export type AppLifecycleRelayMembers = [
    Reads<AppLifecycleRelay, 'current'>,
    Calls<AppLifecycleRelay, 'report' | 'subscribe'>,
    Calls<typeof AppLifecycleRelay, 'stepsBetween'>,
];

export type AppThemeExtensionsMembers = [
    Calls<typeof AppThemeExtensions, 'value' | 'with'>,
];

export type ArtworkPatternMembers = [
    Reads<ArtworkPattern, 'anchor' | 'area' | 'attachment' | 'brushKind' | 'clipTo' | 'colors' | 'height' | 'horizontalRepeat' | 'offset' | 'verticalRepeat' | 'width'>,
    MayRead<ArtworkPattern, 'fit'>,
    Calls<ArtworkPattern, 'withColors' | 'withOpacity'>,
    Calls<typeof ArtworkPattern, 'layered' | 'linear' | 'radial' | 'solid'>,
];

export type BadgeThemeMembers = [
    MayRead<BadgeTheme, 'actionSpacing' | 'actionsGap' | 'avatarFill' | 'avatarGlyphColor' | 'avatarGlyphSize' | 'avatarLabelSize' | 'avatarLabelWeight' | 'avatarSize' | 'bodyGap' | 'countHeight' | 'countLabelLineHeight' | 'countLabelSize' | 'countLabelWeight' | 'countPaddingX' | 'dotSize' | 'emptyBodyColor' | 'emptyPaddingX' | 'emptyPaddingY' | 'emptyTitleColor' | 'emptyTitleLineHeight' | 'emptyTitleSize' | 'emptyTitleWeight' | 'neutralColor' | 'neutralFill' | 'offlineColor' | 'ringColor' | 'ringWidth' | 'wellFill' | 'wellGap' | 'wellIconColor' | 'wellIconSize' | 'wellSize'>,
    Calls<typeof BadgeTheme, 'merge'>,
];

export type BorderMembers = [
    Reads<Border, 'align' | 'bottom' | 'cutout' | 'end' | 'isNone' | 'isUniform' | 'overlay' | 'room' | 'start' | 'top'>,
    Calls<Border, 'withColor'>,
    Calls<typeof Border, 'only'>,
];

export type BorderCutoutMembers = [
    Reads<BorderCutout, 'child' | 'gridSpan' | 'nodeKind' | 'padding'>,
    MayRead<BorderCutout, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type BorderSideMembers = [
    Reads<BorderSide, 'color' | 'isNone' | 'line' | 'width'>,
];

export type BoxMembers = [
    Reads<Box, 'gridSpan' | 'nodeKind' | 'style'>,
    MayRead<Box, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'key'>,
];

export type BoxConstraintsMembers = [
    Reads<BoxConstraints, 'biggest' | 'hasBoundedHeight' | 'hasBoundedWidth' | 'isTight' | 'maxHeight' | 'maxWidth' | 'minHeight' | 'minWidth' | 'smallest'>,
    Calls<BoxConstraints, 'constrain' | 'deflate' | 'enforce' | 'loosen'>,
    Reads<typeof BoxConstraints, 'unbounded'>,
    Calls<typeof BoxConstraints, 'loose' | 'tight'>,
];

export type BoxStyleMembers = [
    Reads<BoxStyle, 'aspectRatio' | 'backdropBlur' | 'blur' | 'border' | 'clip' | 'cornerRadius' | 'cursor' | 'elevation' | 'height' | 'maxHeight' | 'maxWidth' | 'minHeight' | 'minWidth' | 'padding' | 'statesCutout' | 'width'>,
    MayRead<BoxStyle, 'background' | 'collapsed' | 'content' | 'focus' | 'foreground' | 'hover' | 'opacity' | 'populated' | 'pressed' | 'scrolled' | 'shadows' | 'transform' | 'transition'>,
    Calls<BoxStyle, 'requireCollapsedBorder'>,
];

export type BrushMembers = [
    Reads<Brush, 'area' | 'brushKind' | 'clipTo' | 'colors'>,
    Calls<Brush, 'withColors' | 'withOpacity'>,
    Calls<typeof Brush, 'layered' | 'linear' | 'radial' | 'solid'>,
];

export type ButtonThemeMembers = [
    MayRead<ButtonTheme, 'container' | 'controls' | 'icon' | 'minWidth'>,
    Reads<typeof ButtonTheme, 'default'>,
    Calls<typeof ButtonTheme, 'merge'>,
];

export type CalendarNamesMembers = [
    Reads<typeof CalendarNames, 'dayNamesLong' | 'dayNamesShort' | 'firstDayOfWeek' | 'monthNames' | 'monthNamesShort' | 'shortDatePattern'>,
];

export type CalendarThemeMembers = [
    MayRead<CalendarTheme, 'cellSize' | 'dayColor' | 'dayHoverFill' | 'dayRole' | 'gap' | 'headerGap' | 'openerColor' | 'openerIconSize' | 'panelBorderColor' | 'panelBorderWidth' | 'panelElevation' | 'panelFill' | 'panelPadding' | 'panelRadius' | 'titleColor' | 'titleRole' | 'todayRingWidth' | 'weekdayColor' | 'weekdayHeight' | 'weekdayRole'>,
    Calls<typeof CalendarTheme, 'merge'>,
];

export type CameraPreviewMembers = [
    Reads<CameraPreview, 'cornerRadius' | 'gridSpan' | 'height' | 'label' | 'nodeKind' | 'width'>,
    MayRead<CameraPreview, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'session'>,
];

export type CanvasMembers = [
    Reads<Canvas, 'gridSpan' | 'height' | 'nodeKind' | 'width'>,
    MayRead<Canvas, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'label'>,
    MayHold<Canvas, 'onPointerCancel' | 'onPointerDown' | 'onPointerLeave' | 'onPointerMove' | 'onPointerUp'>,
    Holds<Canvas, 'draw'>,
];

export type CanvasPointerMembers = [
    Reads<CanvasPointer, 'modifiers' | 'pressed' | 'x' | 'y'>,
    Calls<CanvasPointer, 'angleFrom' | 'distanceFrom'>,
];

export type CardThemeMembers = [
    MayRead<CardTheme, 'borderWidth' | 'elevatedBorderColor' | 'elevation' | 'filledColor' | 'shape'>,
    Calls<typeof CardTheme, 'merge'>,
];

export type CheckboxPartsMembers = [
    MayRead<CheckboxParts, 'box' | 'label' | 'mark' | 'stateLayer'>,
    Calls<typeof CheckboxParts, 'merge'>,
];

export type CheckboxThemeMembers = [
    MayRead<CheckboxTheme, 'compact' | 'error' | 'gap' | 'mixed' | 'rest' | 'selected' | 'selectedError'>,
    Calls<typeof CheckboxTheme, 'merge'>,
];

export type ChipStylesMembers = [
    MayRead<ChipStyles, 'all' | 'filter' | 'input' | 'tag'>,
    Calls<ChipStyles, 'of'>,
    Calls<typeof ChipStyles, 'every' | 'merge'>,
];

export type ChipThemeMembers = [
    MayRead<ChipTheme, 'compactContainer' | 'container' | 'gap' | 'icon' | 'remove' | 'selected' | 'selectedIcon' | 'withLeading' | 'withRemove'>,
    Reads<typeof ChipTheme, 'default'>,
    Calls<typeof ChipTheme, 'merge'>,
];

export type CodeSurfaceMembers = [
    Reads<CodeSurface, 'child' | 'gridSpan' | 'highlightedOption' | 'invalid' | 'model' | 'nodeKind' | 'notes' | 'optionsOrigin'>,
    MayRead<CodeSurface, 'alignSelf' | 'bookmark' | 'caretColor' | 'description' | 'globalKey' | 'key' | 'label' | 'options'>,
    MayHold<CodeSurface, 'onChanged' | 'onRoomChanged'>,
];

export type ColorMembers = [
    Reads<typeof Color, 'black' | 'transparent' | 'white'>,
    Calls<typeof Color, 'fromRgb' | 'fromRgba'>,
];

export type ColorRoleExtensionsMembers = [
    Calls<typeof ColorRoleExtensions, 'midpointWith' | 'over' | 'resolve' | 'withOpacity'>,
];

export type ColorTokenMembers = [
    Reads<ColorToken, 'dark' | 'differsAtMedium' | 'differsAtMore' | 'light' | 'mediumDark' | 'mediumLight' | 'moreDark' | 'moreLight'>,
    Calls<ColorToken, 'midpointWith' | 'over' | 'resolve' | 'withMedium' | 'withMore' | 'withOpacity'>,
];

export type ColumnMembers = [
    Reads<Column, 'children' | 'cornerRadius' | 'cross' | 'gap' | 'gridSpan' | 'height' | 'main' | 'nodeKind' | 'padding' | 'width' | 'wrap'>,
    MayRead<Column, 'alignSelf' | 'background' | 'bookmark' | 'globalKey' | 'key' | 'runGap'>,
    Calls<Column, 'add' | 'getEnumerator'>,
];

export type ComponentContextMembers = [
    Reads<ComponentContext, 'appMode' | 'density' | 'inFlow' | 'reducedMotion' | 'route' | 'textDirection' | 'theme' | 'typeScale'>,
    Calls<ComponentContext, 'dependOn' | 'find' | 'getService' | 'measureText' | 'monoAdvance'>,
];

export type ContentStyleMembers = [
    MayRead<ContentStyle, 'align' | 'caret' | 'iconSize' | 'maxLines' | 'role' | 'type'>,
    Calls<typeof ContentStyle, 'merge'>,
];

export type ContextRequestMembers = [
    MayRead<ContextRequest, 'at'>,
];

export type ContextTargetMembers = [
    Reads<ContextTarget, 'child' | 'enabled' | 'gridSpan' | 'nodeKind'>,
    MayRead<ContextTarget, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    Holds<ContextTarget, 'onRequested'>,
];

export type ControlMembers = [
    Reads<Control, 'child' | 'disabled' | 'gridSpan' | 'nodeKind'>,
    MayRead<Control, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'populated'>,
];

export type ControlsThemeMembers = [
    MayRead<ControlsTheme, 'compactContainer' | 'container' | 'defaultSize' | 'gap' | 'height' | 'outlineWidth' | 'paddingX' | 'selected'>,
    Calls<typeof ControlsTheme, 'merge'>,
];

export type CornerRadiiMembers = [
    Reads<CornerRadii, 'bottomEnd' | 'bottomStart' | 'isZero' | 'topEnd' | 'topStart'>,
    Calls<CornerRadii, 'deflate'>,
    Reads<typeof CornerRadii, 'zero'>,
];

export type CultureCalendarMembers = [
    Reads<typeof CultureCalendar, 'firstDay' | 'lastDay'>,
    Calls<typeof CultureCalendar, 'addMonths' | 'addYears' | 'dayOf' | 'daysInMonth' | 'firstOfMonth' | 'monthOf' | 'yearOf'>,
];

export type CuratedIconsMembers = [
    Calls<typeof CuratedIcons, 'resolve'>,
];

export type CurveMembers = [
    Reads<typeof Curve, 'accelerate' | 'decelerate' | 'linear' | 'standard'>,
];

export type CustomMultiChildLayoutMembers = [
    Reads<CustomMultiChildLayout, 'children' | 'delegate' | 'gridSpan' | 'nodeKind'>,
    MayRead<CustomMultiChildLayout, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    Calls<CustomMultiChildLayout, 'add'>,
];

export type CustomSingleChildLayoutMembers = [
    Reads<CustomSingleChildLayout, 'child' | 'delegate' | 'gridSpan' | 'laidOutChild' | 'multiChildDelegate' | 'nodeKind'>,
    MayRead<CustomSingleChildLayout, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type DataPaletteMembers = [
    Reads<DataPalette, 'diverging' | 'other' | 'sequential' | 'series' | 'status'>,
    Calls<DataPalette, 'seriesColor'>,
    Reads<typeof DataPalette, 'default'>,
];

export type DensityLadderMembers = [
    MayRead<DensityLadder, 'comfortable' | 'compact'>,
    Calls<DensityLadder, 'of'>,
    Calls<typeof DensityLadder, 'merge'>,
];

export type DescriptionPartMembers = [
    Reads<DescriptionPart, 'child' | 'gridSpan' | 'nodeKind'>,
    MayRead<DescriptionPart, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type DevelopmentNoticesMembers = [
    MayHold<typeof DevelopmentNotices, 'sink'>,
    Calls<typeof DevelopmentNotices, 'say'>,
];

export type DirectionalityMembers = [
    Reads<Directionality, 'child' | 'direction' | 'gridSpan' | 'nodeKind'>,
    MayRead<Directionality, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type DivergingScaleMembers = [
    Reads<DivergingScale, 'midpoint' | 'negative' | 'positive'>,
];

export type DragDismissMembers = [
    Reads<DragDismiss, 'child' | 'gridSpan' | 'nodeKind'>,
    MayRead<DragDismiss, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    MayHold<DragDismiss, 'onDismiss'>,
];

export type DragItemMembers = [
    Reads<DragItem, 'child' | 'enabled' | 'gridSpan' | 'id' | 'name' | 'nodeKind'>,
    MayRead<DragItem, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type DraggableMembers = [
    Reads<Draggable, 'axis' | 'child' | 'follows' | 'gridSpan' | 'max' | 'min' | 'nodeKind' | 'normalized' | 'restOffset'>,
    MayRead<Draggable, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    MayHold<Draggable, 'onMoved' | 'onReleased'>,
];

export type DrawingMembers = [
    Reads<Drawing, 'artwork' | 'aspect' | 'gridSpan' | 'height' | 'nodeKind' | 'width'>,
    MayRead<Drawing, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'label' | 'tint'>,
    Calls<Drawing, 'heightAt'>,
];

export type DrawingPatternMembers = [
    Reads<DrawingPattern, 'anchor' | 'area' | 'artwork' | 'attachment' | 'brushKind' | 'clipTo' | 'colors' | 'height' | 'horizontalRepeat' | 'offset' | 'opacity' | 'verticalRepeat' | 'width'>,
    MayRead<DrawingPattern, 'fit' | 'tint'>,
    Calls<DrawingPattern, 'withColors' | 'withOpacity'>,
    Calls<typeof DrawingPattern, 'layered' | 'linear' | 'radial' | 'solid'>,
];

export type DropTargetMembers = [
    Reads<DropTarget, 'child' | 'enabled' | 'gridSpan' | 'nodeKind'>,
    MayRead<DropTarget, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    MayHold<DropTarget, 'onDragOverChanged'>,
    Holds<DropTarget, 'onDropped'>,
];

export type DropZoneMembers = [
    Reads<DropZone, 'child' | 'enabled' | 'gridSpan' | 'group' | 'id' | 'label' | 'nodeKind' | 'step'>,
    MayRead<DropZone, 'alignSelf' | 'announcements' | 'bookmark' | 'globalKey' | 'key'>,
    MayHold<DropZone, 'accepts' | 'describes' | 'onHovered'>,
    Holds<DropZone, 'onDropped'>,
];

export type EdgeInsetsMembers = [
    Reads<EdgeInsets, 'bottom' | 'end' | 'horizontal' | 'start' | 'top' | 'vertical'>,
    Reads<typeof EdgeInsets, 'zero'>,
    Calls<typeof EdgeInsets, 'all' | 'symmetric'>,
];

export type ExcludeSemanticsMembers = [
    Reads<ExcludeSemantics, 'child' | 'excluding' | 'gridSpan' | 'nodeKind'>,
    MayRead<ExcludeSemantics, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type FaceNameMembers = [
    Calls<typeof FaceName, 'isWellFormed'>,
];

export type FieldPartsMembers = [
    MayRead<FieldParts, 'container' | 'counter' | 'indicator' | 'input' | 'label' | 'leading' | 'placeholder' | 'prefix' | 'suffix' | 'supporting' | 'trailing'>,
    Calls<typeof FieldParts, 'merge'>,
];

export type FileFilterMembers = [
    Reads<FileFilter, 'extensions' | 'label'>,
];

export type FlexibleMembers = [
    Reads<Flexible, 'animateChanges' | 'basis' | 'child' | 'flex' | 'gridSpan' | 'keepsContent' | 'nodeKind' | 'shrink'>,
    MayRead<Flexible, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type FluidSizeMembers = [
    Reads<FluidSize, 'max' | 'min' | 'percentOfWindow'>,
    Calls<FluidSize, 'at'>,
];

export type FocusMembers = [
    Reads<Focus, 'autofocus' | 'child' | 'gridSpan' | 'nodeKind'>,
    MayRead<Focus, 'alignSelf' | 'bookmark' | 'canRequestFocus' | 'focusNode' | 'globalKey' | 'key' | 'skipTraversal'>,
    MayHold<Focus, 'onFocusChange'>,
];

export type FocusScopeMembers = [
    Reads<FocusScope, 'autofocus' | 'child' | 'gridSpan' | 'nodeKind'>,
    MayRead<FocusScope, 'alignSelf' | 'bookmark' | 'directionalTraversalEdgeBehavior' | 'globalKey' | 'key' | 'node' | 'traversalEdgeBehavior'>,
    MayHold<FocusScope, 'onFocusChange'>,
];

export type FontFamilyMembers = [
    Reads<FontFamily, 'files' | 'name'>,
];

export type FontFileMembers = [
    Reads<FontFile, 'assembly' | 'italic' | 'maxWeight' | 'minWeight' | 'resource'>,
];

export type FrameMessageMembers = [
    Reads<FrameMessage, 'data' | 'kind'>,
];

export type FramePostMembers = [
    Reads<FramePost, 'data' | 'kind' | 'version'>,
];

export type GeoLocationMembers = [
    Reads<GeoLocation, 'accuracyMeters' | 'latitude' | 'longitude'>,
];

export type GradientMembers = [
    Reads<Gradient, 'area' | 'brushKind' | 'clipTo' | 'colors' | 'resolved' | 'stops'>,
    Calls<Gradient, 'withColors' | 'withOpacity'>,
    Calls<typeof Gradient, 'layered' | 'linear' | 'radial' | 'solid'>,
];

export type GradientLineMembers = [
    Reads<GradientLine, 'degrees' | 'direction' | 'end' | 'kind' | 'start'>,
    Calls<typeof GradientLine, 'angle' | 'between'>,
];

export type GradientStopMembers = [
    Reads<GradientStop, 'color'>,
    MayRead<GradientStop, 'offset'>,
];

export type GridMembers = [
    Reads<Grid, 'children' | 'columns' | 'gap' | 'gridSpan' | 'height' | 'nodeKind' | 'padding' | 'width'>,
    MayRead<Grid, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'rowGap'>,
    Calls<Grid, 'add' | 'getEnumerator'>,
];

export type GridPatternMembers = [
    Reads<GridPattern, 'area' | 'attachment' | 'brushKind' | 'cell' | 'clipTo' | 'color' | 'colors' | 'lineWidth'>,
    Calls<GridPattern, 'withColors' | 'withOpacity'>,
    Calls<typeof GridPattern, 'layered' | 'linear' | 'radial' | 'solid'>,
];

export type GridTrackMembers = [
    Reads<GridTrack, 'kind' | 'min' | 'repeats' | 'value'>,
    Reads<typeof GridTrack, 'auto'>,
    Calls<typeof GridTrack, 'autoFill' | 'fixed' | 'flex' | 'repeat'>,
];

export type GroupMembers = [
    Reads<Group, 'child' | 'gridSpan' | 'label' | 'nodeKind'>,
    MayRead<Group, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type HeroMembers = [
    Reads<Hero, 'child' | 'gridSpan' | 'nodeKind' | 'tag'>,
    MayRead<Hero, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'motion' | 'path'>,
    MayHold<Hero, 'placeholder' | 'shuttle'>,
];

export type HeroPictureMembers = [
    Reads<HeroPicture, 'drawing' | 'gridSpan' | 'nodeKind'>,
    MayRead<HeroPicture, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type HoverableMembers = [
    Reads<Hoverable, 'child' | 'gridSpan' | 'nodeKind'>,
    MayRead<Hoverable, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    Holds<Hoverable, 'onChanged'>,
];

export type IconMembers = [
    Reads<Icon, 'glyph' | 'gridSpan' | 'nodeKind'>,
    MayRead<Icon, 'alignSelf' | 'bookmark' | 'color' | 'globalKey' | 'key' | 'label' | 'size'>,
];

export type IconButtonStylesMembers = [
    MayRead<IconButtonStyles, 'all' | 'filled' | 'outline' | 'standard' | 'tonal'>,
    Calls<IconButtonStyles, 'of'>,
    Calls<typeof IconButtonStyles, 'every' | 'merge'>,
];

export type IconButtonThemeMembers = [
    MayRead<IconButtonTheme, 'container' | 'controls' | 'selected' | 'unselected'>,
    Reads<typeof IconButtonTheme, 'default'>,
    Calls<typeof IconButtonTheme, 'merge'>,
];

export type IconGlyphMembers = [
    Reads<IconGlyph, 'evenOdd' | 'matchTextDirection' | 'name' | 'path' | 'strokeWidth' | 'style' | 'viewBox'>,
];

export type ImageMembers = [
    Reads<Image, 'aspect' | 'aspectRatio' | 'cornerRadius' | 'fit' | 'focalPoint' | 'gridSpan' | 'height' | 'label' | 'nodeKind' | 'source' | 'width' | 'zoom'>,
    MayRead<Image, 'alignSelf' | 'bookmark' | 'darkSource' | 'globalKey' | 'key'>,
    Calls<Image, 'heightAt' | 'widthAt'>,
];

export type ImageDataMembers = [
    Reads<ImageData, 'byteCount' | 'bytes' | 'height' | 'mimeType' | 'width'>,
    MayRead<ImageData, 'name'>,
    Calls<ImageData, 'toDataUri'>,
];

export type ImagePatternMembers = [
    Reads<ImagePattern, 'anchor' | 'area' | 'attachment' | 'brushKind' | 'clipTo' | 'colors' | 'height' | 'horizontalRepeat' | 'offset' | 'source' | 'verticalRepeat' | 'width'>,
    MayRead<ImagePattern, 'darkSource' | 'fit'>,
    Calls<ImagePattern, 'withColors' | 'withOpacity'>,
    Calls<typeof ImagePattern, 'layered' | 'linear' | 'radial' | 'solid'>,
];

export type ImageSourceMembers = [
    Reads<ImageSource, 'aspect' | 'height' | 'location' | 'width'>,
];

export type InFlowMembers = [
    Reads<InFlow, 'child' | 'gridSpan' | 'nodeKind'>,
    MayRead<InFlow, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type InViewMembers = [
    Reads<InView, 'child' | 'gridSpan' | 'nodeKind' | 'threshold'>,
    MayRead<InView, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    Holds<InView, 'onChanged'>,
];

export type InheritedComponentMembers = [
    Reads<InheritedComponent, 'child' | 'gridSpan' | 'nodeKind'>,
    MayRead<InheritedComponent, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type InputThemeMembers = [
    MayRead<InputTheme, 'controls' | 'cutoutPadding' | 'error' | 'gap' | 'labelAlwaysRaised' | 'labelGap' | 'labelPlacement' | 'multilinePadding' | 'panelBorderColor' | 'panelElevation' | 'panelRowHeight' | 'picker' | 'readOnly' | 'rest' | 'search' | 'supportingGap' | 'unlabelledPadding' | 'upload'>,
    Reads<typeof InputTheme, 'default'>,
    Calls<typeof InputTheme, 'merge'>,
];

export type KeyChordMembers = [
    Reads<KeyChord, 'key' | 'modifiers'>,
    Reads<typeof KeyChord, 'arrowDown' | 'arrowLeft' | 'arrowRight' | 'arrowUp' | 'enter' | 'escape'>,
    Calls<typeof KeyChord, 'command'>,
];

export type LabelPartMembers = [
    Reads<LabelPart, 'child' | 'gridSpan' | 'namesContainer' | 'nodeKind'>,
    MayRead<LabelPart, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type LayeredBrushMembers = [
    Reads<LayeredBrush, 'area' | 'brushKind' | 'clipTo' | 'colors' | 'layers'>,
    Calls<LayeredBrush, 'withColors' | 'withOpacity'>,
    Calls<typeof LayeredBrush, 'layered' | 'linear' | 'radial' | 'solid'>,
];

export type LayoutBuilderMembers = [
    Reads<LayoutBuilder, 'gridSpan' | 'nodeKind'>,
    MayRead<LayoutBuilder, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    Holds<LayoutBuilder, 'builder'>,
];

export type LayoutIdMembers = [
    Reads<LayoutId, 'child' | 'gridSpan' | 'id' | 'nodeKind'>,
    MayRead<LayoutId, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type LayoutMetricsMembers = [
    MayRead<LayoutMetrics, 'windowWidth'>,
];

export type LinearGradientMembers = [
    Reads<LinearGradient, 'area' | 'brushKind' | 'clipTo' | 'colors' | 'line' | 'resolved' | 'stops'>,
    Calls<LinearGradient, 'withColors' | 'withOpacity'>,
    Calls<typeof LinearGradient, 'layered' | 'linear' | 'radial' | 'solid'>,
];

export type LinearOpacityGradientMembers = [
    Reads<LinearOpacityGradient, 'angle' | 'gradientKind' | 'resolved' | 'stops'>,
];

export type LinkMembers = [
    Reads<Link, 'child' | 'current' | 'destination' | 'gridSpan' | 'keepsPosition' | 'nodeKind' | 'opensBeside'>,
    MayRead<Link, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'label'>,
];

export type ListThemeMembers = [
    MayRead<ListTheme, 'chevronColor' | 'chevronSize' | 'dividerColor' | 'dividerInset' | 'dividerThickness' | 'headerGap' | 'headerHeight' | 'itemGap' | 'itemHeight' | 'itemPaddingX' | 'itemPaddingY' | 'quietFill' | 'sectionPaddingBottom' | 'sectionPaddingX' | 'subtitleColor' | 'swipeActionGap' | 'swipeActionWidth' | 'swipeIconSize' | 'swipeSurface' | 'textGap' | 'threeLineItemHeight' | 'titleColor' | 'titleLineHeight' | 'titleSize' | 'titleWeight' | 'treeDropColor' | 'treeGap' | 'treeIconColor' | 'treeIndent' | 'treePaddingX' | 'treeRowHeight' | 'treeRowShape' | 'twoLineItemHeight'>,
    Calls<typeof ListTheme, 'merge'>,
];

export type ListenerMembers = [
    Reads<Listener, 'behavior' | 'child' | 'gridSpan' | 'hearsPanZoom' | 'holdsPointer' | 'nodeKind'>,
    MayRead<Listener, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    MayHold<Listener, 'onPointerCancel' | 'onPointerDown' | 'onPointerHover' | 'onPointerMove' | 'onPointerPanZoomEnd' | 'onPointerPanZoomStart' | 'onPointerPanZoomUpdate' | 'onPointerScroll' | 'onPointerUp'>,
];

export type LiveRegionMembers = [
    Reads<LiveRegion, 'child' | 'gridSpan' | 'label' | 'nodeKind' | 'urgency'>,
    MayRead<LiveRegion, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type LoopMotionMembers = [
    Reads<LoopMotion, 'child' | 'durationMs' | 'effect' | 'from' | 'gridSpan' | 'hideAtRest' | 'nodeKind' | 'phase' | 'repeat' | 'to'>,
    MayRead<LoopMotion, 'alignSelf' | 'bookmark' | 'curve' | 'globalKey' | 'key'>,
];

export type MarkdownThemeMembers = [
    MayRead<MarkdownTheme, 'blockGap' | 'body' | 'bodyColor' | 'codeInverse' | 'codeLineNumbers' | 'heading1' | 'heading2' | 'heading3' | 'heading4' | 'headingColor' | 'headingSpace' | 'inlineCodeColor' | 'inlineCodeMaxSize' | 'listGap' | 'listIndent' | 'markerColor' | 'markerGap' | 'quoteIndent' | 'quotePaddingY' | 'quoteRuleColor' | 'quoteRuleWidth' | 'subheadingSpace' | 'tableBorderColor' | 'tableBorderWidth' | 'tableCellPaddingX' | 'tableCellPaddingY' | 'tableHeaderFill' | 'tableHeaderPaddingY' | 'tableRadius'>,
    Calls<typeof MarkdownTheme, 'merge'>,
];

export type MeasuredMembers = [
    Reads<Measured, 'child' | 'gridSpan' | 'nodeKind'>,
    MayRead<Measured, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    Holds<Measured, 'onChanged'>,
];

export type MenuThemeMembers = [
    MayRead<MenuTheme, 'itemGap' | 'itemPadding' | 'menuMinWidth' | 'menuPadding' | 'panelBorderWidth' | 'panelElevation' | 'panelShape' | 'popoverPadding' | 'tooltipFill' | 'tooltipPadding' | 'tooltipShape' | 'tooltipText'>,
    Calls<typeof MenuTheme, 'merge'>,
];

export type MergeSemanticsMembers = [
    Reads<MergeSemantics, 'child' | 'gridSpan' | 'nodeKind'>,
    MayRead<MergeSemantics, 'alignSelf' | 'bookmark' | 'globalKey' | 'headingLevel' | 'key'>,
];

export type ModalThemeMembers = [
    MayRead<ModalTheme, 'bottomSheetElevation' | 'bottomSheetGap' | 'bottomSheetPadding' | 'bottomSheetShape' | 'dialogActionGap' | 'dialogElevation' | 'dialogGap' | 'dialogGutter' | 'dialogMaxWidth' | 'dialogPadding' | 'dialogShape' | 'dialogTextGap' | 'drawerElevation' | 'drawerPadding' | 'handleColor' | 'handleHeight' | 'handleWidth'>,
    Calls<typeof ModalTheme, 'merge'>,
];

export type MotionMembers = [
    Reads<typeof Motion, 'enter' | 'exit' | 'flight' | 'press' | 'state'>,
    Calls<typeof Motion, 'exitFor'>,
];

export type MotionReadingMembers = [
    Reads<MotionReading, 'acceleration' | 'gravity' | 'rotationRate'>,
];

export type MotionRolesMembers = [
    Reads<MotionRoles, 'flight'>,
    Reads<typeof MotionRoles, 'default'>,
];

export type MotionSpecMembers = [
    Reads<MotionSpec, 'curve' | 'durationMs'>,
];

export type MotionVectorMembers = [
    Reads<MotionVector, 'x' | 'y' | 'z'>,
];

export type MultiChildLayoutDelegateMembers = [
    Calls<MultiChildLayoutDelegate, 'getSize' | 'layout' | 'layoutWith' | 'performLayout' | 'shouldRelayout'>,
];

export type NavigableMembers = [
    Reads<Navigable, 'gridSpan' | 'hasHeaderRow' | 'label' | 'nodeKind' | 'role' | 'rows'>,
    MayRead<Navigable, 'activeCell' | 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    MayHold<Navigable, 'onTextSearch'>,
    Holds<Navigable, 'onMove'>,
];

export type NavigationThemeMembers = [
    MayRead<NavigationTheme, 'appBarHeight' | 'appBarPaddingX' | 'background' | 'barHeight' | 'barIconSize' | 'barLabelLineHeight' | 'barLabelSize' | 'barLabelTracking' | 'barLabelWeight' | 'barPillHeight' | 'barPillWidth' | 'crumbColor' | 'crumbGap' | 'currentCrumbColor' | 'currentDotWidth' | 'dotColor' | 'dotGap' | 'dotRadius' | 'dotSize' | 'ellipsisColor' | 'inactiveColor' | 'indicatorInset' | 'indicatorRadius' | 'indicatorThickness' | 'pageCellSize' | 'pageColor' | 'pageGap' | 'pageRadius' | 'paginationGap' | 'pillLabelGap' | 'pillPressOpacity' | 'pillRadius' | 'quietFill' | 'railBorderColor' | 'railBorderWidth' | 'railGap' | 'railIconSize' | 'railItemHeight' | 'railPaddingY' | 'railPillHeight' | 'railPillWidth' | 'railSelectedLabelLineHeight' | 'railSelectedLabelSize' | 'railSelectedLabelWeight' | 'railWidth' | 'scrolledElevation' | 'separatorColor' | 'separatorSize' | 'tabHeight' | 'tabLabelLineHeight' | 'tabLabelSize' | 'tabLabelTracking' | 'tabLabelWeight' | 'tabSelectedLabelWeight' | 'titleColor' | 'titleGap' | 'titleInset' | 'titleLineHeight' | 'titleSize' | 'titleWeight'>,
    Calls<typeof NavigationTheme, 'merge'>,
];

export type NavigatorMembers = [
    Calls<typeof Navigator, 'of'>,
];

export type NetworkStateMembers = [
    Reads<NetworkState, 'kind' | 'online'>,
    Reads<typeof NetworkState, 'offline'>,
];

export type NoticeThemeMembers = [
    MayRead<NoticeTheme, 'bannerBodyWeight' | 'bannerGap' | 'bannerIconGap' | 'bannerLineHeight' | 'bannerPadding' | 'bannerShape' | 'bannerTextSize' | 'bannerTitleWeight' | 'consentBorderWidth' | 'consentElevation' | 'consentPadding' | 'consentShape' | 'toastDot' | 'toastElevation' | 'toastFill' | 'toastGap' | 'toastMargin' | 'toastMaxWidth' | 'toastPadding' | 'toastShape' | 'toastText'>,
    Calls<typeof NoticeTheme, 'merge'>,
];

export type OpacityGradientMembers = [
    Reads<OpacityGradient, 'gradientKind' | 'resolved' | 'stops'>,
];

export type OpacityMaskMembers = [
    Reads<OpacityMask, 'child' | 'gradient' | 'gridSpan' | 'nodeKind'>,
    MayRead<OpacityMask, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type OpacityStopMembers = [
    Reads<OpacityStop, 'offset' | 'opacity'>,
];

export type OverlayMembers = [
    Reads<Overlay, 'alert' | 'child' | 'gridSpan' | 'modal' | 'nodeKind' | 'open'>,
    MayRead<Overlay, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'label' | 'motion'>,
];

export type PartDiffMembers = [
    MayRead<PartDiff, 'background' | 'border' | 'cornerRadius' | 'elevation' | 'foreground' | 'height' | 'opacity' | 'role' | 'shadows' | 'shape' | 'transition' | 'type' | 'width'>,
    Calls<PartDiff, 'resolve'>,
    Calls<typeof PartDiff, 'merge'>,
];

export type PartStyleMembers = [
    MayRead<PartStyle, 'background' | 'border' | 'caret' | 'cornerRadius' | 'disabled' | 'elevation' | 'focus' | 'foreground' | 'height' | 'hover' | 'iconSize' | 'opacity' | 'padding' | 'populated' | 'pressed' | 'role' | 'shadows' | 'shape' | 'transition' | 'type' | 'width'>,
    Calls<PartStyle, 'applyTo' | 'statesNothing' | 'withOutlineWidth'>,
    Calls<typeof PartStyle, 'merge'>,
];

export type PasskeyResultMembers = [
    Reads<PasskeyResult, 'outcome'>,
    MayRead<PasskeyResult, 'credential'>,
];

export type PatternMembers = [
    Reads<Pattern, 'area' | 'attachment' | 'brushKind' | 'clipTo' | 'colors'>,
    Calls<Pattern, 'withColors' | 'withOpacity'>,
    Calls<typeof Pattern, 'layered' | 'linear' | 'radial' | 'solid'>,
];

export type PhotonThemeMembers = [
    Reads<PhotonTheme, 'background' | 'border' | 'borderStrong' | 'disabledOpacity' | 'focusRing' | 'linkColor' | 'motionRoles' | 'scrim' | 'spacing' | 'surface' | 'surfaceHighlight' | 'surfaceSubtle' | 'textInverse' | 'textMuted' | 'textPrimary' | 'textSecondary'>,
    MayRead<PhotonTheme, 'badge' | 'button' | 'calendar' | 'card' | 'chip' | 'controls' | 'iconButton' | 'input' | 'list' | 'markdown' | 'menu' | 'modal' | 'navigation' | 'notice' | 'progress' | 'segmented' | 'selectionControls' | 'table'>,
    Calls<PhotonTheme, 'code' | 'colors' | 'elevation' | 'shape' | 'type'>,
    Reads<typeof PhotonTheme, 'instance'>,
];

export type PickedFileMembers = [
    Reads<PickedFile, 'mimeType' | 'name' | 'size'>,
    Calls<PickedFile, 'readAllBytesAsync' | 'readAllTextAsync'>,
];

export type PinnedMembers = [
    Reads<Pinned, 'child' | 'collapseExtent' | 'float' | 'gridSpan' | 'nodeKind' | 'offset'>,
    MayRead<Pinned, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'scrolledStyle' | 'transition'>,
];

export type PointMembers = [
    Reads<Point, 'x' | 'y'>,
    Calls<Point, 'dot' | 'length'>,
    Reads<typeof Point, 'zero'>,
];

export type PointerEventMembers = [
    Reads<PointerEvent, 'buttons' | 'delta' | 'kind' | 'modifiers' | 'panZoom' | 'phase' | 'pointer' | 'position' | 'scrollDelta' | 'stylus' | 'timeMs'>,
];

export type PositionedMembers = [
    Reads<Positioned, 'anchorsBottom' | 'anchorsEnd' | 'anchorsStart' | 'anchorsTop' | 'child' | 'gridSpan' | 'layer' | 'nodeKind' | 'shiftX' | 'shiftY'>,
    MayRead<Positioned, 'alignSelf' | 'bookmark' | 'bottom' | 'bottomFraction' | 'end' | 'endFraction' | 'globalKey' | 'key' | 'start' | 'startFraction' | 'top' | 'topFraction'>,
];

export type PresenceMembers = [
    Reads<Presence, 'child' | 'enter' | 'gridSpan' | 'nodeKind'>,
    MayRead<Presence, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type PressableMembers = [
    Reads<Pressable, 'canRequestFocus' | 'child' | 'disabled' | 'gridSpan' | 'mixed' | 'nodeKind' | 'role'>,
    MayRead<Pressable, 'alignSelf' | 'bookmark' | 'expanded' | 'globalKey' | 'key' | 'label' | 'selected' | 'treePlace'>,
    MayHold<Pressable, 'onPressed'>,
];

export type ProgressMembers = [
    Reads<Progress, 'child' | 'gridSpan' | 'label' | 'nodeKind'>,
    MayRead<Progress, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'spoken' | 'value' | 'valueText'>,
];

export type ProgressPartsMembers = [
    MayRead<ProgressParts, 'indicator' | 'stop' | 'track'>,
    Calls<typeof ProgressParts, 'merge'>,
];

export type ProgressSizesMembers = [
    MayRead<ProgressSizes, 'defaultSize' | 'large' | 'medium' | 'small' | 'xLarge' | 'xSmall'>,
    Calls<ProgressSizes, 'of'>,
    Calls<typeof ProgressSizes, 'merge'>,
];

export type ProgressThemeMembers = [
    MayRead<ProgressTheme, 'barSizes' | 'indicator' | 'refreshSpinner' | 'refreshSurface' | 'refreshThreshold' | 'shimmer' | 'skeleton' | 'skeletonCircle' | 'skeletonGlint' | 'skeletonLine' | 'stop' | 'sweep' | 'track' | 'trackExtent' | 'trackGap'>,
    Reads<typeof ProgressTheme, 'default'>,
    Calls<typeof ProgressTheme, 'merge'>,
];

export type RadialExtentMembers = [
    Reads<RadialExtent, 'kind' | 'x' | 'y'>,
    Reads<typeof RadialExtent, 'closestCorner' | 'closestCornerCircle' | 'closestSide' | 'closestSideCircle' | 'farthestCorner' | 'farthestCornerCircle' | 'farthestSide' | 'farthestSideCircle'>,
    Calls<typeof RadialExtent, 'dp' | 'fraction'>,
];

export type RadialGradientMembers = [
    Reads<RadialGradient, 'area' | 'brushKind' | 'center' | 'clipTo' | 'colors' | 'extent' | 'resolved' | 'stops'>,
    Calls<RadialGradient, 'withColors' | 'withOpacity'>,
    Calls<typeof RadialGradient, 'layered' | 'linear' | 'radial' | 'solid'>,
];

export type RadialOpacityGradientMembers = [
    Reads<RadialOpacityGradient, 'center' | 'extent' | 'gradientKind' | 'resolved' | 'stops'>,
];

export type RadioPartsMembers = [
    MayRead<RadioParts, 'dot' | 'label' | 'ring' | 'stateLayer' | 'title'>,
    Calls<typeof RadioParts, 'merge'>,
];

export type RadioThemeMembers = [
    MayRead<RadioTheme, 'compact' | 'gap' | 'optionGap' | 'rest' | 'rowHeight' | 'selected'>,
    Calls<typeof RadioTheme, 'merge'>,
];

export type RangeValueMembers = [
    Reads<RangeValue, 'max' | 'min' | 'now' | 'number'>,
];

export type RawGestureDetectorMembers = [
    Reads<RawGestureDetector, 'behavior' | 'child' | 'gestures' | 'gridSpan' | 'nodeKind'>,
    MayRead<RawGestureDetector, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type RectMembers = [
    Reads<Rect, 'bottom' | 'center' | 'height' | 'isEmpty' | 'left' | 'right' | 'size' | 'top' | 'width' | 'x' | 'y'>,
    Calls<Rect, 'contains' | 'inflate' | 'intersect'>,
    Calls<typeof Rect, 'fromLTRB' | 'lerp'>,
];

export type ReferenceTonesMembers = [
    Calls<typeof ReferenceTones, 'derive'>,
];

export type ResolvedInsetsMembers = [
    Reads<ResolvedInsets, 'bottom' | 'end' | 'horizontal' | 'start' | 'top' | 'vertical'>,
];

export type RouteValuesMembers = [
    Reads<RouteValues, 'path'>,
    Calls<RouteValues, 'param' | 'query'>,
    Reads<typeof RouteValues, 'empty'>,
];

export type RowMembers = [
    Reads<Row, 'children' | 'cornerRadius' | 'cross' | 'gap' | 'gridSpan' | 'height' | 'main' | 'nodeKind' | 'padding' | 'width' | 'wrap'>,
    MayRead<Row, 'alignSelf' | 'background' | 'bookmark' | 'globalKey' | 'key' | 'runGap'>,
    Calls<Row, 'add' | 'getEnumerator'>,
];

export type SafeAreaMembers = [
    Reads<SafeArea, 'child' | 'edges' | 'extra' | 'gridSpan' | 'nodeKind'>,
    MayRead<SafeArea, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type ScrollRequestMembers = [
    Reads<ScrollRequest, 'offset' | 'version'>,
];

export type ScrollViewMembers = [
    Reads<ScrollView, 'axis' | 'child' | 'fillViewport' | 'gridSpan' | 'height' | 'nodeKind' | 'offset' | 'width'>,
    MayRead<ScrollView, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'offsetCorrection' | 'request'>,
    MayHold<ScrollView, 'onScrolled' | 'onViewportChanged'>,
];

export type SegmentedThemeMembers = [
    MayRead<SegmentedTheme, 'controls' | 'first' | 'gap' | 'last' | 'only' | 'overflow' | 'runGap' | 'segment' | 'selected' | 'selectedGlyph' | 'selectedMark' | 'stepper' | 'track'>,
    Reads<typeof SegmentedTheme, 'default'>,
    Calls<typeof SegmentedTheme, 'merge'>,
];

export type SelectionControlsThemeMembers = [
    MayRead<SelectionControlsTheme, 'checkbox' | 'radio' | 'slider' | 'switch'>,
    Reads<typeof SelectionControlsTheme, 'default'>,
    Calls<typeof SelectionControlsTheme, 'merge'>,
];

export type SemanticsMembers = [
    Reads<Semantics, 'child' | 'gridSpan' | 'label' | 'nodeKind'>,
    MayRead<Semantics, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type ServerConnectionMembers = [
    Reads<ServerConnection, 'state'>,
    MayRead<ServerConnection, 'lastEventId'>,
    Reads<typeof ServerConnection, 'disconnected'>,
];

export type ServerTopicMembers = [
    Reads<ServerTopic, 'name'>,
];

export type ServerTopicRefusalMembers = [
    Reads<ServerTopicRefusal, 'reason' | 'topic'>,
];

export type ShadowSpecMembers = [
    Reads<ShadowSpec, 'blur' | 'color' | 'inner' | 'isNone' | 'offsetX' | 'offsetY' | 'spread'>,
];

export type SheetSurfaceMembers = [
    Reads<SheetSurface, 'announcement' | 'child' | 'gridSpan' | 'highlightedOption' | 'model' | 'nodeKind' | 'notes' | 'optionsOrigin'>,
    MayRead<SheetSurface, 'alignSelf' | 'bookmark' | 'caretColor' | 'globalKey' | 'key' | 'label' | 'options'>,
    MayHold<SheetSurface, 'onChanged' | 'onRoomChanged'>,
];

export type SheetThemeMembers = [
    MayRead<SheetTheme, 'activeOutline' | 'cellBackground' | 'cellText' | 'dimmedOutline' | 'dimmedRangeFill' | 'entrySelection' | 'fillHandle' | 'fillPreview' | 'gridline' | 'headerBackground' | 'headerSelectedBackground' | 'headerSelectedText' | 'headerText' | 'headerWholeBackground' | 'headerWholeText' | 'rangeFill' | 'rangeOutline' | 'references'>,
    Calls<typeof SheetTheme, 'referencesOf'>,
];

export type ShortcutMembers = [
    Reads<Shortcut, 'child' | 'chord' | 'enabled' | 'focusScoped' | 'gridSpan' | 'nodeKind'>,
    MayRead<Shortcut, 'alignSelf' | 'bookmark' | 'convention' | 'globalKey' | 'key'>,
    Holds<Shortcut, 'onPressed'>,
];

export type SimulatedMembers = [
    Reads<Simulated, 'child' | 'gridSpan' | 'nodeKind' | 'state'>,
    MayRead<Simulated, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type SingleChildLayoutDelegateMembers = [
    Calls<SingleChildLayoutDelegate, 'getConstraintsForChild' | 'getPositionForChild' | 'getSize' | 'shouldRelayout'>,
];

export type SizeMembers = [
    Reads<Size, 'height' | 'width'>,
    Reads<typeof Size, 'zero'>,
];

export type SizeLadderMembers = [
    MayRead<SizeLadder, 'large' | 'medium' | 'small' | 'xLarge' | 'xSmall'>,
    Calls<SizeLadder, 'of'>,
    Calls<typeof SizeLadder, 'merge'>,
];

export type SizeStylesMembers = [
    MayRead<SizeStyles, 'all' | 'large' | 'medium' | 'small' | 'xLarge' | 'xSmall'>,
    Calls<SizeStyles, 'of'>,
    Calls<typeof SizeStyles, 'lookOf' | 'merge'>,
];

export type SizeValueMembers = [
    Reads<SizeValue, 'kind' | 'value'>,
    Reads<typeof SizeValue, 'fill' | 'hug'>,
    Calls<typeof SizeValue, 'fixed' | 'windowMinus'>,
];

export type SizingMembers = [
    Calls<typeof Sizing, 'avatar' | 'avatarInitials' | 'gap' | 'height' | 'hitTarget' | 'icon' | 'labelSize' | 'paddingX' | 'radioDot' | 'radius' | 'selectionBox' | 'switchHeight' | 'switchThumb' | 'switchTravel' | 'switchWidth'>,
];

export type SliderThemeMembers = [
    MayRead<SliderTheme, 'activeTrack' | 'container' | 'handle' | 'handleGap' | 'inactiveTrack' | 'minWidth' | 'stop'>,
    Calls<typeof SliderTheme, 'merge'>,
];

export type SolidBrushMembers = [
    Reads<SolidBrush, 'area' | 'brushKind' | 'clipTo' | 'color' | 'colors'>,
    Calls<SolidBrush, 'withColors' | 'withOpacity'>,
    Calls<typeof SolidBrush, 'layered' | 'linear' | 'radial' | 'solid'>,
];

export type SortAnnouncementsMembers = [
    Reads<SortAnnouncements, 'dropped' | 'droppedInto' | 'instructions' | 'moved' | 'movedInto' | 'pickedUp' | 'putBack' | 'refused'>,
];

export type SortDropMembers = [
    Reads<SortDrop, 'from' | 'index' | 'to'>,
    MayRead<SortDrop, 'depth' | 'into'>,
];

export type SortableMembers = [
    Reads<Sortable, 'axis' | 'child' | 'enabled' | 'gridSpan' | 'group' | 'id' | 'indent' | 'label' | 'nests' | 'nodeKind'>,
    MayRead<Sortable, 'alignSelf' | 'announcements' | 'bookmark' | 'globalKey' | 'key' | 'style'>,
    MayHold<Sortable, 'accepts' | 'onHovered'>,
    Holds<Sortable, 'onDropped'>,
];

export type SortableItemMembers = [
    Reads<SortableItem, 'child' | 'depth' | 'enabled' | 'gridSpan' | 'id' | 'name' | 'nodeKind'>,
    MayRead<SortableItem, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type SortableThemeMembers = [
    MayRead<SortableTheme, 'copyElevation' | 'copyOpacity' | 'liftedOpacity' | 'maxLean'>,
    Calls<typeof SortableTheme, 'merge'>,
];

export type SpaceMembers = [
    Reads<Space, 'isLiteral' | 'step' | 'value'>,
];

export type SpaceScaleMembers = [
    Reads<SpaceScale, 's1' | 's10' | 's12' | 's16' | 's2' | 's3' | 's4' | 's5' | 's6' | 's8'>,
    Calls<SpaceScale, 'of' | 'resolve'>,
    Reads<typeof SpaceScale, 'default'>,
    Calls<typeof SpaceScale, 'onGrid'>,
];

export type SpacerMembers = [
    Reads<Spacer, 'animateChanges' | 'fixedLength' | 'flex' | 'gridSpan' | 'nodeKind'>,
    MayRead<Spacer, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    Calls<typeof Spacer, 'fixed'>,
];

export type SpinnerMembers = [
    Reads<Spinner, 'gridSpan' | 'nodeKind' | 'size'>,
    MayRead<Spinner, 'alignSelf' | 'bookmark' | 'color' | 'globalKey' | 'key'>,
];

export type SpringSpecMembers = [
    Reads<SpringSpec, 'damping' | 'mass' | 'stiffness'>,
    Reads<typeof SpringSpec, 'default'>,
];

export type StackMembers = [
    Reads<Stack, 'align' | 'children' | 'gridSpan' | 'height' | 'nodeKind' | 'width'>,
    MayRead<Stack, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    Calls<Stack, 'add'>,
];

export type StatefulComponentMembers = [
    Reads<StatefulComponent, 'gridSpan' | 'nodeKind'>,
    MayRead<StatefulComponent, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    Calls<StatefulComponent, 'adoptConfig' | 'build'>,
];

export type StatelessComponentMembers = [
    Reads<StatelessComponent, 'gridSpan' | 'nodeKind'>,
    MayRead<StatelessComponent, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    Calls<StatelessComponent, 'adoptConfig' | 'build'>,
];

export type StatusScaleMembers = [
    Reads<StatusScale, 'critical' | 'good' | 'serious' | 'warning'>,
];

export type StepperPartsMembers = [
    MayRead<StepperParts, 'button' | 'container' | 'value'>,
    Calls<typeof StepperParts, 'merge'>,
];

export type StyleDiffMembers = [
    Reads<StyleDiff, 'isEmpty'>,
    MayRead<StyleDiff, 'backdropBlur' | 'background' | 'border' | 'cornerRadius' | 'elevation' | 'foreground' | 'height' | 'opacity' | 'shadows' | 'transform' | 'transition' | 'type' | 'width'>,
    Calls<typeof StyleDiff, 'changesType' | 'requireStatedSize'>,
];

export type SurfaceRoomMembers = [
    Reads<SurfaceRoom, 'shown' | 'window'>,
];

export type SwitchPartsMembers = [
    MayRead<SwitchParts, 'handle' | 'stateLayer' | 'track'>,
    Calls<typeof SwitchParts, 'merge'>,
];

export type SwitchThemeMembers = [
    MayRead<SwitchTheme, 'compact' | 'rest' | 'selected'>,
    Calls<typeof SwitchTheme, 'merge'>,
];

export type TableOffsetMembers = [
    Reads<TableOffset, 'across' | 'down'>,
    Reads<typeof TableOffset, 'zero'>,
];

export type TableRangeMembers = [
    Reads<TableRange, 'column' | 'columns' | 'lastColumn' | 'lastRow' | 'row' | 'rows'>,
];

export type TableScrollRequestMembers = [
    Reads<TableScrollRequest, 'version'>,
    MayRead<TableScrollRequest, 'offset' | 'reveal'>,
];

export type TableSpansMembers = [
    Reads<TableSpans, 'count' | 'total'>,
    Calls<TableSpans, 'extentOf' | 'indexAt' | 'offsetOf'>,
];

export type TableThemeMembers = [
    MayRead<TableTheme, 'borderColor' | 'borderWidth' | 'cellPaddingX' | 'cellPaddingY' | 'columnDropColor' | 'columnGap' | 'dataHeaderColor' | 'dataRowHeight' | 'headerFill' | 'headerIconGap' | 'headerUppercase' | 'hoverFill' | 'resizeHandleColor' | 'rowMinHeight' | 'selectionColumnWidth' | 'sortIconSize' | 'sortedHeaderColor' | 'tableHeaderColor'>,
    Calls<typeof TableTheme, 'merge'>,
];

export type TableViewCellMembers = [
    Reads<TableViewCell, 'child' | 'column' | 'columns' | 'current' | 'gridSpan' | 'mark' | 'nodeKind' | 'role' | 'row' | 'rows' | 'selected'>,
    MayRead<TableViewCell, 'alignSelf' | 'bookmark' | 'glide' | 'globalKey' | 'key'>,
];

export type TableViewportMembers = [
    Reads<TableViewport, 'canRequestFocus' | 'cells' | 'columns' | 'gridSpan' | 'height' | 'nodeKind' | 'pinnedColumns' | 'pinnedRows' | 'role' | 'rows' | 'scroll' | 'width'>,
    MayRead<TableViewport, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'label' | 'request'>,
    MayHold<TableViewport, 'onScrolled' | 'onViewportChanged'>,
    Calls<TableViewport, 'add'>,
];

export type TextMembers = [
    Reads<Text, 'content' | 'excludeFromSemantics' | 'gridSpan' | 'headingLevel' | 'italic' | 'mono' | 'nodeKind' | 'plainContent' | 'tabular'>,
    MayRead<Text, 'align' | 'alignSelf' | 'bookmark' | 'color' | 'globalKey' | 'gradient' | 'key' | 'maxLines' | 'role' | 'spans' | 'styleOverride' | 'transition'>,
];

export type TextEditMembers = [
    Reads<TextEdit, 'end' | 'kind' | 'start' | 'text'>,
];

export type TextEditingValueMembers = [
    Reads<TextEditingValue, 'composingEnd' | 'composingStart' | 'hasComposing' | 'selectionBase' | 'selectionEnd' | 'selectionExtent' | 'selectionStart' | 'text'>,
    Calls<typeof TextEditingValue, 'collapsed'>,
];

export type TextEntryMembers = [
    Reads<TextEntry, 'disabled' | 'drawsPlaceholder' | 'gridSpan' | 'invalid' | 'kind' | 'lines' | 'nodeKind' | 'obscure' | 'readOnly' | 'selectOnFocus' | 'value'>,
    MayRead<TextEntry, 'alignSelf' | 'bookmark' | 'description' | 'formatter' | 'globalKey' | 'key' | 'label' | 'placeholder' | 'role'>,
    MayHold<TextEntry, 'onChanged' | 'onSubmit'>,
];

export type TextReadingMembers = [
    Reads<TextReading, 'anchor' | 'focus' | 'text'>,
];

export type TextRunMembers = [
    Reads<TextRun, 'content' | 'italic' | 'mono'>,
    MayRead<TextRun, 'color' | 'destination' | 'styleOverride' | 'weight'>,
];

export type ThemeMembers = [
    Reads<Theme, 'child' | 'gridSpan' | 'nodeKind' | 'value'>,
    MayRead<Theme, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type ThemeBorderMembers = [
    Reads<ThemeBorder, 'align' | 'bottom' | 'end' | 'isNone' | 'isUniform' | 'overlay' | 'start' | 'top'>,
    Calls<ThemeBorder, 'resolve' | 'withWidth'>,
];

export type ThemeBorderSideMembers = [
    Reads<ThemeBorderSide, 'color' | 'isNone' | 'line' | 'width'>,
    Calls<ThemeBorderSide, 'resolve'>,
];

export type ThemeBrushMembers = [
    Reads<ThemeBrush, 'colors' | 'isNone' | 'opacity'>,
    MayRead<ThemeBrush, 'shape'>,
    Calls<ThemeBrush, 'resolve' | 'withOpacity'>,
    Reads<typeof ThemeBrush, 'none'>,
    Calls<typeof ThemeBrush, 'of'>,
];

export type ThemeColorMembers = [
    Reads<ThemeColor, 'isNone' | 'opacity'>,
    MayRead<ThemeColor, 'layer' | 'midpoint' | 'role' | 'roleVariant' | 'token' | 'under'>,
    Calls<ThemeColor, 'midpointWith' | 'over' | 'resolve' | 'withOpacity'>,
    Reads<typeof ThemeColor, 'none'>,
    Calls<typeof ThemeColor, 'of'>,
];

export type ThemeShadowMembers = [
    Reads<ThemeShadow, 'blur' | 'color' | 'inner' | 'offsetX' | 'offsetY' | 'spread'>,
    Calls<ThemeShadow, 'resolve'>,
];

export type ThemeValuesMembers = [
    Reads<ThemeValues, 'all'>,
    Calls<ThemeValues, 'get' | 'with'>,
    Reads<typeof ThemeValues, 'none'>,
    Calls<typeof ThemeValues, 'of'>,
];

export type TileLengthMembers = [
    Reads<TileLength, 'isAuto' | 'isFraction' | 'value'>,
    Calls<typeof TileLength, 'fraction'>,
];

export type Transform2DMembers = [
    Reads<Transform2D, 'isIdentity' | 'rotationDegrees' | 'scaleX' | 'scaleY' | 'translateFractionX' | 'translateFractionY' | 'translateX' | 'translateY'>,
    Calls<Transform2D, 'resolved' | 'withFractionalTranslate' | 'withRotate' | 'withScale' | 'withTranslate'>,
    Calls<typeof Transform2D, 'fractionalTranslate' | 'rotate' | 'scale' | 'translate'>,
];

export type TransitionSpecMembers = [
    Reads<TransitionSpec, 'channels' | 'delayMs' | 'durationMs' | 'easing'>,
    MayRead<TransitionSpec, 'others'>,
    Calls<TransitionSpec, 'and' | 'motionOf'>,
    Calls<typeof TransitionSpec, 'all' | 'colors' | 'merge' | 'of' | 'snap'>,
];

export type TreePlaceMembers = [
    Reads<TreePlace, 'level' | 'positionInSet' | 'sizeOfSet'>,
];

export type TypeScaleMembers = [
    Reads<TypeScale, 'factor'>,
    Calls<TypeScale, 'sizeOf'>,
    Reads<typeof TypeScale, 'none'>,
    Calls<typeof TypeScale, 'ofPlatform' | 'proportional'>,
];

export type TypeScalingMembers = [
    Reads<TypeScaling, 'growth' | 'kind'>,
    MayRead<TypeScaling, 'ceiling' | 'table'>,
    Reads<typeof TypeScaling, 'fixed' | 'platform'>,
    Calls<typeof TypeScaling, 'linear' | 'stops'>,
];

export type TypeStopMembers = [
    Reads<TypeStop, 'lineHeight' | 'scale' | 'size'>,
];

export type TypeStyleMembers = [
    Reads<TypeStyle, 'italic' | 'lineHeight' | 'mono' | 'scaling' | 'size' | 'tracking' | 'weight'>,
    MayRead<TypeStyle, 'family' | 'fluid'>,
    Calls<TypeStyle, 'atWindow' | 'scaledLineHeight' | 'scaledSize' | 'scaledTracking' | 'withFluidSize' | 'withSize' | 'withStops'>,
    Calls<typeof TypeStyle, 'ofSize'>,
];

export type UiComponentMembers = [
    Reads<UiComponent, 'gridSpan' | 'nodeKind'>,
    MayRead<UiComponent, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
    Calls<UiComponent, 'adoptConfig' | 'build'>,
];

export type UiDispatcherMembers = [
    MayRead<typeof UiDispatcher, 'current'>,
];

export type UploadMembers = [
    Reads<Upload, 'file' | 'policy' | 'sent' | 'size' | 'state'>,
    MayRead<Upload, 'error' | 'refusal' | 'result'>,
    Calls<Upload, 'cancel' | 'pause' | 'resume' | 'subscribe'>,
];

export type UploadPolicyMembers = [
    Reads<UploadPolicy, 'filters' | 'maxSize' | 'name' | 'requireSignedIn'>,
    Calls<UploadPolicy, 'accepts' | 'refusalOf'>,
];

export type UploadedFileMembers = [
    Reads<UploadedFile, 'id' | 'mimeType' | 'name' | 'policy' | 'size'>,
];

export type VariantColorsMembers = [
    Reads<VariantColors, 'base' | 'hover' | 'onBase' | 'onSubtle' | 'pressed' | 'subtle'>,
];

export type VariantStylesMembers = [
    MayRead<VariantStyles, 'all' | 'destructive' | 'ghost' | 'info' | 'link' | 'outline' | 'primary' | 'secondary' | 'success' | 'tertiary' | 'warning'>,
    Calls<VariantStyles, 'of'>,
    Calls<typeof VariantStyles, 'every' | 'lookOf' | 'merge'>,
];

export type VectorMembers = [
    Reads<Vector, 'glyph' | 'gridSpan' | 'height' | 'nodeKind' | 'size'>,
    MayRead<Vector, 'alignSelf' | 'bookmark' | 'color' | 'globalKey' | 'key' | 'label'>,
];

export type VectorDrawingMembers = [
    Reads<VectorDrawing, 'aspect' | 'height' | 'isEmpty' | 'minX' | 'minY' | 'shapes' | 'viewBox' | 'width'>,
    Reads<typeof VectorDrawing, 'empty'>,
];

export type VectorGradientMembers = [
    Reads<VectorGradient, 'radius' | 'stops' | 'userSpace' | 'x1' | 'x2' | 'y1' | 'y2'>,
];

export type VectorPaintMembers = [
    Reads<VectorPaint, 'alpha' | 'color' | 'isGradient' | 'kind' | 'paints'>,
    MayRead<VectorPaint, 'gradient'>,
    Calls<VectorPaint, 'resolve'>,
    Reads<typeof VectorPaint, 'inherit' | 'none'>,
    Calls<typeof VectorPaint, 'gradients' | 'solid'>,
];

export type VectorShapeMembers = [
    Reads<VectorShape, 'evenOdd' | 'fill' | 'isInput' | 'opacity' | 'path' | 'stroke' | 'strokeWidth'>,
    MayRead<VectorShape, 'hover' | 'label' | 'selected'>,
    MayHold<VectorShape, 'onPressed'>,
];

export type VectorStopMembers = [
    Reads<VectorStop, 'color' | 'offset'>,
];

export type VisualNodeMembers = [
    Reads<VisualNode, 'gridSpan' | 'nodeKind'>,
    MayRead<VisualNode, 'alignSelf' | 'bookmark' | 'globalKey' | 'key'>,
];

export type VisualNodeExtensionsMembers = [
    Calls<typeof VisualNodeExtensions, 'centered' | 'with'>,
];

export type WebContentMembers = [
    Reads<WebContent, 'isInline' | 'value'>,
    Calls<typeof WebContent, 'document' | 'url'>,
];

export type WebFrameMembers = [
    Reads<WebFrame, 'content' | 'cornerRadius' | 'gridSpan' | 'height' | 'nodeKind' | 'sandbox' | 'title' | 'width'>,
    MayRead<WebFrame, 'alignSelf' | 'bookmark' | 'globalKey' | 'key' | 'post'>,
    MayHold<WebFrame, 'onMessage'>,
];

export type WindowSizeClassesMembers = [
    Calls<typeof WindowSizeClasses, 'fromWidth'>,
];

export type ZoneAnnouncementsMembers = [
    Reads<ZoneAnnouncements, 'dropped' | 'instructions' | 'moved' | 'pickedUp' | 'putBack' | 'refused'>,
];

export type ZoneDropMembers = [
    Reads<ZoneDrop, 'from' | 'pointer' | 'position' | 'to'>,
];
