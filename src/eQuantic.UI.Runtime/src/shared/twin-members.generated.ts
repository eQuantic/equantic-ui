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
import type { Curve, Motion, PhotonTheme, Sizing } from './design-system.generated';
import type { DevelopmentNotices } from './development-notices';
import type { Focus, FocusScope } from './focus-nodes';
import type { LayoutBuilder } from './layout-builder-node';
import type { MultiChildLayoutDelegate, SingleChildLayoutDelegate } from './layout-delegates';
import type { Listener } from './listener-node';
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
import type { AppThemeExtensions, BadgeTheme, ButtonTheme, CalendarTheme, CardTheme, ChipTheme, ControlsTheme, DensityLadder, DensityPair, IconButtonTheme, InputTheme, ListTheme, MarkdownTheme, MenuTheme, ModalTheme, NavigationTheme, NoticeTheme, ProgressTheme, SegmentedTheme, SelectionControlsTheme, SizeLadder, SortableTheme, TableTheme } from './theme-slots';
import type { Upload } from './upload';
import type { BoxConstraints, Color, ColorToken, ContextRequest, CornerRadii, EdgeInsets, FaceName, FluidSize, FontFamily, FontFile, FrameMessage, FramePost, LayoutMetrics, Point, PointerEvent, Rect, ResolvedInsets, ScrollRequest, ShadowSpec, Size, SizeValue, SortAnnouncements, SortDrop, SpaceScale, TableOffset, TableRange, TableScrollRequest, TextEdit, TextEditingValue, TextReading, ThemeValues, Transform2D, TreePlace, TypeStyle, VariantColors, WebContent, ZoneAnnouncements, ZoneDrop } from './value-types';
import type { VisualNodeExtensions } from './visual-node-extensions';
import type { AdaptiveNode, Adjustable, Anchored, ArtworkPattern, Box, BoxStyle, Column, ContextTarget, CuratedIcons, DescriptionPart, Directionality, DragDismiss, Draggable, Drawing, DrawingPattern, DropTarget, ExcludeSemantics, Flexible, GlobalKey, Grid, GridPattern, GridTrack, Group, Hoverable, Icon, IconGlyph, Image, ImagePattern, InFlow, InView, InheritedComponent, KeyChord, LabelPart, LayoutId, LinearGradient, LinearOpacityGradient, Link, LiveRegion, LoopMotion, MergeSemantics, Navigable, OpacityGradient, OpacityMask, OpacityStop, Overlay, Pattern, Pinned, Positioned, Presence, Pressable, Progress, RadialExtent, RadialGradient, RadialOpacityGradient, RangeValue, Row, SafeArea, ScrollView, Semantics, Shortcut, Simulated, Spacer, Spinner, Stack, StyleDiff, TableSpans, Text, TextEntry, TextRun, Theme, TileLength, TransitionSpec, Vector, VectorDrawing, VectorGradient, VectorPaint, VectorShape, VectorStop, VisualNode } from './vocabulary';
import type { WebFrame } from './web-frame-node';
import type { DragItem, DropZone } from './zone-nodes';

type Callable = (...args: never[]) => unknown;

/** Members C# reads as values: a method in their place hands the page the function itself. */
type Reads<T, K extends { [M in keyof T]-?: Extract<T[M], Callable> extends never ? M : never }[keyof T]> = T[K];

/** Members C# calls: a value in their place is no function. */
type Calls<T, K extends { [M in keyof T]-?: T[M] extends Callable ? M : never }[keyof T]> = T[K];

/** Members that hold a delegate, a value that is a function on both sides. */
type Holds<T, K extends keyof T> = T[K];

export type AdaptiveNodeMembers = [
    Reads<AdaptiveNode, 'alignSelf' | 'bookmark' | 'compact' | 'expanded' | 'expandedFrom' | 'globalKey' | 'gridSpan' | 'key' | 'medium' | 'mediumFrom' | 'nodeKind'>,
    Calls<AdaptiveNode, 'resolveIndex' | 'resolveWidth'>,
];

export type AdjustableMembers = [
    Reads<Adjustable, 'alignSelf' | 'axis' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'label' | 'nodeKind' | 'role' | 'spoken' | 'value' | 'valueText'>,
    Holds<Adjustable, 'onAdjust'>,
];

export type AnchoredMembers = [
    Reads<Anchored, 'activeIndex' | 'alignSelf' | 'anchor' | 'at' | 'bookmark' | 'describesAnchor' | 'gap' | 'globalKey' | 'gridSpan' | 'key' | 'matchAnchorWidth' | 'motion' | 'nodeKind' | 'open' | 'openOnHover' | 'panel' | 'panelRole' | 'placement' | 'scrimStyle'>,
    Holds<Anchored, 'onDismiss'>,
];

export type AnimatedBuilderMembers = [
    Reads<AnimatedBuilder, 'alignSelf' | 'arrivalValue' | 'bookmark' | 'from' | 'globalKey' | 'gridSpan' | 'key' | 'motion' | 'nodeKind' | 'repeat' | 'value'>,
    Holds<AnimatedBuilder, 'builder' | 'onEnd'>,
    Calls<AnimatedBuilder, 'start' | 'update'>,
];

export type AppThemeExtensionsMembers = [
    Calls<typeof AppThemeExtensions, 'value' | 'with'>,
];

export type ArtworkPatternMembers = [
    Reads<ArtworkPattern, 'anchor' | 'area' | 'attachment' | 'clipTo' | 'fit' | 'height' | 'horizontalRepeat' | 'offset' | 'patternKind' | 'verticalRepeat' | 'width'>,
];

export type BadgeThemeMembers = [
    Reads<BadgeTheme, 'actionSpacing' | 'actionsGap' | 'avatarFill' | 'avatarGlyphColor' | 'avatarGlyphSize' | 'avatarLabelSize' | 'avatarLabelWeight' | 'avatarSize' | 'bodyGap' | 'countHeight' | 'countLabelLineHeight' | 'countLabelSize' | 'countLabelWeight' | 'countPaddingX' | 'dotSize' | 'emptyBodyColor' | 'emptyPaddingX' | 'emptyPaddingY' | 'emptyTitleColor' | 'emptyTitleLineHeight' | 'emptyTitleSize' | 'emptyTitleWeight' | 'neutralColor' | 'neutralFill' | 'offlineColor' | 'ringColor' | 'ringWidth' | 'wellFill' | 'wellGap' | 'wellIconColor' | 'wellIconSize' | 'wellSize'>,
    Calls<typeof BadgeTheme, 'merge'>,
];

export type BoxMembers = [
    Reads<Box, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind' | 'style'>,
];

export type BoxConstraintsMembers = [
    Reads<BoxConstraints, 'biggest' | 'hasBoundedHeight' | 'hasBoundedWidth' | 'isTight' | 'maxHeight' | 'maxWidth' | 'minHeight' | 'minWidth' | 'smallest'>,
    Calls<BoxConstraints, 'constrain' | 'deflate' | 'enforce' | 'loosen'>,
    Reads<typeof BoxConstraints, 'unbounded'>,
    Calls<typeof BoxConstraints, 'loose' | 'tight'>,
];

export type BoxStyleMembers = [
    Reads<BoxStyle, 'aspectRatio' | 'backdropBlur' | 'background' | 'blur' | 'borderColor' | 'borderSides' | 'borderWidth' | 'clip' | 'collapsed' | 'content' | 'cornerRadius' | 'cursor' | 'elevation' | 'focus' | 'foreground' | 'glow' | 'gradient' | 'height' | 'hover' | 'insetHighlight' | 'maxHeight' | 'maxWidth' | 'minHeight' | 'minWidth' | 'opacity' | 'padding' | 'patterns' | 'pressed' | 'scrolled' | 'shadow' | 'shadows' | 'transform' | 'transition' | 'width'>,
];

export type ButtonThemeMembers = [
    Reads<ButtonTheme, 'controls' | 'labelTracking' | 'labelWeight' | 'linkPaddingX' | 'minWidth' | 'outlineColor' | 'outlineWidth' | 'quietFill'>,
    Calls<typeof ButtonTheme, 'merge'>,
];

export type CalendarNamesMembers = [
    Reads<typeof CalendarNames, 'dayNamesLong' | 'dayNamesShort' | 'firstDayOfWeek' | 'monthNames' | 'monthNamesShort' | 'shortDatePattern'>,
];

export type CalendarThemeMembers = [
    Reads<CalendarTheme, 'cellSize' | 'dayColor' | 'dayHoverFill' | 'dayRole' | 'gap' | 'headerGap' | 'openerColor' | 'openerIconSize' | 'panelBorderColor' | 'panelBorderWidth' | 'panelElevation' | 'panelFill' | 'panelPadding' | 'panelRadius' | 'titleColor' | 'titleRole' | 'todayRingWidth' | 'weekdayColor' | 'weekdayHeight' | 'weekdayRole'>,
    Calls<typeof CalendarTheme, 'merge'>,
];

export type CameraPreviewMembers = [
    Reads<CameraPreview, 'alignSelf' | 'bookmark' | 'cornerRadius' | 'globalKey' | 'gridSpan' | 'height' | 'key' | 'label' | 'nodeKind' | 'session' | 'width'>,
];

export type CanvasMembers = [
    Reads<Canvas, 'alignSelf' | 'bookmark' | 'globalKey' | 'gridSpan' | 'height' | 'key' | 'label' | 'nodeKind' | 'width'>,
    Holds<Canvas, 'draw' | 'onPointerCancel' | 'onPointerDown' | 'onPointerLeave' | 'onPointerMove' | 'onPointerUp'>,
];

export type CanvasPointerMembers = [
    Reads<CanvasPointer, 'modifiers' | 'pressed' | 'x' | 'y'>,
    Calls<CanvasPointer, 'angleFrom' | 'distanceFrom'>,
];

export type CardThemeMembers = [
    Reads<CardTheme, 'borderWidth' | 'elevatedBorderColor' | 'elevation' | 'filledColor' | 'shape'>,
    Calls<typeof CardTheme, 'merge'>,
];

export type ChipThemeMembers = [
    Reads<ChipTheme, 'controls' | 'fill' | 'gap' | 'iconSize' | 'labelLineHeight' | 'labelSize' | 'labelTracking' | 'labelWeight' | 'outlineColor' | 'outlineWidth' | 'paddingX' | 'pressOpacity' | 'radius' | 'removeIconSize' | 'selectedBorderWidth'>,
    Calls<typeof ChipTheme, 'merge'>,
];

export type CodeSurfaceMembers = [
    Reads<CodeSurface, 'alignSelf' | 'autofocus' | 'bookmark' | 'caretColor' | 'child' | 'description' | 'globalKey' | 'gridSpan' | 'highlightedOption' | 'invalid' | 'key' | 'label' | 'model' | 'nodeKind' | 'notes' | 'options' | 'optionsOrigin'>,
    Holds<CodeSurface, 'onChanged'>,
];

export type ColorMembers = [
    Reads<typeof Color, 'black' | 'transparent' | 'white'>,
    Calls<typeof Color, 'fromRgb' | 'fromRgba'>,
];

export type ColorTokenMembers = [
    Reads<ColorToken, 'dark' | 'differsAtMedium' | 'differsAtMore' | 'light' | 'mediumDark' | 'mediumLight' | 'moreDark' | 'moreLight'>,
    Calls<ColorToken, 'midpointWith' | 'resolve' | 'withMedium' | 'withMore' | 'withOpacity'>,
];

export type ColumnMembers = [
    Reads<Column, 'alignSelf' | 'background' | 'bookmark' | 'children' | 'cornerRadius' | 'cross' | 'gap' | 'globalKey' | 'gridSpan' | 'height' | 'key' | 'main' | 'nodeKind' | 'padding' | 'runGap' | 'width' | 'wrap'>,
    Calls<Column, 'add' | 'getEnumerator'>,
];

export type ComponentContextMembers = [
    Reads<ComponentContext, 'appMode' | 'density' | 'inFlow' | 'reducedMotion' | 'route' | 'textDirection' | 'theme' | 'typeScale'>,
    Calls<ComponentContext, 'dependOn' | 'find' | 'getService' | 'measureText' | 'monoAdvance'>,
];

export type ContentStyleMembers = [
    Reads<ContentStyle, 'align' | 'iconSize' | 'maxLines' | 'role' | 'type'>,
    Calls<typeof ContentStyle, 'merge'>,
];

export type ContextRequestMembers = [
    Reads<ContextRequest, 'at'>,
];

export type ContextTargetMembers = [
    Reads<ContextTarget, 'alignSelf' | 'bookmark' | 'child' | 'enabled' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
    Holds<ContextTarget, 'onRequested'>,
];

export type ControlsThemeMembers = [
    Reads<ControlsTheme, 'gap' | 'height' | 'icon' | 'labelSize' | 'paddingX' | 'radius'>,
    Calls<typeof ControlsTheme, 'merge'>,
];

export type CornerRadiiMembers = [
    Reads<CornerRadii, 'bottomLeft' | 'bottomRight' | 'isZero' | 'topLeft' | 'topRight'>,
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
    Reads<typeof Curve, 'accelerate' | 'decelerate' | 'standard'>,
];

export type CustomMultiChildLayoutMembers = [
    Reads<CustomMultiChildLayout, 'alignSelf' | 'bookmark' | 'children' | 'delegate' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
    Calls<CustomMultiChildLayout, 'add'>,
];

export type CustomSingleChildLayoutMembers = [
    Reads<CustomSingleChildLayout, 'alignSelf' | 'bookmark' | 'child' | 'delegate' | 'globalKey' | 'gridSpan' | 'key' | 'laidOutChild' | 'multiChildDelegate' | 'nodeKind'>,
];

export type DataPaletteMembers = [
    Reads<DataPalette, 'diverging' | 'other' | 'sequential' | 'series' | 'status'>,
    Calls<DataPalette, 'seriesColor'>,
    Reads<typeof DataPalette, 'default'>,
];

export type DensityLadderMembers = [
    Reads<DensityLadder, 'comfortable' | 'compact'>,
    Calls<typeof DensityLadder, 'merge'>,
];

export type DensityPairMembers = [
    Reads<DensityPair, 'comfortable' | 'compact'>,
    Calls<typeof DensityPair, 'merge'>,
];

export type DescriptionPartMembers = [
    Reads<DescriptionPart, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
];

export type DevelopmentNoticesMembers = [
    Holds<typeof DevelopmentNotices, 'sink'>,
    Calls<typeof DevelopmentNotices, 'say'>,
];

export type DirectionalityMembers = [
    Reads<Directionality, 'alignSelf' | 'bookmark' | 'child' | 'direction' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
];

export type DivergingScaleMembers = [
    Reads<DivergingScale, 'midpoint' | 'negative' | 'positive'>,
];

export type DragDismissMembers = [
    Reads<DragDismiss, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
    Holds<DragDismiss, 'onDismiss'>,
];

export type DragItemMembers = [
    Reads<DragItem, 'alignSelf' | 'bookmark' | 'child' | 'enabled' | 'globalKey' | 'gridSpan' | 'id' | 'key' | 'name' | 'nodeKind'>,
];

export type DraggableMembers = [
    Reads<Draggable, 'alignSelf' | 'axis' | 'bookmark' | 'child' | 'follows' | 'globalKey' | 'gridSpan' | 'key' | 'max' | 'min' | 'nodeKind' | 'normalized' | 'restOffset'>,
    Holds<Draggable, 'onMoved' | 'onReleased'>,
];

export type DrawingMembers = [
    Reads<Drawing, 'alignSelf' | 'artwork' | 'aspect' | 'bookmark' | 'globalKey' | 'gridSpan' | 'height' | 'key' | 'label' | 'nodeKind' | 'tint' | 'width'>,
    Calls<Drawing, 'heightAt'>,
];

export type DrawingPatternMembers = [
    Reads<DrawingPattern, 'anchor' | 'area' | 'artwork' | 'attachment' | 'clipTo' | 'fit' | 'height' | 'horizontalRepeat' | 'offset' | 'opacity' | 'patternKind' | 'tint' | 'verticalRepeat' | 'width'>,
];

export type DropTargetMembers = [
    Reads<DropTarget, 'alignSelf' | 'bookmark' | 'child' | 'enabled' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
    Holds<DropTarget, 'onDragOverChanged' | 'onDropped'>,
];

export type DropZoneMembers = [
    Reads<DropZone, 'alignSelf' | 'announcements' | 'bookmark' | 'child' | 'enabled' | 'globalKey' | 'gridSpan' | 'group' | 'id' | 'key' | 'label' | 'nodeKind' | 'step'>,
    Holds<DropZone, 'accepts' | 'describes' | 'onDropped' | 'onHovered'>,
];

export type EdgeInsetsMembers = [
    Reads<EdgeInsets, 'bottom' | 'end' | 'horizontal' | 'start' | 'top' | 'vertical'>,
    Reads<typeof EdgeInsets, 'zero'>,
    Calls<typeof EdgeInsets, 'all' | 'symmetric'>,
];

export type ExcludeSemanticsMembers = [
    Reads<ExcludeSemantics, 'alignSelf' | 'bookmark' | 'child' | 'excluding' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
];

export type FaceNameMembers = [
    Calls<typeof FaceName, 'isWellFormed'>,
];

export type FileFilterMembers = [
    Reads<FileFilter, 'extensions' | 'label'>,
];

export type FlexibleMembers = [
    Reads<Flexible, 'alignSelf' | 'animateChanges' | 'basis' | 'bookmark' | 'child' | 'flex' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind' | 'shrink'>,
];

export type FluidSizeMembers = [
    Reads<FluidSize, 'max' | 'min' | 'percentOfWindow'>,
    Calls<FluidSize, 'at'>,
];

export type FocusMembers = [
    Reads<Focus, 'alignSelf' | 'autofocus' | 'bookmark' | 'canRequestFocus' | 'child' | 'focusNode' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind' | 'skipTraversal'>,
    Holds<Focus, 'onFocusChange'>,
];

export type FocusScopeMembers = [
    Reads<FocusScope, 'alignSelf' | 'autofocus' | 'bookmark' | 'child' | 'directionalTraversalEdgeBehavior' | 'globalKey' | 'gridSpan' | 'key' | 'node' | 'nodeKind' | 'traversalEdgeBehavior'>,
    Holds<FocusScope, 'onFocusChange'>,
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

export type GlobalKeyMembers = [
    Reads<GlobalKey, 'label'>,
];

export type GridMembers = [
    Reads<Grid, 'alignSelf' | 'bookmark' | 'children' | 'columns' | 'gap' | 'globalKey' | 'gridSpan' | 'height' | 'key' | 'nodeKind' | 'padding' | 'rowGap' | 'width'>,
    Calls<Grid, 'add' | 'getEnumerator'>,
];

export type GridPatternMembers = [
    Reads<GridPattern, 'area' | 'attachment' | 'cell' | 'clipTo' | 'color' | 'lineWidth' | 'patternKind'>,
];

export type GridTrackMembers = [
    Reads<GridTrack, 'kind' | 'min' | 'repeats' | 'value'>,
    Reads<typeof GridTrack, 'auto'>,
    Calls<typeof GridTrack, 'autoFill' | 'fixed' | 'flex' | 'repeat'>,
];

export type GroupMembers = [
    Reads<Group, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'label' | 'nodeKind'>,
];

export type HoverableMembers = [
    Reads<Hoverable, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
    Holds<Hoverable, 'onChanged'>,
];

export type IconMembers = [
    Reads<Icon, 'alignSelf' | 'bookmark' | 'color' | 'globalKey' | 'glyph' | 'gridSpan' | 'key' | 'label' | 'nodeKind' | 'size'>,
];

export type IconButtonThemeMembers = [
    Reads<IconButtonTheme, 'controls' | 'glyphColor' | 'iconSize' | 'outlineColor' | 'outlineWidth' | 'quietFill' | 'radius' | 'tonalPressOpacity'>,
    Calls<typeof IconButtonTheme, 'merge'>,
];

export type IconGlyphMembers = [
    Reads<IconGlyph, 'evenOdd' | 'matchTextDirection' | 'name' | 'path' | 'strokeWidth' | 'style' | 'viewBox'>,
];

export type ImageMembers = [
    Reads<Image, 'alignSelf' | 'bookmark' | 'cornerRadius' | 'darkSource' | 'fit' | 'focalPoint' | 'globalKey' | 'gridSpan' | 'height' | 'key' | 'label' | 'nodeKind' | 'source' | 'width' | 'zoom'>,
];

export type ImageDataMembers = [
    Reads<ImageData, 'byteCount' | 'bytes' | 'height' | 'mimeType' | 'name' | 'width'>,
    Calls<ImageData, 'toDataUri'>,
];

export type ImagePatternMembers = [
    Reads<ImagePattern, 'anchor' | 'area' | 'attachment' | 'clipTo' | 'darkSource' | 'fit' | 'height' | 'horizontalRepeat' | 'offset' | 'patternKind' | 'source' | 'verticalRepeat' | 'width'>,
];

export type InFlowMembers = [
    Reads<InFlow, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
];

export type InViewMembers = [
    Reads<InView, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind' | 'threshold'>,
    Holds<InView, 'onChanged'>,
];

export type InheritedComponentMembers = [
    Reads<InheritedComponent, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
];

export type InputThemeMembers = [
    Reads<InputTheme, 'borderColor' | 'borderWidth' | 'captionGap' | 'captionRole' | 'controls' | 'disabledFill' | 'fill' | 'focusBorderWidth' | 'gap' | 'iconSize' | 'labelGap' | 'labelRole' | 'paddingX' | 'panelBorderColor' | 'panelElevation' | 'panelRowHeight' | 'pickerGap' | 'pickerPaddingX' | 'radius' | 'searchFill' | 'searchRadius'>,
    Calls<typeof InputTheme, 'merge'>,
];

export type KeyChordMembers = [
    Reads<KeyChord, 'key' | 'modifiers'>,
    Reads<typeof KeyChord, 'arrowDown' | 'arrowLeft' | 'arrowRight' | 'arrowUp' | 'enter' | 'escape'>,
    Calls<typeof KeyChord, 'command'>,
];

export type LabelPartMembers = [
    Reads<LabelPart, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'namesContainer' | 'nodeKind'>,
];

export type LayoutBuilderMembers = [
    Reads<LayoutBuilder, 'alignSelf' | 'bookmark' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
    Holds<LayoutBuilder, 'builder'>,
];

export type LayoutIdMembers = [
    Reads<LayoutId, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'id' | 'key' | 'nodeKind'>,
];

export type LayoutMetricsMembers = [
    Reads<LayoutMetrics, 'windowWidth'>,
];

export type LinearGradientMembers = [
    Reads<LinearGradient, 'direction' | 'from' | 'to' | 'via' | 'viaPosition'>,
];

export type LinearOpacityGradientMembers = [
    Reads<LinearOpacityGradient, 'angle' | 'gradientKind' | 'resolved' | 'stops'>,
];

export type LinkMembers = [
    Reads<Link, 'alignSelf' | 'bookmark' | 'child' | 'current' | 'destination' | 'globalKey' | 'gridSpan' | 'keepsPosition' | 'key' | 'label' | 'nodeKind' | 'opensBeside'>,
];

export type ListThemeMembers = [
    Reads<ListTheme, 'chevronColor' | 'chevronSize' | 'dividerColor' | 'dividerInset' | 'dividerThickness' | 'headerGap' | 'headerHeight' | 'itemGap' | 'itemHeight' | 'itemPaddingX' | 'itemPaddingY' | 'quietFill' | 'sectionPaddingBottom' | 'sectionPaddingX' | 'subtitleColor' | 'swipeActionGap' | 'swipeActionWidth' | 'swipeIconSize' | 'swipeSurface' | 'textGap' | 'threeLineItemHeight' | 'titleColor' | 'titleLineHeight' | 'titleSize' | 'titleWeight' | 'treeDropColor' | 'treeGap' | 'treeIconColor' | 'treeIndent' | 'treePaddingX' | 'treeRowHeight' | 'treeRowShape' | 'twoLineItemHeight'>,
    Calls<typeof ListTheme, 'merge'>,
];

export type ListenerMembers = [
    Reads<Listener, 'alignSelf' | 'behavior' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'holdsPointer' | 'key' | 'nodeKind'>,
    Holds<Listener, 'onPointerCancel' | 'onPointerDown' | 'onPointerHover' | 'onPointerMove' | 'onPointerScroll' | 'onPointerUp'>,
];

export type LiveRegionMembers = [
    Reads<LiveRegion, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'label' | 'nodeKind' | 'urgency'>,
];

export type LoopMotionMembers = [
    Reads<LoopMotion, 'alignSelf' | 'bookmark' | 'child' | 'curve' | 'durationMs' | 'effect' | 'from' | 'globalKey' | 'gridSpan' | 'hideAtRest' | 'key' | 'nodeKind' | 'phase' | 'repeat' | 'to'>,
];

export type MarkdownThemeMembers = [
    Reads<MarkdownTheme, 'blockGap' | 'body' | 'bodyColor' | 'codeInverse' | 'codeLineNumbers' | 'heading1' | 'heading2' | 'heading3' | 'heading4' | 'headingColor' | 'headingSpace' | 'inlineCodeColor' | 'inlineCodeMaxSize' | 'listGap' | 'listIndent' | 'markerColor' | 'markerGap' | 'quoteIndent' | 'quotePaddingY' | 'quoteRuleColor' | 'quoteRuleWidth' | 'subheadingSpace' | 'tableBorderColor' | 'tableBorderWidth' | 'tableCellPaddingX' | 'tableCellPaddingY' | 'tableHeaderFill' | 'tableHeaderPaddingY' | 'tableRadius'>,
    Calls<typeof MarkdownTheme, 'merge'>,
];

export type MenuThemeMembers = [
    Reads<MenuTheme, 'itemGap' | 'itemPadding' | 'menuMinWidth' | 'menuPadding' | 'panelBorderWidth' | 'panelElevation' | 'panelShape' | 'popoverPadding' | 'tooltipFill' | 'tooltipPadding' | 'tooltipShape' | 'tooltipText'>,
    Calls<typeof MenuTheme, 'merge'>,
];

export type MergeSemanticsMembers = [
    Reads<MergeSemantics, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'headingLevel' | 'key' | 'nodeKind'>,
];

export type ModalThemeMembers = [
    Reads<ModalTheme, 'bottomSheetElevation' | 'bottomSheetGap' | 'bottomSheetPadding' | 'bottomSheetShape' | 'dialogActionGap' | 'dialogElevation' | 'dialogGap' | 'dialogGutter' | 'dialogMaxWidth' | 'dialogPadding' | 'dialogShape' | 'dialogTextGap' | 'drawerElevation' | 'drawerPadding' | 'handleColor' | 'handleHeight' | 'handleWidth'>,
    Calls<typeof ModalTheme, 'merge'>,
];

export type MotionMembers = [
    Reads<typeof Motion, 'enter' | 'exit' | 'press' | 'state'>,
    Calls<typeof Motion, 'exitFor'>,
];

export type MotionReadingMembers = [
    Reads<MotionReading, 'acceleration' | 'gravity' | 'rotationRate'>,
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
    Reads<Navigable, 'activeCell' | 'alignSelf' | 'bookmark' | 'globalKey' | 'gridSpan' | 'hasHeaderRow' | 'key' | 'label' | 'nodeKind' | 'role' | 'rows'>,
    Holds<Navigable, 'onMove' | 'onTextSearch'>,
];

export type NavigationThemeMembers = [
    Reads<NavigationTheme, 'appBarHeight' | 'appBarPaddingX' | 'background' | 'barHeight' | 'barIconSize' | 'barLabelLineHeight' | 'barLabelSize' | 'barLabelTracking' | 'barLabelWeight' | 'barPillHeight' | 'barPillWidth' | 'crumbColor' | 'crumbGap' | 'currentCrumbColor' | 'currentDotWidth' | 'dotColor' | 'dotGap' | 'dotRadius' | 'dotSize' | 'ellipsisColor' | 'inactiveColor' | 'indicatorInset' | 'indicatorRadius' | 'indicatorThickness' | 'pageCellSize' | 'pageColor' | 'pageGap' | 'pageRadius' | 'paginationGap' | 'pillLabelGap' | 'pillPressOpacity' | 'pillRadius' | 'quietFill' | 'railBorderColor' | 'railBorderWidth' | 'railGap' | 'railIconSize' | 'railItemHeight' | 'railPaddingY' | 'railPillHeight' | 'railPillWidth' | 'railSelectedLabelLineHeight' | 'railSelectedLabelSize' | 'railSelectedLabelWeight' | 'railWidth' | 'scrolledElevation' | 'separatorColor' | 'separatorSize' | 'tabHeight' | 'tabLabelLineHeight' | 'tabLabelSize' | 'tabLabelTracking' | 'tabLabelWeight' | 'tabSelectedLabelWeight' | 'titleColor' | 'titleGap' | 'titleInset' | 'titleLineHeight' | 'titleSize' | 'titleWeight'>,
    Calls<typeof NavigationTheme, 'merge'>,
];

export type NetworkStateMembers = [
    Reads<NetworkState, 'kind' | 'online'>,
    Reads<typeof NetworkState, 'offline'>,
];

export type NoticeThemeMembers = [
    Reads<NoticeTheme, 'bannerBodyWeight' | 'bannerGap' | 'bannerIconGap' | 'bannerLineHeight' | 'bannerPadding' | 'bannerShape' | 'bannerTextSize' | 'bannerTitleWeight' | 'consentBorderWidth' | 'consentElevation' | 'consentPadding' | 'consentShape' | 'toastDot' | 'toastElevation' | 'toastFill' | 'toastGap' | 'toastMargin' | 'toastMaxWidth' | 'toastPadding' | 'toastShape' | 'toastText'>,
    Calls<typeof NoticeTheme, 'merge'>,
];

export type OpacityGradientMembers = [
    Reads<OpacityGradient, 'gradientKind' | 'resolved' | 'stops'>,
];

export type OpacityMaskMembers = [
    Reads<OpacityMask, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gradient' | 'gridSpan' | 'key' | 'nodeKind'>,
];

export type OpacityStopMembers = [
    Reads<OpacityStop, 'offset' | 'opacity'>,
];

export type OverlayMembers = [
    Reads<Overlay, 'alert' | 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'label' | 'modal' | 'motion' | 'nodeKind' | 'open'>,
];

export type PasskeyResultMembers = [
    Reads<PasskeyResult, 'credential' | 'outcome'>,
];

export type PatternMembers = [
    Reads<Pattern, 'area' | 'attachment' | 'clipTo' | 'patternKind'>,
];

export type PhotonThemeMembers = [
    Reads<typeof PhotonTheme, 'instance'>,
];

export type PickedFileMembers = [
    Reads<PickedFile, 'mimeType' | 'name' | 'size'>,
    Calls<PickedFile, 'readAllBytesAsync' | 'readAllTextAsync'>,
];

export type PinnedMembers = [
    Reads<Pinned, 'alignSelf' | 'bookmark' | 'child' | 'collapseExtent' | 'float' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind' | 'offset' | 'scrolledStyle' | 'transition'>,
    Reads<typeof Pinned, 'scrolledBase'>,
];

export type PointMembers = [
    Reads<Point, 'x' | 'y'>,
    Calls<Point, 'dot' | 'length'>,
    Reads<typeof Point, 'zero'>,
];

export type PointerEventMembers = [
    Reads<PointerEvent, 'buttons' | 'delta' | 'kind' | 'modifiers' | 'phase' | 'pointer' | 'position' | 'scrollDelta' | 'timeMs'>,
];

export type PositionedMembers = [
    Reads<Positioned, 'alignSelf' | 'anchorsBottom' | 'anchorsEnd' | 'anchorsStart' | 'anchorsTop' | 'bookmark' | 'bottom' | 'bottomFraction' | 'child' | 'end' | 'endFraction' | 'globalKey' | 'gridSpan' | 'key' | 'layer' | 'nodeKind' | 'shiftX' | 'shiftY' | 'start' | 'startFraction' | 'top' | 'topFraction'>,
];

export type PresenceMembers = [
    Reads<Presence, 'alignSelf' | 'bookmark' | 'child' | 'enter' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
];

export type PressableMembers = [
    Reads<Pressable, 'alignSelf' | 'bookmark' | 'canRequestFocus' | 'child' | 'disabled' | 'expanded' | 'globalKey' | 'gridSpan' | 'initialFocus' | 'key' | 'label' | 'mixed' | 'nodeKind' | 'role' | 'selected' | 'treePlace'>,
    Holds<Pressable, 'onPressed'>,
];

export type ProgressMembers = [
    Reads<Progress, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'label' | 'nodeKind' | 'spoken' | 'value' | 'valueText'>,
];

export type ProgressThemeMembers = [
    Reads<ProgressTheme, 'barHeight' | 'barShape' | 'prominentBarHeight' | 'refreshSpinner' | 'skeletonFill' | 'skeletonHighlight' | 'skeletonLineHeight' | 'skeletonShape' | 'trackColor'>,
    Calls<typeof ProgressTheme, 'merge'>,
];

export type RadialExtentMembers = [
    Reads<RadialExtent, 'kind' | 'x' | 'y'>,
    Reads<typeof RadialExtent, 'closestCorner' | 'closestSide' | 'farthestCorner' | 'farthestSide'>,
    Calls<typeof RadialExtent, 'dp' | 'fraction'>,
];

export type RadialGradientMembers = [
    Reads<RadialGradient, 'centerX' | 'centerY' | 'from' | 'radiusX' | 'radiusY' | 'to'>,
];

export type RadialOpacityGradientMembers = [
    Reads<RadialOpacityGradient, 'center' | 'extent' | 'gradientKind' | 'resolved' | 'stops'>,
];

export type RangeValueMembers = [
    Reads<RangeValue, 'max' | 'min' | 'now' | 'number'>,
];

export type RawGestureDetectorMembers = [
    Reads<RawGestureDetector, 'alignSelf' | 'behavior' | 'bookmark' | 'child' | 'gestures' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
];

export type RectMembers = [
    Reads<Rect, 'bottom' | 'center' | 'height' | 'isEmpty' | 'left' | 'right' | 'size' | 'top' | 'width' | 'x' | 'y'>,
    Calls<Rect, 'contains' | 'inflate' | 'intersect'>,
    Calls<typeof Rect, 'fromLTRB'>,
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
    Reads<Row, 'alignSelf' | 'background' | 'bookmark' | 'children' | 'cornerRadius' | 'cross' | 'gap' | 'globalKey' | 'gridSpan' | 'height' | 'key' | 'main' | 'nodeKind' | 'padding' | 'runGap' | 'width' | 'wrap'>,
    Calls<Row, 'add' | 'getEnumerator'>,
];

export type SafeAreaMembers = [
    Reads<SafeArea, 'alignSelf' | 'bookmark' | 'child' | 'edges' | 'extra' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
];

export type ScrollRequestMembers = [
    Reads<ScrollRequest, 'offset' | 'version'>,
];

export type ScrollViewMembers = [
    Reads<ScrollView, 'alignSelf' | 'axis' | 'bookmark' | 'child' | 'fillViewport' | 'globalKey' | 'gridSpan' | 'height' | 'key' | 'nodeKind' | 'offset' | 'request' | 'width'>,
    Holds<ScrollView, 'onScrolled' | 'onViewportChanged'>,
];

export type SegmentedThemeMembers = [
    Reads<SegmentedTheme, 'borderColor' | 'borderWidth' | 'controls' | 'iconSize' | 'inset' | 'thumbElevation' | 'thumbFill' | 'trackBorderColor' | 'trackBorderWidth' | 'trackFill'>,
    Calls<typeof SegmentedTheme, 'merge'>,
];

export type SelectionControlsThemeMembers = [
    Reads<SelectionControlsTheme, 'borderColor' | 'borderWidth' | 'box' | 'checkboxRadius' | 'labelGap' | 'radioDot' | 'radioRowHeight' | 'radioSize' | 'sliderMinWidth' | 'sliderRestTrack' | 'sliderThumbBorder' | 'sliderThumbBorderColor' | 'sliderThumbElevation' | 'sliderThumbSize' | 'sliderTrackHeight' | 'switchHeight' | 'switchInset' | 'switchOffTrack' | 'switchThumb' | 'switchThumbElevation' | 'switchWidth' | 'thumbFill'>,
    Calls<typeof SelectionControlsTheme, 'merge'>,
];

export type SemanticsMembers = [
    Reads<Semantics, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'label' | 'nodeKind'>,
];

export type ServerConnectionMembers = [
    Reads<ServerConnection, 'lastEventId' | 'state'>,
    Reads<typeof ServerConnection, 'disconnected'>,
];

export type ServerTopicMembers = [
    Reads<ServerTopic, 'name'>,
];

export type ServerTopicRefusalMembers = [
    Reads<ServerTopicRefusal, 'reason' | 'topic'>,
];

export type ShadowSpecMembers = [
    Reads<ShadowSpec, 'blur' | 'color' | 'isNone' | 'offsetY' | 'spread'>,
];

export type SheetSurfaceMembers = [
    Reads<SheetSurface, 'alignSelf' | 'announcement' | 'bookmark' | 'caretColor' | 'child' | 'globalKey' | 'gridSpan' | 'highlightedOption' | 'key' | 'label' | 'model' | 'nodeKind' | 'notes' | 'options' | 'optionsOrigin'>,
    Holds<SheetSurface, 'onChanged'>,
];

export type SheetThemeMembers = [
    Reads<SheetTheme, 'activeOutline' | 'cellBackground' | 'cellText' | 'dimmedOutline' | 'dimmedRangeFill' | 'entrySelection' | 'fillHandle' | 'fillPreview' | 'gridline' | 'headerBackground' | 'headerSelectedBackground' | 'headerSelectedText' | 'headerText' | 'headerWholeBackground' | 'headerWholeText' | 'rangeFill' | 'rangeOutline' | 'references'>,
    Calls<typeof SheetTheme, 'referencesOf'>,
];

export type ShortcutMembers = [
    Reads<Shortcut, 'alignSelf' | 'bookmark' | 'child' | 'chord' | 'enabled' | 'focusScoped' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
    Holds<Shortcut, 'onPressed'>,
];

export type SimulatedMembers = [
    Reads<Simulated, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind' | 'state'>,
];

export type SingleChildLayoutDelegateMembers = [
    Calls<SingleChildLayoutDelegate, 'getConstraintsForChild' | 'getPositionForChild' | 'getSize' | 'shouldRelayout'>,
];

export type SizeMembers = [
    Reads<Size, 'height' | 'width'>,
    Reads<typeof Size, 'zero'>,
];

export type SizeLadderMembers = [
    Reads<SizeLadder, 'large' | 'medium' | 'small' | 'xLarge'>,
    Calls<typeof SizeLadder, 'merge'>,
];

export type SizeValueMembers = [
    Reads<SizeValue, 'kind' | 'value'>,
    Reads<typeof SizeValue, 'fill' | 'hug'>,
    Calls<typeof SizeValue, 'fixed' | 'windowMinus'>,
];

export type SizingMembers = [
    Calls<typeof Sizing, 'avatar' | 'avatarInitials' | 'gap' | 'height' | 'hitTarget' | 'icon' | 'labelSize' | 'paddingX' | 'radioDot' | 'radius' | 'selectionBox' | 'switchHeight' | 'switchThumb' | 'switchTravel' | 'switchWidth'>,
];

export type SortAnnouncementsMembers = [
    Reads<SortAnnouncements, 'dropped' | 'droppedInto' | 'instructions' | 'moved' | 'movedInto' | 'pickedUp' | 'putBack' | 'refused'>,
];

export type SortDropMembers = [
    Reads<SortDrop, 'depth' | 'from' | 'index' | 'into' | 'to'>,
];

export type SortableMembers = [
    Reads<Sortable, 'alignSelf' | 'announcements' | 'axis' | 'bookmark' | 'child' | 'enabled' | 'globalKey' | 'gridSpan' | 'group' | 'id' | 'indent' | 'key' | 'label' | 'nests' | 'nodeKind' | 'style'>,
    Holds<Sortable, 'accepts' | 'onDropped' | 'onHovered'>,
];

export type SortableItemMembers = [
    Reads<SortableItem, 'alignSelf' | 'bookmark' | 'child' | 'depth' | 'enabled' | 'globalKey' | 'gridSpan' | 'id' | 'key' | 'name' | 'nodeKind'>,
];

export type SortableThemeMembers = [
    Reads<SortableTheme, 'copyElevation' | 'copyOpacity' | 'liftedOpacity' | 'maxLean'>,
    Calls<typeof SortableTheme, 'merge'>,
];

export type SpaceScaleMembers = [
    Reads<SpaceScale, 's1' | 's10' | 's12' | 's16' | 's2' | 's3' | 's4' | 's5' | 's6' | 's8'>,
    Calls<SpaceScale, 'of' | 'resolve'>,
    Reads<typeof SpaceScale, 'default'>,
    Calls<typeof SpaceScale, 'onGrid'>,
];

export type SpacerMembers = [
    Reads<Spacer, 'alignSelf' | 'animateChanges' | 'bookmark' | 'fixedLength' | 'flex' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
    Calls<typeof Spacer, 'fixed'>,
];

export type SpinnerMembers = [
    Reads<Spinner, 'alignSelf' | 'bookmark' | 'color' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind' | 'size'>,
];

export type SpringSpecMembers = [
    Reads<SpringSpec, 'damping' | 'mass' | 'stiffness'>,
    Reads<typeof SpringSpec, 'default'>,
];

export type StackMembers = [
    Reads<Stack, 'align' | 'alignSelf' | 'bookmark' | 'children' | 'globalKey' | 'gridSpan' | 'height' | 'key' | 'nodeKind' | 'width'>,
    Calls<Stack, 'add'>,
];

export type StatusScaleMembers = [
    Reads<StatusScale, 'critical' | 'good' | 'serious' | 'warning'>,
];

export type StyleDiffMembers = [
    Reads<StyleDiff, 'backdropBlur' | 'background' | 'borderColor' | 'borderWidth' | 'elevation' | 'foreground' | 'gradient' | 'isEmpty' | 'opacity' | 'shadows' | 'transform'>,
];

export type TableOffsetMembers = [
    Reads<TableOffset, 'across' | 'down'>,
    Reads<typeof TableOffset, 'zero'>,
];

export type TableRangeMembers = [
    Reads<TableRange, 'column' | 'columns' | 'lastColumn' | 'lastRow' | 'row' | 'rows'>,
];

export type TableScrollRequestMembers = [
    Reads<TableScrollRequest, 'offset' | 'reveal' | 'version'>,
];

export type TableSpansMembers = [
    Reads<TableSpans, 'count' | 'total'>,
    Calls<TableSpans, 'extentOf' | 'indexAt' | 'offsetOf'>,
];

export type TableThemeMembers = [
    Reads<TableTheme, 'borderColor' | 'borderWidth' | 'cellPaddingX' | 'cellPaddingY' | 'columnDropColor' | 'columnGap' | 'dataHeaderColor' | 'dataRowHeight' | 'headerFill' | 'headerIconGap' | 'headerUppercase' | 'hoverFill' | 'resizeHandleColor' | 'rowMinHeight' | 'selectionColumnWidth' | 'sortIconSize' | 'sortedHeaderColor' | 'tableHeaderColor'>,
    Calls<typeof TableTheme, 'merge'>,
];

export type TableViewCellMembers = [
    Reads<TableViewCell, 'alignSelf' | 'bookmark' | 'child' | 'column' | 'columns' | 'current' | 'glide' | 'globalKey' | 'gridSpan' | 'key' | 'mark' | 'nodeKind' | 'role' | 'row' | 'rows' | 'selected'>,
];

export type TableViewportMembers = [
    Reads<TableViewport, 'alignSelf' | 'bookmark' | 'canRequestFocus' | 'cells' | 'columns' | 'globalKey' | 'gridSpan' | 'height' | 'key' | 'label' | 'nodeKind' | 'pinnedColumns' | 'pinnedRows' | 'request' | 'role' | 'rows' | 'scroll' | 'width'>,
    Holds<TableViewport, 'onScrolled' | 'onViewportChanged'>,
    Calls<TableViewport, 'add'>,
];

export type TextMembers = [
    Reads<Text, 'align' | 'alignSelf' | 'bookmark' | 'color' | 'content' | 'excludeFromSemantics' | 'globalKey' | 'gradient' | 'gridSpan' | 'headingLevel' | 'italic' | 'key' | 'maxLines' | 'mono' | 'nodeKind' | 'plainContent' | 'role' | 'spans' | 'styleOverride' | 'tabular' | 'transition'>,
];

export type TextEditMembers = [
    Reads<TextEdit, 'end' | 'kind' | 'start' | 'text'>,
];

export type TextEditingValueMembers = [
    Reads<TextEditingValue, 'composingEnd' | 'composingStart' | 'hasComposing' | 'selectionBase' | 'selectionEnd' | 'selectionExtent' | 'selectionStart' | 'text'>,
    Calls<typeof TextEditingValue, 'collapsed'>,
];

export type TextEntryMembers = [
    Reads<TextEntry, 'alignSelf' | 'autofocus' | 'bookmark' | 'description' | 'disabled' | 'formatter' | 'globalKey' | 'gridSpan' | 'invalid' | 'key' | 'kind' | 'label' | 'lines' | 'nodeKind' | 'obscure' | 'placeholder' | 'role' | 'selectOnFocus' | 'value'>,
    Holds<TextEntry, 'onChanged' | 'onFocusChanged' | 'onSubmit'>,
];

export type TextReadingMembers = [
    Reads<TextReading, 'anchor' | 'focus' | 'text'>,
];

export type TextRunMembers = [
    Reads<TextRun, 'color' | 'content' | 'destination' | 'italic' | 'mono' | 'styleOverride' | 'weight'>,
];

export type ThemeMembers = [
    Reads<Theme, 'alignSelf' | 'bookmark' | 'child' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind' | 'value'>,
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
    Calls<typeof TransitionSpec, 'all' | 'colors' | 'of'>,
];

export type TreePlaceMembers = [
    Reads<TreePlace, 'level' | 'positionInSet' | 'sizeOfSet'>,
];

export type TypeStyleMembers = [
    Reads<TypeStyle, 'family' | 'fluid' | 'italic' | 'lineHeight' | 'maxScale' | 'mono' | 'size' | 'tracking' | 'weight'>,
    Calls<TypeStyle, 'atWindow' | 'scaledLineHeight' | 'scaledSize' | 'withFluidSize' | 'withSize'>,
    Calls<typeof TypeStyle, 'ofSize'>,
];

export type UploadMembers = [
    Reads<Upload, 'error' | 'file' | 'policy' | 'refusal' | 'result' | 'sent' | 'size' | 'state'>,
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

export type VectorMembers = [
    Reads<Vector, 'alignSelf' | 'bookmark' | 'color' | 'globalKey' | 'glyph' | 'gridSpan' | 'height' | 'key' | 'label' | 'nodeKind' | 'size'>,
];

export type VectorDrawingMembers = [
    Reads<VectorDrawing, 'aspect' | 'height' | 'isEmpty' | 'minX' | 'minY' | 'shapes' | 'viewBox' | 'width'>,
    Reads<typeof VectorDrawing, 'empty'>,
];

export type VectorGradientMembers = [
    Reads<VectorGradient, 'radius' | 'stops' | 'userSpace' | 'x1' | 'x2' | 'y1' | 'y2'>,
];

export type VectorPaintMembers = [
    Reads<VectorPaint, 'alpha' | 'color' | 'gradient' | 'isGradient' | 'kind' | 'paints'>,
    Calls<VectorPaint, 'resolve'>,
    Reads<typeof VectorPaint, 'inherit' | 'none'>,
    Calls<typeof VectorPaint, 'gradients' | 'solid'>,
];

export type VectorShapeMembers = [
    Reads<VectorShape, 'evenOdd' | 'fill' | 'hover' | 'isInput' | 'label' | 'opacity' | 'path' | 'selected' | 'stroke' | 'strokeWidth'>,
    Holds<VectorShape, 'onPressed'>,
];

export type VectorStopMembers = [
    Reads<VectorStop, 'color' | 'offset'>,
];

export type VisualNodeMembers = [
    Reads<VisualNode, 'alignSelf' | 'bookmark' | 'globalKey' | 'gridSpan' | 'key' | 'nodeKind'>,
];

export type VisualNodeExtensionsMembers = [
    Calls<typeof VisualNodeExtensions, 'centered' | 'with'>,
];

export type WebContentMembers = [
    Reads<WebContent, 'isInline' | 'value'>,
    Calls<typeof WebContent, 'document' | 'url'>,
];

export type WebFrameMembers = [
    Reads<WebFrame, 'alignSelf' | 'bookmark' | 'content' | 'cornerRadius' | 'globalKey' | 'gridSpan' | 'height' | 'key' | 'nodeKind' | 'post' | 'sandbox' | 'title' | 'width'>,
    Holds<WebFrame, 'onMessage'>,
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
