/**
 * GENERATED — do not edit. One string union per non-flags enum of the C# vocabulary
 * (eQuantic.UI.Primitives, eQuantic.UI.Code, eQuantic.UI.Sheet and eQuantic.UI.Masking), spelled as the
 * transpiler emits its members: camelCase strings.
 * Regenerate: EQ_UPDATE_ENUMS_TS=1 dotnet test eQuantic.UI.Web.Tests
 * (EnumUnionsTsGeneratorTests pins this file byte-for-byte against the generator).
 *
 * A [Flags] enum is absent by design: its members combine, so it crosses as a number.
 *
 * One table follows the unions: each FontWeight's number, which the runtime asks for by name.
 */

export type AdjustableRoleValue = 'slider' | 'tablist' | 'radiogroup' | 'separator';

export type AlignmentValue =
  'topStart' | 'topCenter' | 'topEnd' | 'centerStart' | 'center' | 'centerEnd' | 'bottomStart'
  | 'bottomCenter' | 'bottomEnd';

export type AnchorPanelRoleValue = 'none' | 'menu' | 'listbox' | 'dialog';

export type AnchorPlacementValue =
  'bottomStart' | 'bottomEnd' | 'topStart' | 'topEnd' | 'bottomCenter' | 'topCenter';

export type AnimationRepeatValue = 'none' | 'restart' | 'reverse';

export type AppIconUseValue = 'launcher' | 'small';

export type AppLifecycleStateValue = 'detached' | 'resumed' | 'inactive' | 'hidden' | 'paused';

export type BiometricResultValue =
  'succeeded' | 'failed' | 'cancelled' | 'fallbackRequested' | 'notEnrolled' | 'unavailable';

export type BorderAlignValue = 'inside' | 'center' | 'outside';

export type BorderLineValue = 'solid' | 'dashed' | 'dotted';

export type BoxAreaValue = 'border' | 'padding' | 'content';

export type BrushKindValue =
  'solid' | 'linear' | 'radial' | 'grid' | 'drawing' | 'image' | 'layered';

export type ChipKindValue = 'filter' | 'input' | 'tag';

export type CodeActionKindValue =
  'quickFix' | 'extract' | 'inline' | 'rewrite' | 'move' | 'surround' | 'source' | 'other';

export type CodeActionTriggerValue = 'invoked' | 'automatic';

export type CodeAskValue =
  'opening' | 'completion' | 'entry' | 'hover' | 'signature' | 'definitions' | 'references'
  | 'symbols' | 'folds';

export type CodeCommandValue =
  'none' | 'cursorLeft' | 'cursorLeftSelect' | 'cursorRight' | 'cursorRightSelect' | 'cursorUp'
  | 'cursorUpSelect' | 'cursorDown' | 'cursorDownSelect' | 'cursorWordLeft' | 'cursorWordLeftSelect'
  | 'cursorWordRight' | 'cursorWordRightSelect' | 'cursorLineStart' | 'cursorLineStartSelect'
  | 'cursorLineEnd' | 'cursorLineEndSelect' | 'cursorDocumentStart' | 'cursorDocumentStartSelect'
  | 'cursorDocumentEnd' | 'cursorDocumentEndSelect' | 'cursorPageUp' | 'cursorPageUpSelect'
  | 'cursorPageDown' | 'cursorPageDownSelect' | 'selectAll' | 'newLine' | 'deleteLeft'
  | 'deleteRight' | 'deleteWordLeft' | 'deleteWordRight' | 'deleteToLineStart' | 'indent'
  | 'outdent' | 'toggleLineComment' | 'undo' | 'redo' | 'copy' | 'cut' | 'paste' | 'completionShow'
  | 'completionNext' | 'completionPrevious' | 'completionNextPage' | 'completionPreviousPage'
  | 'completionAccept' | 'completionAcceptChangingText' | 'completionHide' | 'signatureHelpShow'
  | 'signatureHelpNext' | 'signatureHelpPrevious' | 'signatureHelpHide' | 'hoverShow' | 'hoverHide'
  | 'problemNext' | 'problemPrevious' | 'releaseKeyboard' | 'moveLinesUp' | 'moveLinesDown'
  | 'copyLinesUp' | 'copyLinesDown' | 'deleteLines' | 'joinLines' | 'sortLinesAscending'
  | 'sortLinesDescending' | 'insertLineAbove' | 'insertLineBelow' | 'addCursorAbove'
  | 'addCursorBelow' | 'addNextOccurrence' | 'selectAllOccurrences' | 'removeSecondaryCursors'
  | 'nextTabStop' | 'previousTabStop' | 'leaveSnippet' | 'goToLine' | 'goToSymbol' | 'navigateBack'
  | 'navigateForward' | 'goToDefinition' | 'goToDeclaration' | 'goToTypeDefinition'
  | 'goToImplementation' | 'findReferences' | 'nextReference' | 'previousReference' | 'fold'
  | 'unfold' | 'foldRecursively' | 'unfoldRecursively' | 'toggleFold' | 'foldAll' | 'unfoldAll'
  | 'find' | 'findReplace' | 'findNext' | 'findPrevious' | 'toggleFindMatchCase'
  | 'toggleFindWholeWord' | 'toggleFindRegex' | 'replaceOne' | 'replaceAll' | 'selectAllMatches'
  | 'rename' | 'showActions' | 'formatDocument' | 'formatSelection';

export type CodeCompletionKindValue =
  'text' | 'method' | 'function' | 'constructor' | 'field' | 'variable' | 'class' | 'interface'
  | 'module' | 'property' | 'enum' | 'keyword' | 'snippet' | 'file' | 'struct' | 'enumMember'
  | 'constant' | 'event' | 'operator' | 'typeParameter' | 'value' | 'unit' | 'color' | 'reference'
  | 'folder';

export type CodeCompletionTriggerValue = 'invoked' | 'typing' | 'character' | 'incomplete';

export type CodeDecorationKindValue =
  'highlight' | 'squiggle' | 'outline' | 'strike' | 'underline' | 'line' | 'dots';

export type CodeDefinitionKindValue =
  'definition' | 'declaration' | 'typeDefinition' | 'implementation';

export type CodeDiagnosticSeverityValue = 'hint' | 'information' | 'warning' | 'error';

export type CodeDirectionValue = 'backward' | 'forward';

export type CodeGoToModeValue = 'none' | 'line' | 'symbol' | 'definitions' | 'references';

export type CodeGutterKindValue =
  'none' | 'breakpoint' | 'breakpointDisabled' | 'error' | 'warning' | 'added' | 'modified'
  | 'removed' | 'currentStatement';

export type CodeInlayHintKindValue = 'type' | 'parameter';

export type CodeMotionValue =
  'character' | 'word' | 'line' | 'lineBoundary' | 'documentBoundary' | 'page';

export type CodeOccurrenceKindValue = 'text' | 'read' | 'write';

export type CodePatchLineKindValue = 'context' | 'removed' | 'added';

export type CodeReplyKindValue = 'answered' | 'lost' | 'refused' | 'tooLong' | 'busy';

export type CodeRowKindValue = 'line' | 'filler' | 'placeholder';

export type CodeSignatureTriggerValue = 'invoked' | 'character' | 'contentChange';

export type CodeSymbolKindValue =
  'file' | 'module' | 'namespace' | 'package' | 'class' | 'method' | 'property' | 'field'
  | 'constructor' | 'enum' | 'interface' | 'function' | 'variable' | 'constant' | 'string'
  | 'number' | 'boolean' | 'array' | 'object' | 'key' | 'null' | 'enumMember' | 'struct' | 'event'
  | 'operator' | 'typeParameter';

export type CodeTokenKindValue =
  'plain' | 'keyword' | 'type' | 'string' | 'number' | 'comment' | 'operator' | 'punctuation'
  | 'function' | 'attribute' | 'property' | 'constant' | 'parameter';

export type CollapseModeValue = 'parallax' | 'pin' | 'none';

export type ColorRoleValue =
  'background' | 'surface' | 'surfaceSubtle' | 'surfaceHighlight' | 'border' | 'borderStrong'
  | 'textPrimary' | 'textSecondary' | 'textMuted' | 'textInverse' | 'focusRing' | 'linkColor'
  | 'scrim' | 'selection' | 'placeholder' | 'scrollbarThumb' | 'scrollbarTrack' | 'base' | 'onBase'
  | 'pressed' | 'subtle' | 'onSubtle' | 'hover';

export type ConsentStateValue = 'unknown' | 'granted' | 'denied';

export type ContrastLevelValue = 'standard' | 'more' | 'medium';

export type CrossAlignValue = 'start' | 'center' | 'end' | 'stretch';

export type DensityValue = 'comfortable' | 'compact';

export type DeviceCapabilityValue =
  'camera' | 'microphone' | 'photoLibrary' | 'networkStatus' | 'photoLibraryAdd' | 'location'
  | 'motion' | 'biometrics' | 'contacts' | 'notifications';

export type DragAxisValue = 'vertical' | 'horizontal';

export type FileSaveOutcomeValue = 'cancelled' | 'offered' | 'saved';

export type FocusRequestKindValue = 'focus' | 'unfocus' | 'next' | 'previous' | 'direction';

export type FontWeightValue =
  'thin' | 'extraLight' | 'light' | 'regular' | 'medium' | 'semiBold' | 'bold' | 'extraBold'
  | 'black';

export type GestureArenaPhaseValue = 'open' | 'closed' | 'decided';

export type GestureDispositionValue = 'accepted' | 'rejected';

export type GradientDirectionValue =
  'toRight' | 'toBottom' | 'toBottomRight' | 'toBottomLeft' | 'toLeft' | 'toTop' | 'toTopRight'
  | 'toTopLeft';

export type GradientLineKindValue = 'direction' | 'angle' | 'between';

export type HitTestBehaviorValue = 'deferToChild' | 'opaque' | 'translucent';

export type HydratedMemberKindValue = 'field' | 'property' | 'capturedParameter' | 'backingField';

export type IconButtonKindValue = 'standard' | 'tonal' | 'filled' | 'outline';

export type IconGlyphStyleValue = 'fill' | 'stroke';

export type IconsValue =
  'search' | 'close' | 'check' | 'checkCircle' | 'info' | 'warning' | 'error' | 'person'
  | 'chevronLeft' | 'chevronRight' | 'chevronUp' | 'chevronDown' | 'mail' | 'notifications'
  | 'heart' | 'heartFilled' | 'plus' | 'minus' | 'play' | 'refresh' | 'copy' | 'table' | 'menu'
  | 'calendar' | 'clock';

export type ImageFitValue = 'contain' | 'cover' | 'stretch';

export type InsertKeyModeValue = 'default' | 'insert' | 'overwrite';

export type KeyboardConventionValue = 'standard' | 'apple';

export type LabelPlacementValue = 'above' | 'inside' | 'cutout';

export type LiveRegionUrgencyValue = 'polite' | 'assertive';

export type LoopEffectValue = 'slideX' | 'scale' | 'fade';

export type MainAlignValue = 'start' | 'center' | 'end' | 'spaceBetween';

export type MaskCaseConversionValue = 'none' | 'toLower' | 'toUpper';

export type MaskResultHintValue =
  'unknown' | 'characterEscaped' | 'noEffect' | 'sideEffect' | 'success' | 'positionOutOfRange'
  | 'nonEditPosition' | 'unavailableEditPosition' | 'promptCharNotAllowed' | 'invalidInput'
  | 'signedDigitExpected' | 'letterExpected' | 'digitExpected' | 'alphanumericCharacterExpected'
  | 'asciiCharacterExpected';

export type NavigableMoveValue =
  'previousItem' | 'nextItem' | 'previousRow' | 'nextRow' | 'previousPage' | 'nextPage'
  | 'previousSection' | 'nextSection' | 'rowStart' | 'rowEnd';

export type NavigableRoleValue = 'grid' | 'tree';

export type NetworkKindValue = 'none' | 'wifi' | 'cellular' | 'wired' | 'other';

export type OpacityGradientKindValue = 'linear' | 'radial';

export type PasskeyOutcomeValue =
  'unavailable' | 'succeeded' | 'cancelled' | 'alreadyRegistered' | 'failed';

export type PermissionStateValue =
  'notDetermined' | 'granted' | 'denied' | 'limited' | 'unavailable';

export type PointerCursorValue =
  'default' | 'pointer' | 'text' | 'notAllowed' | 'crosshair' | 'colResize' | 'rowResize';

export type PointerKindValue = 'mouse' | 'touch' | 'stylus' | 'trackpad';

export type PointerPhaseValue =
  'down' | 'move' | 'up' | 'hover' | 'exit' | 'cancel' | 'scroll' | 'panZoomStart' | 'panZoomUpdate'
  | 'panZoomEnd';

export type PresenceMotionValue = 'fade' | 'slideUp';

export type PressableRoleValue =
  'button' | 'radio' | 'checkbox' | 'switch' | 'tab' | 'menuItem' | 'option' | 'destination'
  | 'gridCell' | 'treeItem';

export type ProgressTrackValue = 'whole' | 'remaining';

export type RadialExtentKindValue =
  'farthestCorner' | 'closestSide' | 'farthestSide' | 'closestCorner' | 'fraction' | 'dp'
  | 'closestSideCircle' | 'farthestSideCircle' | 'closestCornerCircle' | 'farthestCornerCircle';

export type ScrollAlignmentValue = 'nearest' | 'start' | 'center' | 'end';

export type ScrollAxisValue = 'vertical' | 'horizontal' | 'both';

export type SegmentedOverflowValue = 'truncate' | 'wrap' | 'breakLabel';

export type SemanticCheckValue = 'off' | 'on' | 'mixed';

export type SemanticRoleValue =
  'staticText' | 'button' | 'link' | 'textField' | 'codeField' | 'slider' | 'image' | 'checkbox'
  | 'switch' | 'gridCell' | 'progressIndicator' | 'group' | 'radio' | 'tab' | 'menuItem' | 'option'
  | 'destination' | 'tabBar' | 'radioGroup' | 'comboBox' | 'dialog' | 'alertDialog' | 'table'
  | 'grid' | 'cell' | 'columnHeader' | 'rowHeader' | 'tree' | 'treeItem' | 'splitter'
  | 'editableComboBox';

export type ServerConnectionStateValue =
  'disconnected' | 'connecting' | 'connected' | 'reconnecting';

export type ServerTopicRefusalReasonValue = 'forbidden' | 'unknown' | 'limitReached' | 'failed';

export type ShapeScaleValue =
  'none' | 'extraSmall' | 'small' | 'medium' | 'large' | 'extraLarge' | 'full';

export type SheetAxisValue = 'rows' | 'cols';

export type SheetEditKindValue =
  'setCells' | 'insertRows' | 'deleteRows' | 'insertCols' | 'deleteCols' | 'resizeRow' | 'resizeCol';

export type SheetEditModeValue = 'enter' | 'edit' | 'point';

export type SheetEntryProblemValue = 'none' | 'misplaced' | 'parentheses' | 'text' | 'size';

export type SheetEntryViewValue = 'cell' | 'formulaBar';

export type SheetErrorValue =
  'none' | 'null' | 'divideByZero' | 'value' | 'reference' | 'name' | 'number' | 'notAvailable';

export type SheetMotionValue = 'cell' | 'dataEdge' | 'rowBoundary' | 'sheetBoundary';

export type SheetMoveValue = 'activeCell' | 'activeRange';

export type SheetValueKindValue = 'empty' | 'number' | 'text' | 'boolean' | 'date' | 'error';

export type SizeKindValue = 'hug' | 'fill' | 'fixed' | 'windowMinus';

export type SizeVariantValue = 'small' | 'medium' | 'large' | 'xLarge' | 'xSmall';

export type SpaceStepValue =
  'none' | 's1' | 's2' | 's3' | 's4' | 's5' | 's6' | 's8' | 's10' | 's12' | 's16';

export type TableCellRoleValue = 'cell' | 'columnHeader' | 'rowHeader';

export type TableRoleValue = 'group' | 'table' | 'grid';

export type TextAlignmentValue = 'start' | 'center' | 'end';

export type TextCommandValue = 'undo' | 'redo' | 'toggleOverwrite';

export type TextDirectionValue = 'leftToRight' | 'rightToLeft';

export type TextEditKindValue = 'typed' | 'pasted' | 'deletedBackward' | 'deletedForward';

export type TextEntryKindValue =
  'text' | 'email' | 'phone' | 'url' | 'number' | 'decimal' | 'signedNumber' | 'signedDecimal';

export type ThemeModeValue = 'light' | 'dark';

export type TileAttachmentValue = 'box' | 'window';

export type TileRepeatValue = 'repeat' | 'once' | 'spaced' | 'fitted';

export type TraversalDirectionValue = 'up' | 'right' | 'down' | 'left';

export type TraversalEdgeBehaviorValue = 'closedLoop' | 'parentScope' | 'stop';

export type TypeRoleValue =
  'display' | 'heading' | 'title' | 'bodyL' | 'bodyM' | 'label' | 'caption' | 'titleSmall'
  | 'labelSmall' | 'overline';

export type TypeScalingKindValue = 'platform' | 'linear' | 'stops';

export type UploadRefusalValue = 'format' | 'size';

export type UploadStateValue =
  'waiting' | 'sending' | 'paused' | 'completed' | 'failed' | 'cancelled';

export type VariantValue =
  'primary' | 'secondary' | 'destructive' | 'outline' | 'ghost' | 'link' | 'success' | 'warning'
  | 'info' | 'tertiary';

export type VectorPaintKindValue =
  'none' | 'inherit' | 'solid' | 'linearGradient' | 'radialGradient';

export type VectorVerbValue = 'move' | 'line' | 'cubic' | 'close';

export type WindowChromeValue = 'standard' | 'unified';

export type WindowSizeClassValue = 'compact' | 'medium' | 'expanded';

/** Each union under the name a module eqc writes imports it by: a `$` no C# type can carry. */
export type {
    AdjustableRoleValue as $AdjustableRoleValue,
    AlignmentValue as $AlignmentValue,
    AnchorPanelRoleValue as $AnchorPanelRoleValue,
    AnchorPlacementValue as $AnchorPlacementValue,
    AnimationRepeatValue as $AnimationRepeatValue,
    AppIconUseValue as $AppIconUseValue,
    AppLifecycleStateValue as $AppLifecycleStateValue,
    BiometricResultValue as $BiometricResultValue,
    BorderAlignValue as $BorderAlignValue,
    BorderLineValue as $BorderLineValue,
    BoxAreaValue as $BoxAreaValue,
    BrushKindValue as $BrushKindValue,
    ChipKindValue as $ChipKindValue,
    CodeActionKindValue as $CodeActionKindValue,
    CodeActionTriggerValue as $CodeActionTriggerValue,
    CodeAskValue as $CodeAskValue,
    CodeCommandValue as $CodeCommandValue,
    CodeCompletionKindValue as $CodeCompletionKindValue,
    CodeCompletionTriggerValue as $CodeCompletionTriggerValue,
    CodeDecorationKindValue as $CodeDecorationKindValue,
    CodeDefinitionKindValue as $CodeDefinitionKindValue,
    CodeDiagnosticSeverityValue as $CodeDiagnosticSeverityValue,
    CodeDirectionValue as $CodeDirectionValue,
    CodeGoToModeValue as $CodeGoToModeValue,
    CodeGutterKindValue as $CodeGutterKindValue,
    CodeInlayHintKindValue as $CodeInlayHintKindValue,
    CodeMotionValue as $CodeMotionValue,
    CodeOccurrenceKindValue as $CodeOccurrenceKindValue,
    CodePatchLineKindValue as $CodePatchLineKindValue,
    CodeReplyKindValue as $CodeReplyKindValue,
    CodeRowKindValue as $CodeRowKindValue,
    CodeSignatureTriggerValue as $CodeSignatureTriggerValue,
    CodeSymbolKindValue as $CodeSymbolKindValue,
    CodeTokenKindValue as $CodeTokenKindValue,
    CollapseModeValue as $CollapseModeValue,
    ColorRoleValue as $ColorRoleValue,
    ConsentStateValue as $ConsentStateValue,
    ContrastLevelValue as $ContrastLevelValue,
    CrossAlignValue as $CrossAlignValue,
    DensityValue as $DensityValue,
    DeviceCapabilityValue as $DeviceCapabilityValue,
    DragAxisValue as $DragAxisValue,
    FileSaveOutcomeValue as $FileSaveOutcomeValue,
    FocusRequestKindValue as $FocusRequestKindValue,
    FontWeightValue as $FontWeightValue,
    GestureArenaPhaseValue as $GestureArenaPhaseValue,
    GestureDispositionValue as $GestureDispositionValue,
    GradientDirectionValue as $GradientDirectionValue,
    GradientLineKindValue as $GradientLineKindValue,
    HitTestBehaviorValue as $HitTestBehaviorValue,
    HydratedMemberKindValue as $HydratedMemberKindValue,
    IconButtonKindValue as $IconButtonKindValue,
    IconGlyphStyleValue as $IconGlyphStyleValue,
    IconsValue as $IconsValue,
    ImageFitValue as $ImageFitValue,
    InsertKeyModeValue as $InsertKeyModeValue,
    KeyboardConventionValue as $KeyboardConventionValue,
    LabelPlacementValue as $LabelPlacementValue,
    LiveRegionUrgencyValue as $LiveRegionUrgencyValue,
    LoopEffectValue as $LoopEffectValue,
    MainAlignValue as $MainAlignValue,
    MaskCaseConversionValue as $MaskCaseConversionValue,
    MaskResultHintValue as $MaskResultHintValue,
    NavigableMoveValue as $NavigableMoveValue,
    NavigableRoleValue as $NavigableRoleValue,
    NetworkKindValue as $NetworkKindValue,
    OpacityGradientKindValue as $OpacityGradientKindValue,
    PasskeyOutcomeValue as $PasskeyOutcomeValue,
    PermissionStateValue as $PermissionStateValue,
    PointerCursorValue as $PointerCursorValue,
    PointerKindValue as $PointerKindValue,
    PointerPhaseValue as $PointerPhaseValue,
    PresenceMotionValue as $PresenceMotionValue,
    PressableRoleValue as $PressableRoleValue,
    ProgressTrackValue as $ProgressTrackValue,
    RadialExtentKindValue as $RadialExtentKindValue,
    ScrollAlignmentValue as $ScrollAlignmentValue,
    ScrollAxisValue as $ScrollAxisValue,
    SegmentedOverflowValue as $SegmentedOverflowValue,
    SemanticCheckValue as $SemanticCheckValue,
    SemanticRoleValue as $SemanticRoleValue,
    ServerConnectionStateValue as $ServerConnectionStateValue,
    ServerTopicRefusalReasonValue as $ServerTopicRefusalReasonValue,
    ShapeScaleValue as $ShapeScaleValue,
    SheetAxisValue as $SheetAxisValue,
    SheetEditKindValue as $SheetEditKindValue,
    SheetEditModeValue as $SheetEditModeValue,
    SheetEntryProblemValue as $SheetEntryProblemValue,
    SheetEntryViewValue as $SheetEntryViewValue,
    SheetErrorValue as $SheetErrorValue,
    SheetMotionValue as $SheetMotionValue,
    SheetMoveValue as $SheetMoveValue,
    SheetValueKindValue as $SheetValueKindValue,
    SizeKindValue as $SizeKindValue,
    SizeVariantValue as $SizeVariantValue,
    SpaceStepValue as $SpaceStepValue,
    TableCellRoleValue as $TableCellRoleValue,
    TableRoleValue as $TableRoleValue,
    TextAlignmentValue as $TextAlignmentValue,
    TextCommandValue as $TextCommandValue,
    TextDirectionValue as $TextDirectionValue,
    TextEditKindValue as $TextEditKindValue,
    TextEntryKindValue as $TextEntryKindValue,
    ThemeModeValue as $ThemeModeValue,
    TileAttachmentValue as $TileAttachmentValue,
    TileRepeatValue as $TileRepeatValue,
    TraversalDirectionValue as $TraversalDirectionValue,
    TraversalEdgeBehaviorValue as $TraversalEdgeBehaviorValue,
    TypeRoleValue as $TypeRoleValue,
    TypeScalingKindValue as $TypeScalingKindValue,
    UploadRefusalValue as $UploadRefusalValue,
    UploadStateValue as $UploadStateValue,
    VariantValue as $VariantValue,
    VectorPaintKindValue as $VectorPaintKindValue,
    VectorVerbValue as $VectorVerbValue,
    WindowChromeValue as $WindowChromeValue,
    WindowSizeClassValue as $WindowSizeClassValue,
};

/** Each weight's number, its OpenType weight class, keyed by the name the transpiler emits. */
export const FontWeightNumbers: Readonly<Record<FontWeightValue, number>> = {
    thin: 100,
    extraLight: 200,
    light: 300,
    regular: 400,
    medium: 500,
    semiBold: 600,
    bold: 700,
    extraBold: 800,
    black: 900,
};
