/**
 * GENERATED — do not edit. What a vocabulary record's text says that its twin does not (`value-twins.ts`).
 * Regenerate: EQ_UPDATE_RECORD_TEXT_TS=1 dotnet test eQuantic.UI.Web.Tests
 * (RecordTextTsGeneratorTests pins this file byte-for-byte against the generator).
 */
import type { EnumShape } from '../utils/enums';
import type { PrintedAs } from './value-twins';

const borderSides: EnumShape = { names: ['None', 'Top', 'End', 'Bottom', 'Start', 'All'], values: [0, 1, 2, 4, 8, 15], flags: true, digits: 8 };

const keyModifiers: EnumShape = { names: ['None', 'Shift', 'Alt', 'Command', 'Control'], values: [0, 1, 2, 4, 8], flags: true, digits: 2 };

const pointerButtons: EnumShape = { names: ['None', 'Primary', 'Secondary', 'Middle', 'Back', 'Forward'], values: [0, 1, 2, 4, 8, 16], flags: true, digits: 2 };

const styleChannels: EnumShape = { names: ['None', 'Colors', 'Opacity', 'Transform', 'Shadow', 'Filters', 'Size', 'All'], values: [0, 1, 2, 4, 8, 16, 32, 63], flags: true, digits: 2 };

/** Every member .NET prints, in its order, of each record that prints one it derives, or not in its constructor's order. */
export const printedMembers: Readonly<Record<string, string | undefined>> = {
    BoxConstraints: 'MinWidth MaxWidth MinHeight MaxHeight IsTight HasBoundedWidth HasBoundedHeight Biggest Smallest',
    ColorToken: 'Light Dark MoreLight MoreDark DiffersAtMore MediumLight MediumDark DiffersAtMedium',
    CornerRadii: 'TopLeft TopRight BottomRight BottomLeft IsZero',
    DataPalette: 'Series Sequential Diverging Other Status',
    DrawingPattern: 'PatternKind Area ClipTo Attachment Width Height Fit HorizontalRepeat VerticalRepeat Anchor Offset Artwork Tint Opacity',
    EdgeInsets: 'Start Top End Bottom Horizontal Vertical',
    FontFile: 'Italic Assembly Resource MinWeight MaxWeight',
    GridPattern: 'PatternKind Area ClipTo Attachment Color Cell LineWidth',
    ImageData: 'Bytes MimeType Width Height Name ByteCount',
    ImagePattern: 'PatternKind Area ClipTo Attachment Width Height Fit HorizontalRepeat VerticalRepeat Anchor Offset Source DarkSource',
    LinearOpacityGradient: 'GradientKind Stops Resolved Angle',
    RadialExtent: 'Kind X Y',
    RadialOpacityGradient: 'GradientKind Stops Resolved Center Extent',
    RangeValue: 'Now Min Max Number',
    Rect: 'X Y Width Height Left Top Right Bottom Center Size IsEmpty',
    ResolvedInsets: 'Start Top End Bottom Horizontal Vertical',
    ShadowSpec: 'OffsetY Blur Spread Color IsNone',
    Space: 'Step Value IsLiteral',
    StyleDiff: 'Background Foreground BorderColor BorderWidth Elevation Opacity Gradient BackdropBlur Transform Shadows IsEmpty',
    TableRange: 'Row Column Rows Columns LastRow LastColumn',
    TextEditingValue: 'Text SelectionBase SelectionExtent ComposingStart ComposingEnd SelectionStart SelectionEnd HasComposing',
    ThemeColor: 'IsNone Token Role RoleVariant Layer Opacity Under',
    TileLength: 'Value IsFraction IsAuto',
    Transform2D: 'TranslateX TranslateY RotationDegrees ScaleX ScaleY TranslateFractionX TranslateFractionY IsIdentity',
    VariantColors: 'Base OnBase Pressed Subtle OnSubtle Hover',
    VectorDrawing: 'MinX MinY Width Height Shapes ViewBox Aspect IsEmpty',
    VectorPaint: 'Kind Color Gradient Paints Alpha IsGradient',
    VectorShape: 'Path Fill Stroke StrokeWidth EvenOdd Opacity Label OnPressed Selected Hover IsInput',
    WebContent: 'Value IsInline',
};

/** What a member's type says of its text, of each member whose value does not say it. */
export const printedKinds: Readonly<Record<string, Readonly<Record<string, PrintedAs>> | undefined>> = {
    BoxStyle: { Patterns: { type: 'eQuantic.UI.Primitives.Pattern[]' }, BorderSides: borderSides, Elevation: 'int32', Shadows: { type: 'eQuantic.UI.Primitives.ShadowSpec[]' } },
    CalendarTheme: { PanelElevation: 'int32' },
    CanvasPointer: { Modifiers: keyModifiers },
    CardTheme: { Elevation: 'int32' },
    Color: { R: 'byte', G: 'byte', B: 'byte', A: 'byte' },
    ColorToken: { Light: { data: 'Color' }, Dark: { data: 'Color' }, MoreLight: { data: 'Color' }, MoreDark: { data: 'Color' }, MediumLight: { data: 'Color' }, MediumDark: { data: 'Color' } },
    ContentStyle: { MaxLines: 'int32' },
    DataPalette: { Series: { type: 'eQuantic.UI.Primitives.ColorToken[]' }, Sequential: { type: 'eQuantic.UI.Primitives.ColorToken[]' } },
    FileFilter: { Label: 'text', Extensions: { type: 'System.String[]' } },
    FontFile: { Assembly: 'text', Resource: 'text', MinWeight: 'int32', MaxWeight: 'int32' },
    FrameMessage: { Kind: 'text', Data: 'text', Origin: 'text' },
    FramePost: { Version: 'int32', Kind: 'text', Data: 'text' },
    FrameTick: { TimeMs: 'double' },
    GeoLocation: { Latitude: 'double', Longitude: 'double', AccuracyMeters: 'double' },
    IconGlyph: { Name: 'text', Path: 'text', ViewBox: 'text' },
    ImageData: { Bytes: { type: 'System.Byte[]' }, MimeType: 'text', Width: 'int32', Height: 'int32', Name: 'text', ByteCount: 'int32' },
    ImagePattern: { Source: 'text', DarkSource: 'text' },
    InputTheme: { PanelElevation: 'int32' },
    KeyChord: { Key: 'text', Modifiers: keyModifiers },
    LinearOpacityGradient: { Stops: { type: 'eQuantic.UI.Primitives.OpacityStop[]' }, Resolved: { type: 'eQuantic.UI.Primitives.OpacityStop[]' } },
    MenuTheme: { PanelElevation: 'int32' },
    ModalTheme: { DialogElevation: 'int32', BottomSheetElevation: 'int32', DrawerElevation: 'int32' },
    MotionSpec: { DurationMs: 'int32', Curve: { data: 'Curve' } },
    NavigationTheme: { ScrolledElevation: 'int32' },
    NoticeTheme: { ToastElevation: 'int32', ConsentElevation: 'int32' },
    PartDiff: { Elevation: 'int32' },
    PartStyle: { Elevation: 'int32' },
    PasskeyResult: { Credential: 'text' },
    PointerEvent: { Buttons: pointerButtons, Modifiers: keyModifiers, Pointer: 'int32', TimeMs: 'double' },
    RadialOpacityGradient: { Stops: { type: 'eQuantic.UI.Primitives.OpacityStop[]' }, Resolved: { type: 'eQuantic.UI.Primitives.OpacityStop[]' } },
    RangeValue: { Number: 'text' },
    ScrollRequest: { Version: 'int32' },
    SegmentedTheme: { ThumbElevation: 'int32' },
    SelectionControlsTheme: { SwitchThumbElevation: 'int32', SliderThumbElevation: 'int32' },
    ServerConnection: { LastEventId: 'text' },
    ServerTopicRefusal: { Topic: 'text' },
    SheetTheme: { References: { type: 'eQuantic.UI.Primitives.ColorToken[]' } },
    SortAnnouncements: { Instructions: 'text', PickedUp: 'text', Moved: 'text', MovedInto: 'text', Refused: 'text', Dropped: 'text', DroppedInto: 'text', PutBack: 'text' },
    SortDrop: { Item: 'text', From: 'text', To: 'text', Index: 'int32', Into: 'text', Depth: 'int32' },
    SortableTheme: { CopyElevation: 'int32' },
    StyleDiff: { Elevation: 'int32', Shadows: { type: 'eQuantic.UI.Primitives.ShadowSpec[]' } },
    TableOffset: { Across: 'double', Down: 'double' },
    TableRange: { Row: 'int32', Column: 'int32', Rows: 'int32', Columns: 'int32', LastRow: 'int32', LastColumn: 'int32' },
    TableScrollRequest: { Version: 'int32' },
    TextEdit: { Start: 'int32', End: 'int32', Text: 'text' },
    TextEditingValue: { Text: 'text', SelectionBase: 'int32', SelectionExtent: 'int32', ComposingStart: 'int32', ComposingEnd: 'int32', SelectionStart: 'int32', SelectionEnd: 'int32' },
    TextReading: { Text: 'text', Anchor: 'int32', Focus: 'int32' },
    TextRun: { Content: 'text', Destination: 'text' },
    TransitionSpec: { Channels: styleChannels, Easing: { data: 'Curve' } },
    TreePlace: { Level: 'int32', PositionInSet: 'int32', SizeOfSet: 'int32' },
    VectorDrawing: { Shapes: { type: 'eQuantic.UI.Primitives.VectorShape[]' }, ViewBox: 'text' },
    VectorGradient: { Stops: { type: 'eQuantic.UI.Primitives.VectorStop[]' } },
    VectorPaint: { Color: { data: 'Color' } },
    VectorShape: { Path: 'text', Label: 'text', OnPressed: { type: 'System.Action' } },
    VectorStop: { Color: { data: 'Color' } },
    WebContent: { Value: 'text' },
    ZoneAnnouncements: { Instructions: 'text', PickedUp: 'text', Moved: 'text', Refused: 'text', Dropped: 'text', PutBack: 'text' },
    ZoneDrop: { Item: 'text', From: 'text', To: 'text' },
};
