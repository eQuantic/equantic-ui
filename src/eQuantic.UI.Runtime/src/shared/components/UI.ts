import { $AdjustableRoleValue, $AlignmentValue, $AnchorPlacementValue, $CrossAlignValue, $DragAxisValue, $eq, $HitTestBehaviorValue, $IconsValue, $ImageFitValue, $LiveRegionUrgencyValue, $LoopEffectValue, $MainAlignValue, $NavigableMoveValue, $NavigableRoleValue, $PresenceMotionValue, $PressableRoleValue, $ScrollAxisValue, $SizeVariantValue, $TableCellRoleValue, $TableRoleValue, $TextAlignmentValue, $TextDirectionValue, $TextEntryKindValue, $TypeRoleValue, $VariantValue, AdaptiveNode, Adjustable, Anchored, AppBar, Avatar, Badge, BadgeTheme, Banner, BottomNavigation, BottomSheet, Box, BoxConstraints, BoxStyle, Breadcrumb, Button, ButtonTheme, Calendar, CalendarTheme, CameraPreview, Canvas, CanvasPointer, Card, CardTheme, Checkbox, Chip, ChipTheme, CodeSurface, ColorToken, Column, ConstrainedBox, ContextMenu, ContextRequest, ContextTarget, CookieConsent, CornerRadii, Crumb, CultureOption, CultureSwitcher, Currency, CustomMultiChildLayout, CustomScrollView, CustomSingleChildLayout, DateOnly, DatePicker, DateTime, DateTimePicker, DescriptionPart, Dialog, DialogAction, Directionality, Divider, DragDismiss, Draggable, DragItem, Drawer, Drawing, DropTarget, DropZone, EdgeInsets, EmptyState, ExcludeSemantics, FileUpload, Flexible, FrameMessage, FramePost, GestureRecognizerFactory, Grid, GridTrack, Group, Hoverable, Icon, IconButton, IconButtonTheme, IconGlyph, Image, InFlow, InputTheme, InView, KeyChord, LabelPart, LayoutBuilder, LayoutId, Link, ListDetail, Listener, ListItem, ListTheme, ListView, LiveRegion, LoopMotion, Markdown, Menu, MenuItem, MenuTheme, MergeSemantics, Mermaid, ModalTheme, MoneyInput, MultiChildLayoutDelegate, Navigable, NavigationRail, NavigationTheme, NavItem, NoticeTheme, NumberInput, OpacityGradient, OpacityMask, OptionGroup, Overlay, PageIndicator, Pagination, PickedFile, Pinned, PointerEvent, Popover, Positioned, Presence, Pressable, Progress, ProgressBar, ProgressTheme, RadioGroup, RangeValue, RawGestureDetector, Row, SafeArea, ScrollView, SdkStrings, SearchField, SegmentedControl, SegmentedTheme, Select, SelectionControlsTheme, Semantics, SheetSurface, Shortcut, Simulated, SingleChildLayoutDelegate, Size, SizeValue, Skeleton, Slider, Sliver, Sortable, SortableItem, SortableTheme, SortAnnouncements, SortDrop, Spacer, Spinner, Stack, Stepper, Switch, TableOffset, TableRange, TableScroll, TableScrollRequest, TableSpans, TableView, TableViewCell, TableViewport, Tabs, Text, TextEntry, TextInput, TimeOnly, TimePicker, Toast, Tooltip, TreeEditRequest, TreeMove, TreeNode, TreeReloadRequest, TreeRowState, TreeView, TypeStyle, UploadedFile, UploadPolicy, Vector, VectorDrawing, VisualNode, WebContent, WebFrame, ZoneAnnouncements, ZoneDrop } from "../runtime-exports";

export class UI {
    static column(gap: number = 0, main: $MainAlignValue = 'start', cross: $CrossAlignValue = 'stretch', wrap: boolean = false, runGap: number | null = null, padding: EdgeInsets | null = null, width?: SizeValue, height?: SizeValue, children: VisualNode[] | null = null) {
        let node = new Column(gap, main, cross, wrap, runGap, padding, { width: width, height: height });
        if (children != null) for (const child of children) node.add(child);
        return node;
    }

    static inView(child: VisualNode, onChanged: (bool: boolean) => void) {
        return new InView(child, onChanged);
    }

    static inFlow(child: VisualNode) {
        return new InFlow(child);
    }

    static directionality(direction: $TextDirectionValue, child: VisualNode) {
        return new Directionality(direction, child);
    }

    static simulated(state: number, child: VisualNode) {
        return new Simulated(state, child);
    }

    static opacityMask(gradient: OpacityGradient, child: VisualNode) {
        return new OpacityMask(gradient, child);
    }

    static row(gap: number = 0, main: $MainAlignValue = 'start', cross: $CrossAlignValue = 'center', wrap: boolean = false, runGap: number | null = null, padding: EdgeInsets | null = null, width?: SizeValue, height?: SizeValue, children: VisualNode[] | null = null) {
        let node = new Row(gap, main, cross, wrap, runGap, padding, { width: width, height: height });
        if (children != null) for (const child of children) node.add(child);
        return node;
    }

    static grid(columns: GridTrack[], gap: number = 0, rowGap: number | null = null, width?: SizeValue, height?: SizeValue, children: VisualNode[] | null = null) {
        let node = new Grid(columns, gap, rowGap, { width: width, height: height });
        if (children != null) for (const child of children) node.add(child);
        return node;
    }

    static canvas(draw: (iCanvasPainter: any) => void, width?: SizeValue, height?: SizeValue, onPointerDown: ((canvasPointer: CanvasPointer) => void) | null = null, onPointerMove: ((canvasPointer: CanvasPointer) => void) | null = null, onPointerUp: ((canvasPointer: CanvasPointer) => void) | null = null, onPointerLeave: (() => void) | null = null, label: string | null = null) {
        return new Canvas(draw, width, height, { onPointerDown: onPointerDown, onPointerMove: onPointerMove, onPointerUp: onPointerUp, onPointerLeave: onPointerLeave, label: label });
    }

    static stack(align: $AlignmentValue = 'topStart', width?: SizeValue, height?: SizeValue, children: VisualNode[] | null = null) {
        let node = new Stack(align, { width: width, height: height });
        if (children != null) for (const child of children) node.add(child);
        return node;
    }

    static box(style?: BoxStyle, child: VisualNode | null = null) {
        return new Box(style, child);
    }

    static constrainedBox(constraints: BoxConstraints, child: VisualNode) {
        return new ConstrainedBox(constraints, child);
    }

    static text(content: string, role: $TypeRoleValue | null = null, color: ColorToken | null = null, maxLines: number | null = null, align: $TextAlignmentValue | null = null, mono: boolean = false, tabular: boolean = false, styleOverride: TypeStyle | null = null, headingLevel: number = 0) {
        return new Text(content, role, color, maxLines, align, mono, tabular, styleOverride, headingLevel);
    }

    static textEntry(value: string, onChanged: ((string: string) => void) | null = null, label: string | null = null, placeholder: string | null = null, disabled: boolean = false, obscure: boolean = false, description: string | null = null, invalid: boolean = false, onSubmit: (() => void) | null = null, onFocusChanged: ((bool: boolean) => void) | null = null, kind: $TextEntryKindValue = 'text', formatter: any = null, role: $TypeRoleValue = 'bodyL', autofocus: boolean = false, selectOnFocus: boolean = false, lines: number = 1) {
        return new TextEntry(value, onChanged, label, placeholder, disabled, obscure, description, invalid, onSubmit, onFocusChanged, kind, formatter, role, autofocus, selectOnFocus, lines);
    }

    static pressable(child: VisualNode, onPressed: (() => void) | null = null, label: string | null = null, selected: boolean | null = null, disabled: boolean = false, expanded: boolean | null = null, role: $PressableRoleValue = 'button', canRequestFocus: boolean = true) {
        return new Pressable(child, onPressed, { label: label, selected: selected, disabled: disabled, expanded: expanded, role: role, canRequestFocus: canRequestFocus });
    }

    static link(destination: string, child: VisualNode, label: string | null = null, current: boolean = false, opensBeside: boolean = false) {
        return new Link(destination, child, { label: label, current: current, opensBeside: opensBeside });
    }

    static icon(glyph: IconGlyph, size: number | null = null, color: ColorToken | null = null, label: string | null = null) {
        return new Icon(glyph, size, color, label);
    }

    static vector(glyph: IconGlyph, size: number, color: ColorToken | null = null, label: string | null = null, height: number = 0) {
        return new Vector(glyph, size, color, label, height);
    }

    static drawing(artwork: VectorDrawing, width: SizeValue, height: number = 0, tint: ColorToken | null = null, label: string | null = null) {
        return new Drawing(artwork, width, height, tint, label);
    }

    static image(source: string, width: number, height: number, fit: $ImageFitValue = 'cover', label: string = '') {
        return new Image(source, width, height, fit, label);
    }

    static spinner(size: number = 20, color: ColorToken | null = null) {
        return new Spinner(size, color);
    }

    static flexible(child: VisualNode, flex: number = 1, basis: number = 0, shrink: number = 1) {
        return new Flexible(child, flex, basis, shrink);
    }

    static spacer(flex: number = 1) {
        return new Spacer(flex);
    }

    static gap(dp: number) {
        return Spacer.fixed(dp);
    }

    static positioned(child: VisualNode, top: number | null = null, end: number | null = null, bottom: number | null = null, start: number | null = null, topFraction: number | null = null, endFraction: number | null = null, bottomFraction: number | null = null, startFraction: number | null = null, shiftX: number = 0, shiftY: number = 0) {
        return new Positioned(child, top, end, bottom, start, { topFraction: topFraction, endFraction: endFraction, bottomFraction: bottomFraction, startFraction: startFraction, shiftX: shiftX, shiftY: shiftY });
    }

    static scrollView(child: VisualNode, axis: $ScrollAxisValue = 'vertical', width?: SizeValue, height?: SizeValue) {
        return new ScrollView(child, axis, { width: width, height: height });
    }

    static tableViewport(rows: TableSpans, columns: TableSpans, scroll: any, pinnedRows: number = 0, pinnedColumns: number = 0, width?: SizeValue, height?: SizeValue, request: TableScrollRequest | null = null, onScrolled: ((tableOffset: TableOffset) => void) | null = null, onViewportChanged: ((size: Size) => void) | null = null, label: string | null = null, canRequestFocus: boolean = true, role: $TableRoleValue = 'group', children: VisualNode[] | null = null) {
        let node = new TableViewport(rows, columns, scroll, { pinnedRows: pinnedRows, pinnedColumns: pinnedColumns, width: width, height: height, request: request, onScrolled: onScrolled, onViewportChanged: onViewportChanged, label: label, canRequestFocus: canRequestFocus, role: role });
        if (children != null) for (const child of children) node.add((($as: any) => $as instanceof TableViewCell ? $as : null)(child) ?? $eq.exceptions.raise($eq.exceptions.create(['System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A table viewport places TableViewCells, and nothing else.', { paramName: 'children' })));
        return node;
    }

    static tableViewCell(row: number, column: number, child: VisualNode, mark: boolean = false, rows: number = 1, columns: number = 1, role: $TableCellRoleValue = 'cell', selected: boolean = false, current: boolean = false) {
        return new TableViewCell(row, column, child, mark, { rows: rows, columns: columns, role: role, selected: selected, current: current });
    }

    static safeArea(child: VisualNode, edges: number = 15) {
        return new SafeArea(child, edges);
    }

    static pinned(child: VisualNode, offset: number = 0) {
        return new Pinned(child, offset);
    }

    static overlay(child: VisualNode) {
        return new Overlay(child);
    }

    static anchored(anchor: VisualNode, panel: VisualNode) {
        return new Anchored(anchor, panel);
    }

    static hoverable(child: VisualNode, onChanged: (bool: boolean) => void) {
        return new Hoverable(child, onChanged);
    }

    static presence(child: VisualNode, enter: $PresenceMotionValue = 'fade') {
        return new Presence(child, enter);
    }

    static draggable(child: VisualNode, onReleased: ((float: number) => void) | null = null) {
        return new Draggable(child, onReleased);
    }

    static dragDismiss(child: VisualNode, onDismiss: (() => void) | null = null) {
        return new DragDismiss(child, onDismiss);
    }

    static progress(child: VisualNode, label: string = '', value: RangeValue | null = null, valueText: string | null = null) {
        return new Progress(child, { label: label, value: value, valueText: valueText });
    }

    static liveRegion(child: VisualNode, urgency: $LiveRegionUrgencyValue = 'polite', label: string = '') {
        return new LiveRegion(child, { urgency: urgency, label: label });
    }

    static group(child: VisualNode, label: string = '') {
        return new Group(child, { label: label });
    }

    static mergeSemantics(child: VisualNode, headingLevel: number | null = null) {
        return new MergeSemantics(child, headingLevel);
    }

    static excludeSemantics(child: VisualNode, excluding: boolean = true) {
        return new ExcludeSemantics(child, { excluding: excluding });
    }

    static labelPart(child: VisualNode, namesContainer: boolean = false) {
        return new LabelPart(child, namesContainer);
    }

    static descriptionPart(child: VisualNode) {
        return new DescriptionPart(child);
    }

    static semantics(child: VisualNode, label: string = '') {
        return new Semantics(child, { label: label });
    }

    static adjustable(child: VisualNode, onAdjust: (int: number) => void, value: RangeValue | null = null, role: $AdjustableRoleValue = 'slider', valueText: string | null = null, axis: $DragAxisValue = 'horizontal') {
        return new Adjustable(child, onAdjust, { value: value, role: role, valueText: valueText, axis: axis });
    }

    static navigable(onMove: (navigableMove: $NavigableMoveValue) => void, rows: VisualNode[], label: string = '', role: $NavigableRoleValue = 'grid', hasHeaderRow: boolean = false, activeCell: [number, number] | null = null) {
        return new Navigable(onMove, rows, { label: label, role: role, hasHeaderRow: hasHeaderRow, activeCell: activeCell });
    }

    static shortcut(child: VisualNode, chord: KeyChord, onPressed: () => void, focusScoped: boolean = false, enabled: boolean = true) {
        return new Shortcut(child, chord, onPressed, focusScoped, enabled);
    }

    static adaptiveNode(compact: VisualNode, medium: VisualNode | null = null, expanded: VisualNode | null = null) {
        return new AdaptiveNode(compact, medium, expanded);
    }

    static layoutBuilder(builder: (value: BoxConstraints) => VisualNode) {
        return new LayoutBuilder(builder);
    }

    static customMultiChildLayout(layoutDelegate: MultiChildLayoutDelegate, children: VisualNode[] | null = null) {
        let node = new CustomMultiChildLayout(layoutDelegate);
        if (children != null) for (const child of children) node.add(child);
        return node;
    }

    static layoutId(id: any, child: VisualNode) {
        return new LayoutId(id, child);
    }

    static customSingleChildLayout(layoutDelegate: SingleChildLayoutDelegate, child: VisualNode) {
        return new CustomSingleChildLayout(layoutDelegate, child);
    }

    static cameraPreview(session: any, width: number, height: number, cornerRadius?: CornerRadii, label: string = '') {
        return new CameraPreview(session, width, height, { cornerRadius: cornerRadius, label: label });
    }

    static loopMotion(child: VisualNode, effect: $LoopEffectValue, fromX: number, toX: number, durationMs: number, hideAtRest: boolean = false) {
        return new LoopMotion(child, effect, fromX, toX, durationMs, { hideAtRest: hideAtRest });
    }

    static codeSurface(child: VisualNode, model: any, onChanged: (() => void) | null = null, label: string | null = null, autofocus: boolean = false) {
        return new CodeSurface(child, model, { onChanged: onChanged, label: label, autofocus: autofocus });
    }

    static sheetSurface(child: VisualNode, model: any, onChanged: (() => void) | null = null, label: string | null = null) {
        return new SheetSurface(child, model, { onChanged: onChanged, label: label });
    }

    static webFrame(content: WebContent, title: string, sandbox: number = 1, cornerRadius?: CornerRadii, onMessage: ((frameMessage: FrameMessage) => void) | null = null, post: FramePost | null = null) {
        return new WebFrame(content, title, { sandbox: sandbox, cornerRadius: cornerRadius, onMessage: onMessage, post: post });
    }

    static button(child: VisualNode, variant: $VariantValue = 'primary', size: $SizeVariantValue = 'medium', onPressed: (() => void) | null = null, style: ButtonTheme | null = null) {
        return new Button(child, variant, size, onPressed, style);
    }

    static cookieConsent(policyHref: string | null = null, title: VisualNode | null = null, content: VisualNode | null = null, accept: VisualNode | null = null, reject: VisualNode | null = null, policy: VisualNode | null = null, style: NoticeTheme | null = null) {
        return new CookieConsent(policyHref, title, content, accept, reject, policy, style);
    }

    static card(child: VisualNode, kind: string = 'elevated', style: CardTheme | null = null) {
        return new Card(child, kind, style);
    }

    static chip(child: VisualNode, kind: string = 'filter', selected: boolean = false, onPressed: (() => void) | null = null, onRemove: (() => void) | null = null, avatar: VisualNode | null = null, style: ChipTheme | null = null) {
        return new Chip(child, kind, selected, onPressed, onRemove, avatar, style);
    }

    static badge(count: number = 0, max: number = 99, variant: $VariantValue = 'destructive', style: BadgeTheme | null = null) {
        return new Badge(count, max, variant, style);
    }

    static dotBadge(variant: $VariantValue = 'destructive') {
        return Badge.asDot(variant);
    }

    static avatar(child: VisualNode | null = null, size: $SizeVariantValue = 'medium', name: string | null = null, style: BadgeTheme | null = null) {
        return new Avatar(child, size, name, style);
    }

    static banner(status: $VariantValue, title: VisualNode, content: VisualNode | null = null, style: NoticeTheme | null = null) {
        return new Banner(status, title, content, style);
    }

    static checkbox(checked: boolean, onChanged: (() => void) | null = null, title: VisualNode | null = null, style: SelectionControlsTheme | null = null, disabled: boolean = false) {
        return new Checkbox(checked, onChanged, title, style, { disabled: disabled });
    }

    static radioGroup(options: string[], selected: number, onChanged: ((int: number) => void) | null = null, title: VisualNode | null = null, optionBuilder: ((value: number) => VisualNode) | null = null, style: SelectionControlsTheme | null = null, disabled: boolean = false) {
        return new RadioGroup(options, selected, onChanged, title, optionBuilder, style, { disabled: disabled });
    }

    static switch(on: boolean, onChanged: (() => void) | null = null, style: SelectionControlsTheme | null = null, label: string | null = null, disabled: boolean = false) {
        return new Switch(on, onChanged, style, { label: label, disabled: disabled });
    }

    static slider(value: number, onChanged: ((float: number) => void) | null = null, style: SelectionControlsTheme | null = null, min: number = 0, max: number = 1, step: number = 0, label: string = '', valueText: string | null = null, disabled: boolean = false, variant: $VariantValue = 'primary') {
        return new Slider(value, onChanged, style, { min: min, max: max, step: step, label: label, valueText: valueText, disabled: disabled, variant: variant });
    }

    static stepper(value: number, onChanged: ((int: number) => void) | null = null, style: SegmentedTheme | null = null) {
        return new Stepper(value, onChanged, style);
    }

    static moneyInput(amount: bigint | null, onChanged: ((long: bigint | null) => void) | null, title: VisualNode | null, currency: Currency, min: bigint | null = null, max: bigint | null = null, placeholder: string | null = null, helper: VisualNode | null = null, error: VisualNode | null = null, size: $SizeVariantValue = 'large', style: InputTheme | null = null, semanticLabel: string | null = null, disabled: boolean = false) {
        return new MoneyInput(amount, onChanged, title, currency, min, max, placeholder, helper, error, size, style, semanticLabel, disabled);
    }

    static numberInput(value: number | null, onChanged: ((int: number | null) => void) | null, title: VisualNode | null, unit: string = '', min: number | null = null, max: number | null = null, placeholder: string | null = null, helper: VisualNode | null = null, error: VisualNode | null = null, size: $SizeVariantValue = 'large', style: InputTheme | null = null, semanticLabel: string | null = null, disabled: boolean = false) {
        return new NumberInput(value, onChanged, title, unit, min, max, placeholder, helper, error, size, style, semanticLabel, disabled);
    }

    static datePicker(selected: DateOnly | null = null, onChanged: ((dateOnly: DateOnly) => void) | null = null, min: DateOnly | null = null, max: DateOnly | null = null, title: VisualNode | null = null, style: InputTheme | null = null, calendarStyle: CalendarTheme | null = null, firstDayOfWeek: string | null = null, semanticLabel: string | null = null, titleHidden: boolean = false) {
        return new DatePicker(selected, onChanged, min, max, title, style, calendarStyle, firstDayOfWeek, semanticLabel, { titleHidden: titleHidden });
    }

    static timePicker(selected: TimeOnly | null = null, onChanged: ((timeOnly: TimeOnly) => void) | null = null, stepMinutes: number = 30, min: TimeOnly | null = null, max: TimeOnly | null = null, title: VisualNode | null = null, style: InputTheme | null = null, semanticLabel: string | null = null) {
        return new TimePicker(selected, onChanged, stepMinutes, min, max, title, style, semanticLabel);
    }

    static dateTimePicker(selected: DateTime | null = null, onChanged: ((dateTime: DateTime) => void) | null = null, min: DateTime | null = null, max: DateTime | null = null, stepMinutes: number = 30, dateTitle: VisualNode | null = null, timeTitle: VisualNode | null = null, style: InputTheme | null = null, calendarStyle: CalendarTheme | null = null, firstDayOfWeek: string | null = null, dateSemanticLabel: string | null = null, timeSemanticLabel: string | null = null, titleHidden: boolean = false) {
        return new DateTimePicker(selected, onChanged, min, max, stepMinutes, dateTitle, timeTitle, style, calendarStyle, firstDayOfWeek, dateSemanticLabel, timeSemanticLabel, { titleHidden: titleHidden });
    }

    static calendar(selected: DateOnly | null = null, onChanged: ((dateOnly: DateOnly) => void) | null = null, min: DateOnly | null = null, max: DateOnly | null = null, style: CalendarTheme | null = null, firstDayOfWeek: string | null = null) {
        return new Calendar(selected, onChanged, min, max, style, firstDayOfWeek);
    }

    static select(options: string[] | null = null, selectedIndex: number = -1, onChanged: ((int: number) => void) | null = null, hint: VisualNode | null = null, groups: OptionGroup[] | null = null, style: InputTheme | null = null, optionBuilder: ((value: number) => VisualNode) | null = null, title: VisualNode | null = null, semanticLabel: string | null = null, titleHidden: boolean = false) {
        return new Select(options, selectedIndex, onChanged, hint, groups, style, optionBuilder, title, semanticLabel, { titleHidden: titleHidden });
    }

    static textInput(value: string, onChanged: ((string: string) => void) | null = null, title: VisualNode | null = null, placeholder: string | null = null, helper: VisualNode | null = null, error: VisualNode | null = null, leading: $IconsValue | null = null, size: $SizeVariantValue = 'large', trailing: VisualNode | null = null, kind: $TextEntryKindValue = 'text', prefix: string | null = null, suffix: string | null = null, style: InputTheme | null = null, semanticLabel: string | null = null, disabled: boolean = false, autofocus: boolean = false, obscure: boolean = false, onFocusChanged: ((bool: boolean) => void) | null = null, formatter: any = null, titleHidden: boolean = false) {
        return new TextInput(value, onChanged, title, placeholder, helper, error, leading, size, trailing, kind, prefix, suffix, style, semanticLabel, disabled, autofocus, obscure, onFocusChanged, { titleHidden: titleHidden, formatter: formatter });
    }

    static searchField(query: string, onChanged: ((string: string) => void) | null = null, placeholder: string | null = null, onSubmit: (() => void) | null = null, style: InputTheme | null = null) {
        return new SearchField(query, onChanged, placeholder, onSubmit, style);
    }

    static progressBar(value: number | null = null, variant: $VariantValue = 'primary', style: ProgressTheme | null = null, label: string = '', valueText: string | null = null, prominent: boolean = false) {
        return new ProgressBar(value, variant, style, { label: label, valueText: valueText, prominent: prominent });
    }

    static divider(inset: string = 'none', axis: string = 'horizontal', style: ListTheme | null = null) {
        return new Divider(inset, axis, style);
    }

    static markdown(source: string) {
        return new Markdown(source);
    }

    static mermaid(source: string) {
        return new Mermaid(source);
    }

    static cultureSwitcher(options: CultureOption[], style: SegmentedTheme | null = null) {
        return new CultureSwitcher(options, style);
    }

    static iconButton(glyph: Icon, label: string, kind: string = 'standard', size: $SizeVariantValue = 'medium', onPressed: (() => void) | null = null, style: IconButtonTheme | null = null) {
        return new IconButton(glyph, label, kind, size, onPressed, style);
    }

    static emptyState(icon: VisualNode, title: VisualNode, content: VisualNode | null = null, style: BadgeTheme | null = null) {
        return new EmptyState(icon, title, content, style);
    }

    static segmentedControl(segments: string[], selectedIndex: number, onChanged: ((int: number) => void) | null = null, style: SegmentedTheme | null = null, segmentBuilder: ((value: number) => VisualNode) | null = null, stretch: boolean = true) {
        return new SegmentedControl(segments, selectedIndex, onChanged, style, segmentBuilder, { stretch: stretch });
    }

    static tabs(labels: string[], selected: number, onSelect: ((int: number) => void) | null = null, style: NavigationTheme | null = null, tabBuilder: ((value: number) => VisualNode) | null = null) {
        return new Tabs(labels, selected, onSelect, style, tabBuilder);
    }

    static bottomNavigation(items: NavItem[], selected: number, onSelect: ((int: number) => void) | null = null, style: NavigationTheme | null = null, destinationBuilder: ((value: number) => VisualNode) | null = null) {
        return new BottomNavigation(items, selected, onSelect, style, destinationBuilder);
    }

    static navigationRail(items: NavItem[], selected: number, onSelect: ((int: number) => void) | null = null, style: NavigationTheme | null = null, destinationBuilder: ((value: number) => VisualNode) | null = null, leading: VisualNode | null = null) {
        return new NavigationRail(items, selected, onSelect, style, destinationBuilder, leading);
    }

    static drawer(content: VisualNode, open: boolean, onDismiss: (() => void) | null = null, style: ModalTheme | null = null) {
        return new Drawer(content, open, onDismiss, style);
    }

    static appBar(title: VisualNode, leading: VisualNode | null = null, actions: VisualNode[] | null = null, style: NavigationTheme | null = null) {
        return new AppBar(title, leading, actions, style);
    }

    static breadcrumb(crumbs: Crumb[], style: NavigationTheme | null = null, crumbBuilder: ((value: number) => VisualNode) | null = null) {
        return new Breadcrumb(crumbs, style, crumbBuilder);
    }

    static pagination(pageCount: number, currentPage: number, onChanged: ((int: number) => void) | null = null, style: NavigationTheme | null = null) {
        return new Pagination(pageCount, currentPage, onChanged, style);
    }

    static pageIndicator(count: number, currentIndex: number, onSelected: ((int: number) => void) | null = null, style: NavigationTheme | null = null) {
        return new PageIndicator(count, currentIndex, onSelected, style);
    }

    static listItem(title: VisualNode, subtitle: VisualNode | null = null, onPressed: (() => void) | null = null, style: ListTheme | null = null) {
        return new ListItem(title, subtitle, onPressed, style);
    }

    static listView(count: number, itemExtent: number, itemBuilder: (value: number) => VisualNode, width?: SizeValue, height?: SizeValue) {
        return new ListView(count, itemExtent, itemBuilder, { width: width, height: height });
    }

    static customScrollView(slivers: Sliver[], width?: SizeValue, height?: SizeValue, cacheExtent: number = 250) {
        return new CustomScrollView(slivers, { width: width, height: height, cacheExtent: cacheExtent });
    }

    static treeView(roots: TreeNode[], selectedKey: string | null = null, onPressed: ((treeNode: TreeNode) => void) | null = null, style: ListTheme | null = null, loadChildren: ((value: TreeNode) => TreeNode[]) | null = null, onToggled: ((arg1: TreeNode, arg2: boolean) => void) | null = null, expandedKeys: string[] | null = null, revealPath: string[] | null = null, label: string = '', height: SizeValue | null = null, rowBuilder: ((value: TreeRowState) => VisualNode) | null = null, onRenamed: ((arg1: TreeNode, arg2: string) => void) | null = null, onCreated: ((arg1: TreeNode, arg2: string) => void) | null = null, edit: TreeEditRequest | null = null, reload: TreeReloadRequest | null = null, busyKeys: string[] | null = null, menuBuilder: ((value: TreeNode) => MenuItem[]) | null = null, onMenuSelect: ((arg1: TreeNode, arg2: number) => void) | null = null, onMoved: ((value: TreeMove) => void) | null = null, canMove: ((value: TreeMove) => boolean) | null = null) {
        return new TreeView(roots, selectedKey, onPressed, style, { loadChildren: loadChildren, onToggled: onToggled, expandedKeys: expandedKeys, revealPath: revealPath, label: label, height: height, rowBuilder: rowBuilder, onRenamed: onRenamed, onCreated: onCreated, edit: edit, reload: reload, busyKeys: busyKeys, menuBuilder: menuBuilder, onMenuSelect: onMenuSelect, onMoved: onMoved, canMove: canMove });
    }

    static listDetail(list: () => VisualNode, detail: (() => VisualNode) | null = null, onBack: (() => void) | null = null, style: ListTheme | null = null) {
        return new ListDetail(list, detail, onBack, style);
    }

    static dialog(title: VisualNode, content: VisualNode, actions: DialogAction[], dismissible: boolean = false, onDismiss: (() => void) | null = null, style: ModalTheme | null = null) {
        return new Dialog(title, content, actions, dismissible, onDismiss, style);
    }

    static toast(content: VisualNode, status: $VariantValue = 'info', action: VisualNode | null = null, onAction: (() => void) | null = null, style: NoticeTheme | null = null) {
        return new Toast(content, status, action, onAction, style);
    }

    static tooltip(child: VisualNode, message: VisualNode, style: MenuTheme | null = null) {
        return new Tooltip(child, message, style);
    }

    static skeleton(shape: string, width: number, height: number = 0, style: ProgressTheme | null = null) {
        return new Skeleton(shape, width, height, style);
    }

    static tableView(rows: TableSpans, columns: TableSpans, cellBuilder: (arg1: number, arg2: number) => VisualNode | null, pinnedRows: number = 0, pinnedColumns: number = 0, overscan: number = 3, width?: SizeValue, height?: SizeValue, marks: TableViewCell[] | null = null, request: TableScrollRequest | null = null, onScrolled: ((tableOffset: TableOffset) => void) | null = null, onViewportChanged: ((size: Size) => void) | null = null, label: string | null = null, canRequestFocus: boolean = true, scroll: TableScroll | null = null, role: $TableRoleValue = 'group', cellRole: ((arg1: number, arg2: number) => $TableCellRoleValue) | null = null, selected: ((arg1: number, arg2: number) => boolean) | null = null, current: TableRange | null = null) {
        return new TableView(rows, columns, cellBuilder, { pinnedRows: pinnedRows, pinnedColumns: pinnedColumns, overscan: overscan, width: width, height: height, marks: marks, request: request, onScrolled: onScrolled, onViewportChanged: onViewportChanged, label: label, canRequestFocus: canRequestFocus, scroll: scroll, role: role, cellRole: cellRole, selected: selected, current: current });
    }

    static sortable(child: VisualNode, id: string, onDropped: (sortDrop: SortDrop) => void, announcements: SortAnnouncements | null = null, style: SortableTheme | null = null, group: string = '', axis: $DragAxisValue = 'vertical', nests: boolean = false, onHovered: ((sortDrop: SortDrop | null) => void) | null = null, accepts: ((value: SortDrop) => boolean) | null = null, enabled: boolean = true, label: string = '', indent: number = 0) {
        return new Sortable(child, id, onDropped, announcements ?? SdkStrings.sorting, style, { label: label, indent: indent, group: group, axis: axis, nests: nests, onHovered: onHovered, accepts: accepts, enabled: enabled });
    }

    static sortableItem(child: VisualNode, id: string, enabled: boolean = true, name: string = '', depth: number = 0) {
        return new SortableItem(child, id, { enabled: enabled, name: name, depth: depth });
    }

    static dropZone(child: VisualNode, id: string, onDropped: (zoneDrop: ZoneDrop) => void, announcements: ZoneAnnouncements | null = null, group: string = '', step: Size = new Size(), onHovered: ((zoneDrop: ZoneDrop | null) => void) | null = null, accepts: ((value: ZoneDrop) => boolean) | null = null, describes: ((value: ZoneDrop) => string) | null = null, enabled: boolean = true, label: string = '') {
        return new DropZone(child, id, onDropped, announcements ?? SdkStrings.zones, { group: group, step: step, onHovered: onHovered, accepts: accepts, describes: describes, enabled: enabled, label: label });
    }

    static dragItem(child: VisualNode, id: string, enabled: boolean = true, name: string = '') {
        return new DragItem(child, id, { enabled: enabled, name: name });
    }

    static dropTarget(child: VisualNode, onDropped: (value: PickedFile[]) => void, onDragOverChanged: ((bool: boolean) => void) | null = null, enabled: boolean = true) {
        return new DropTarget(child, onDropped, { onDragOverChanged: onDragOverChanged, enabled: enabled });
    }

    static contextTarget(child: VisualNode, onRequested: (contextRequest: ContextRequest) => void, enabled: boolean = true) {
        return new ContextTarget(child, onRequested, { enabled: enabled });
    }

    static listener(child: VisualNode, onPointerDown: ((pointerEvent: PointerEvent) => void) | null = null, onPointerMove: ((pointerEvent: PointerEvent) => void) | null = null, onPointerUp: ((pointerEvent: PointerEvent) => void) | null = null, onPointerCancel: ((pointerEvent: PointerEvent) => void) | null = null, onPointerHover: ((pointerEvent: PointerEvent) => void) | null = null, onPointerScroll: ((pointerEvent: PointerEvent) => void) | null = null, behavior: $HitTestBehaviorValue = 'deferToChild') {
        return new Listener(child, { onPointerDown: onPointerDown, onPointerMove: onPointerMove, onPointerUp: onPointerUp, onPointerCancel: onPointerCancel, onPointerHover: onPointerHover, onPointerScroll: onPointerScroll, behavior: behavior });
    }

    static rawGestureDetector(child: VisualNode, gestures: GestureRecognizerFactory[], behavior: $HitTestBehaviorValue = 'deferToChild') {
        return Object.assign(new RawGestureDetector(child, gestures), { behavior: behavior });
    }

    static contextMenu(child: VisualNode, items: MenuItem[], onSelect: ((int: number) => void) | null = null, style: MenuTheme | null = null, itemBuilder: ((value: number) => VisualNode) | null = null, enabled: boolean = true) {
        return new ContextMenu(child, items, onSelect, style, itemBuilder, { enabled: enabled });
    }

    static menu(trigger: VisualNode, items: MenuItem[], onSelect: ((int: number) => void) | null = null, style: MenuTheme | null = null, itemBuilder: ((value: number) => VisualNode) | null = null, placement: $AnchorPlacementValue = 'bottomStart') {
        return new Menu(trigger, items, onSelect, style, itemBuilder, { placement: placement });
    }

    static popover(trigger: VisualNode, content: VisualNode, open: boolean, onDismiss: (() => void) | null = null, style: MenuTheme | null = null) {
        return new Popover(trigger, content, open, onDismiss, style);
    }

    static bottomSheet(content: VisualNode, onDismiss: (() => void) | null = null, dismissible: boolean = true, label: string | null = null, style: ModalTheme | null = null) {
        return new BottomSheet(content, onDismiss, dismissible, label, style);
    }

    static fileUpload(policy: UploadPolicy, onCompleted: (uploadedFile: UploadedFile) => void, multiple: boolean = true, title: VisualNode | null = null, hint: VisualNode | null = null, style: InputTheme | null = null) {
        return new FileUpload(policy, onCompleted, multiple, title, hint, style);
    }
}

