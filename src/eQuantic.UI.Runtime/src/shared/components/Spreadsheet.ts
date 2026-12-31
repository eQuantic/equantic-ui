import { $SheetAxisValue, $SheetValueKindValue, $TypeRoleValue, Border, Box, BoxStyle, BuildContext, ColorToken, Column, Draggable, EdgeInsets, ExcludeSemantics, Motion, Point, Positioned, Rect, Row, Size, SizeValue, Space, Stack, SurfaceRoom, TableOffset, TableRange, TableScrollRequest, Text, VisualNode, VisualNodeExtensions } from "../runtime-exports";
import { CellRef } from "./CellRef";
import { CodeBlock } from "./CodeBlock";
import { CodeOffers } from "./CodeOffers";
import { DashedOutline } from "./DashedOutline";
import { EntryLines } from "./EntryLines";
import { LeadingSpans } from "./LeadingSpans";
import { SdkStrings } from "./SdkStrings";
import { SheetDocument } from "./SheetDocument";
import { SheetGrid } from "./SheetGrid";
import { SheetPalette } from "./SheetPalette";
import { SheetRange } from "./SheetRange";
import { SheetValueReader } from "./SheetValueReader";
import { SheetView } from "./SheetView";
import { TableScroll } from "./TableScroll";
import { TableView } from "./TableView";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { boundDelegate as $eq$delegates$bound } from "../../utils/delegates";
import { dictionary as $eq$collections$dictionary } from "../../utils/dictionary";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";
import { mapSet as $eq$mapSet, saturate as $eq$num$saturate } from "../../utils/overflow";
import { plain as $eq$text$plain } from "../../utils/plain-text";
import { split as $eq$text$split } from "../../utils/string-split";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { SheetSurface } from "../sheet-surface-node";
import { TableViewCell } from "../table-nodes";

export class Spreadsheet extends SheetView {
    static $typeId = 'eQuantic.UI.Spreadsheets.Spreadsheet';
    static firstGuess: number = 768;
    declare _scroll: TableScroll;
    _rows: any = null;
    _columns: any = null;
    _document: any = null;
    _digits: number = 1;
    _config: Spreadsheet;
    static headerWidth: number = 44;
    static headerHeight: number = 26;
    static numberPadding: number = 8;
    static cellType: $TypeRoleValue = 'bodyM';
    static minColWidth: number = 24;
    static minRowHeight: number = 14;
    static grip: number = 6;
    static fillHandle: number = 7;
    _resizeBase: number = -1;
    declare _offers: CodeOffers;
    declare _runs: any;
    declare _before: any;
    _reader: any = null;
    _measure: ((value: string) => number) | null = null;
    _inset: number = 0;
    static runReach: number = 256;
    static cursorKey: string = 'cursor';
    declare width: SizeValue;
    declare height: SizeValue;
    declare overscan: number;

    static get cellPadding() {
        return EdgeInsets.symmetric(Space.fromFloat(6), Space.fromFloat(4));
    }

    get offering() {
        return this.controller.editing && this.controller.entryView === 'cell' && (this.controller.entry.completion.isOpen || this.controller.entry.signatureHelp.isOpen);
    }

    constructor(controller?: any, props?: any) {
        const $$_scroll: TableScroll = new TableScroll();
        const $$_offers: CodeOffers = new CodeOffers();
        const $$_runs: any = $eq$collections$dictionary<bigint, number>();
        const $$_before: any = $eq$collections$dictionary<bigint, number>();
        super(controller);
        if (this._scroll === undefined) this._scroll = $$_scroll;
        if (this._offers === undefined) this._offers = $$_offers;
        if (this._runs === undefined) this._runs = $$_runs;
        if (this._before === undefined) this._before = $$_before;
        if (this.overscan === undefined) this.overscan = 3;
        this._config = this;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let palette = SheetPalette.of(theme);
        let document = this.controller.document;
        this._digits = this.digitsShown(document);
        let numbers = Math.max(Spreadsheet.headerWidth, Math.fround(Math.ceil(context.measureText('0'.repeat(this._digits), theme.type('caption'))) + Math.fround(2 * Spreadsheet.numberPadding)));
        if (this._rows == null || this._columns == null || this._document !== document || this._columns.lead !== numbers) {
            this._document = document;
            this._rows = new LeadingSpans(document.rowSpans, Spreadsheet.headerHeight);
            this._columns = new LeadingSpans(document.columnSpans, numbers);
        }
        let cellType = theme.type(Spreadsheet.cellType);
        let measure = (text: string) => context.measureText(text, cellType);
        this._measure = measure;
        let padding = Spreadsheet.cellPadding.resolve(theme.spacing);
        this._inset = padding.horizontal;
        this._runs.clear();
        this._before.clear();
        let reader = document.reader;
        let ours = (reader === this._reader) || (reader === SheetValueReader.default);
        if (ours && (reader.trueWord !== SdkStrings.sheetTrue || reader.falseWord !== SdkStrings.sheetFalse)) {
            this._reader = new SheetValueReader(SdkStrings.sheetTrue, SdkStrings.sheetFalse);
            document.reader = this._reader;
        }
        let $n0: SheetGrid; 
        this.controller.grid = ($n0 = new SheetGrid(this._scroll, numbers, Spreadsheet.headerHeight), $n0.measure = measure, $n0.lineHeight = cellType.lineHeight, $n0.cellPadding = new EdgeInsets(padding.start, padding.top, padding.end, padding.bottom), $n0.resizeGrip = Spreadsheet.grip, $n0);
        let revealed = this.controller.revealCell;
        let ranges = this.controller.ranges;
        let active = this.controller.activeCell;
        let table = new TableView(this._rows, this._columns, (row: number, column: number) => this.cell(row, column, document, palette, numbers), { pinnedRows: 1, pinnedColumns: 1, overscan: this._config.overscan, width: SizeValue.fill, height: SizeValue.fill, scroll: this._scroll, marks: this.marks(palette, theme), request: $eq$withPatch(new TableScrollRequest(this.controller.revealVersion), { reveal: new TableRange(revealed.row + 1 | 0, revealed.col + 1 | 0) }), onScrolled: $eq$delegates$bound(this, this.scrolled), onViewportChanged: $eq$delegates$bound(this, this.viewportChanged), canRequestFocus: false, role: 'grid', label: SdkStrings.spreadsheet, cellRole: (row: number, column: number) => Spreadsheet.cellRoleAt(row, column), selected: (row: number, column: number) => row > 0 && column > 0 && Spreadsheet.inAny(ranges, new CellRef(row - 1 | 0, column - 1 | 0)), current: new TableRange(active.row + 1 | 0, active.col + 1 | 0) });
        let offers = this.offers(context, numbers);
        return new Box(new BoxStyle({ width: this._config.width, height: this._config.height, border: new Border(1, palette.gridline), clip: true }), new SheetSurface(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill }), table), this.controller, { onChanged: () => this.controller.refresh(), label: SdkStrings.spreadsheet, caretColor: palette.cellText, announcement: this.announcement(document), options: offers[0], optionsOrigin: offers[1], highlightedOption: offers[2], notes: offers[3], onRoomChanged: (room) => this._offers.keep(room, this.offering, (change: () => void) => this.setState(change)) }));
    }

    adopts(fresh: SheetView) {
        let sheet: any; 
        if (!((fresh instanceof Spreadsheet && (sheet = fresh, true)))) return false;
        this._config = sheet;
        return true;
    }

    offers(context: BuildContext, numbers: number): [VisualNode | null, Point, number, Positioned[]] {
        let entry = this.controller.entry;
        if (!this.offering) {
            this._offers.forget();
            return [null, Point.zero, -1, $eq$held([], 'System.Collections.Generic.List`1[eQuantic.UI.Primitives.Positioned]')];
        }
        this.controller.cellEditorGrid;
        let editor = this.controller.editorBounds;
        let viewport = this._scroll.viewport;
        let measured = viewport.width > 0 && viewport.height > 0;
        let cells = measured ? new Rect(numbers, Spreadsheet.headerHeight, Math.max(0, Math.fround(viewport.width - numbers)), Math.max(0, Math.fround(viewport.height - Spreadsheet.headerHeight))) : new Rect(numbers, Spreadsheet.headerHeight, 0, Math.fround(this.controller.document.rowSpans.total));
        let room = new SurfaceRoom(cells, cells);
        if (measured) {
            let told: any; 
            let shown = (told = this._offers.room) != null ? told.shown.intersect(cells) : cells;
            if (editor.right <= shown.left || editor.left >= shown.right) shown = new Rect(shown.x, shown.y, 0, 0);
            let known: any; 
            room = new SurfaceRoom((known = this._offers.room) != null ? known.window : cells, shown);
        }
        return this._offers.build(context, entry, CodeBlock.metricsFor(context, 'small', false, 0), room, false, false, (line) => new Rect(line.x, editor.y, line.width, editor.height), this.controller.entryCallStart, (index: number) => {
            if (entry.completion.select(index)) entry.completion.accept();
            this.controller.refresh();
        });
    }

    static cellRoleAt(row: number, column: number) {
        return row === 0 && column === 0 ? 'cell' : row === 0 ? 'columnHeader' : column === 0 ? 'rowHeader' : 'cell';
    }

    static inAny(ranges: SheetRange[], cell: CellRef) {
        for (let i = 0; i < $eq$collections$count(ranges); i = i + 1 | 0) if ($eq$collections$item(ranges, i).contains(cell)) return true;
        return false;
    }

    announcement(document: SheetDocument) {
        if (this.controller.editing) return '';
        let circular: any; 
        if (this.controller.circularNoticed && (circular = this.controller.circular) != null) return SdkStrings.circularReference(circular.toA1());
        let range = this.controller.selection;
        if (this.controller.moved === 'activeRange' && !range.isSingleCell) return SdkStrings.rangeAnnouncement(range.topLeft.toA1() + ':' + new CellRef(range.bottomRow, range.rightCol).toA1(), range.rowCount, range.colCount);
        let cell = this.controller.activeCell;
        return SdkStrings.cellAnnouncement(cell.toA1(), document.shown(cell));
    }

    digitsShown(document: SheetDocument) {
        let height = this._scroll.viewport.height > 0 ? this._scroll.viewport.height : Spreadsheet.firstGuess;
        let last = document.rowSpans.indexAt(this._scroll.offset.down + height) + 1 | 0;
        return $eq$text$plain(last, 'int32').length;
    }

    scrolled(_offset: TableOffset) {
        if (this.controller.follow()) this.controller.refresh(); else if (this.digitsShown(this.controller.document) !== this._digits || !(this.controller.pointed == null)) this.setState(() => {});
    }

    viewportChanged(_viewport: Size) {
        if (this.digitsShown(this.controller.document) !== this._digits || !(this.controller.pointed == null)) this.setState(() => {});
    }

    cell(row: number, column: number, document: SheetDocument, palette: SheetPalette, numbers: number) {
        if (row === 0 && column === 0) return Spreadsheet.headerCell('', palette);
        if (row === 0) return this.columnHeader(column - 1 | 0, palette);
        if (column === 0) return this.rowHeader(row - 1 | 0, palette, numbers);
        return this.sheetCell(new CellRef(row - 1 | 0, column - 1 | 0), document, palette);
    }

    static headerCell(label: string, palette: SheetPalette, selected: boolean = false, whole: boolean = false) {
        let background = whole ? palette.headerWholeBackground : selected ? palette.headerSelectedBackground : palette.headerBackground;
        let ink = whole ? palette.headerWholeText : selected ? palette.headerSelectedText : palette.headerText;
        let cell = new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, background: background, border: new Border(0.5, palette.gridline) }), label.length === 0 ? null : VisualNodeExtensions.centered(new Text(label, 'caption', ink, 1)));
        return cell;
    }

    columnHeader(c: number, palette: SheetPalette) {
        let col = c;
        let [inBand, whole] = this.columnEmphasis(c);
        let stack = new Stack();
        stack.add(Spreadsheet.headerCell(CellRef.columnName(c), palette, inBand, whole));
        stack.add(new Positioned(new Draggable(new Box(new BoxStyle({ width: SizeValue.fixed(Spreadsheet.grip), height: SizeValue.fixed(Spreadsheet.headerHeight), cursor: 'colResize' })), (delta: number) => this.commitResize('cols', col, delta), 'horizontal', -4000, 4000, 0, (delta: number) => this.previewResize('cols', col, delta), false, false), 0, 0, null, null, { layer: 1 }));
        return stack;
    }

    rowHeader(r: number, palette: SheetPalette, width: number) {
        let row = r;
        let [inBand, whole] = this.rowEmphasis(r);
        let stack = new Stack();
        stack.add(Spreadsheet.headerCell(`${$eq$text$plain(r + 1 | 0, 'int32')}`, palette, inBand, whole));
        stack.add(new Positioned(new Draggable(new Box(new BoxStyle({ width: SizeValue.fixed(width), height: SizeValue.fixed(Spreadsheet.grip), cursor: 'rowResize' })), (delta: number) => this.commitResize('rows', row, delta), 'vertical', -4000, 4000, 0, (delta: number) => this.previewResize('rows', row, delta), false, false), null, null, 0, 0, { layer: 1 }));
        return stack;
    }

    columnEmphasis(col: number): [boolean, boolean] {
        let inBand = false;
        let lastRow = this.controller.document.rows - 1 | 0;
        for (const range of $eq$collections$sequenceWalk(this.controller.ranges)) {
            if (col < range.leftCol || col > range.rightCol) continue;
            if (range.topRow === 0 && range.bottomRow === lastRow) return [true, true];
            inBand = true;
        }
        return [inBand, false];
    }

    rowEmphasis(row: number): [boolean, boolean] {
        let inBand = false;
        let lastCol = this.controller.document.cols - 1 | 0;
        for (const range of $eq$collections$sequenceWalk(this.controller.ranges)) {
            if (row < range.topRow || row > range.bottomRow) continue;
            if (range.leftCol === 0 && range.rightCol === lastCol) return [true, true];
            inBand = true;
        }
        return [inBand, false];
    }

    previewResize(axis: $SheetAxisValue, index: number, delta: number) {
        let document = this.controller.document;
        if (this._resizeBase < 0) this._resizeBase = axis === 'cols' ? document.colWidth(index) : document.rowHeight(index);
        let floor = axis === 'cols' ? Spreadsheet.minColWidth : Spreadsheet.minRowHeight;
        let size = Math.max(floor, Math.fround(this._resizeBase + delta));
        this.setState(() => {
            if (axis === 'cols') document.setColWidth(index, size); else document.setRowHeight(index, size);
        });
    }

    commitResize(axis: $SheetAxisValue, index: number, delta: number) {
        if (this._resizeBase < 0) return;
        let document = this.controller.document;
        let floor = axis === 'cols' ? Spreadsheet.minColWidth : Spreadsheet.minRowHeight;
        let final = Math.max(floor, Math.fround(this._resizeBase + delta));
        if (axis === 'cols') document.setColWidth(index, this._resizeBase); else document.setRowHeight(index, this._resizeBase);
        this._resizeBase = -1;
        this.controller.resize(axis, index, final);
        this.setState(() => {});
    }

    sheetCell(cell: CellRef, document: SheetDocument, palette: SheetPalette) {
        let shown = document.shown(cell);
        if (shown.length === 0) {
            let before = this.before(cell, document);
            if (before < 0) return Spreadsheet.cellBox(palette, 15, null);
            let source = new CellRef(cell.row, before);
            let reach = this.run(source, document);
            if (reach < cell.col) return Spreadsheet.cellBox(palette, 15, null);
            let through = reach === cell.col ? 1 | 4 | 2 : 1 | 4;
            let slice = Spreadsheet.slice(source, cell, reach, document, new Text(document.shown(source), Spreadsheet.cellType, palette.cellText, 1));
            return Spreadsheet.cellBox(palette, through, new ExcludeSemantics(slice));
        }
        if (shown.includes('\n')) {
            let lines = new Column(0);
            for (const line of $eq$text$split(shown, '\n')) lines.add(new Text(line, Spreadsheet.cellType, palette.cellText, 1));
            return Spreadsheet.cellBox(palette, 15, lines);
        }
        let value = document.getValue(cell);
        let measure: any; 
        if (value.isNumeric && (measure = this._measure) != null) {
            let room = Math.fround(document.colWidth(cell.col) - this._inset);
            if (measure(shown) > room) shown = Spreadsheet.hashes(room, measure);
        }
        let text = new Text(shown, Spreadsheet.cellType, palette.cellText, 1);
        let run = this.run(cell, document);
        if (run === cell.col) return Spreadsheet.cellBox(palette, 15, Spreadsheet.aligned(text, value.kind));
        return Spreadsheet.cellBox(palette, 1 | 4 | 8, Spreadsheet.slice(cell, cell, run, document, text));
    }

    static slice(source: CellRef, cell: CellRef, run: number, document: SheetDocument, text: Text) {
        let before = 0;
        for (let col = source.col; col < cell.col; col = col + 1 | 0) before = Math.fround(before + document.colWidth(col));
        let across = 0;
        for (let col = source.col; col <= run; col = col + 1 | 0) across = Math.fround(across + document.colWidth(col));
        let slice = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fill });
        $eq$collections$listAdd(slice.children, new Positioned(Spreadsheet.aligned(text, 'text'), 0, Math.fround(Math.fround(before + document.colWidth(cell.col)) - across), 0, -before));
        return slice;
    }

    static cellBox(palette: SheetPalette, sides: number, content: any) {
        return new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, background: palette.cellBackground, border: Border.only(sides, 0.5, palette.gridline), padding: Spreadsheet.cellPadding, clip: true }), content);
    }

    static aligned(text: Text, kind: $SheetValueKindValue) {
        let row = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, cross: 'start', main: (() => { const $s = kind; if (($s === 'number' || $s === 'date')) return 'end'; if (($s === 'boolean' || $s === 'error')) return 'center'; return 'start'; })() });
        row.add(text);
        return row;
    }

    static hashes(room: number, measure: (value: string) => number) {
        let one = measure('#');
        let count = one > 0 ? $eq$num$saturate(Math.floor(Math.fround(room / one))) : 1;
        return '#'.repeat(Math.max(1, count));
    }

    run(cell: CellRef, document: SheetDocument) {
        let known: any; 
        if ((($0, $1) => ($0.has($1) ? ((known = $0.get($1)), true) : ((known = 0), false)))(this._runs, cell.key)) return known;
        let run = cell.col;
        let measure: any; 
        if ((measure = this._measure) != null && document.getValue(cell).kind === 'text') {
            let shown = document.shown(cell);
            let needed = shown.includes('\n') ? 0 : Math.fround(measure(shown) + this._inset);
            let width = document.colWidth(cell.col);
            while (width < needed && (run - cell.col | 0) < Spreadsheet.runReach && (run + 1 | 0) < document.cols && !document.hasValue(new CellRef(cell.row, run + 1 | 0))) {
                run = run + 1 | 0;
                width = Math.fround(width + document.colWidth(run));
            }
        }
        $eq$mapSet(this._runs, cell.key, run);
        return run;
    }

    before(cell: CellRef, document: SheetDocument) {
        let known: any; 
        if ((($0, $1) => ($0.has($1) ? ((known = $0.get($1)), true) : ((known = 0), false)))(this._before, cell.key)) return known;
        let found = -1;
        for (let col = cell.col - 1 | 0; col >= 0 && (cell.col - col | 0) <= Spreadsheet.runReach; col = col - 1 | 0) {
            let left = new CellRef(cell.row, col);
            if (document.hasValue(left)) {
                found = col;
                break;
            }
            let asked: any; 
            if ((($0, $1) => ($0.has($1) ? ((asked = $0.get($1)), true) : ((asked = 0), false)))(this._before, left.key)) {
                found = asked >= 0 && (cell.col - asked | 0) <= Spreadsheet.runReach ? asked : -1;
                break;
            }
        }
        $eq$mapSet(this._before, cell.key, found);
        return found;
    }

    marks(palette: SheetPalette, theme: any) {
        let marks: TableViewCell[] = [];
        let selection = this.controller.selection;
        let focused = this.controller.focusNode.hasFocus;
        let fill = focused ? palette.rangeFill : palette.dimmedRangeFill;
        let outline = focused ? palette.rangeOutline : palette.dimmedOutline;
        let ranges = this.controller.ranges;
        for (let i = 0; i < $eq$collections$count(ranges); i = i + 1 | 0) {
            let range = $eq$collections$item(ranges, i);
            let active = i === ($eq$collections$count(ranges) - 1 | 0);
            if (active && range.isSingleCell) continue;
            for (const piece of $eq$collections$listWalk(Spreadsheet.around(range, active ? this.controller.activeCell : null))) $eq$collections$listAdd(marks, Spreadsheet.mark(piece, new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, background: fill }))));
            $eq$collections$listAdd(marks, Spreadsheet.mark(range, new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, border: new Border(1.5, outline) }))));
        }
        let preview: any; 
        if ((preview = this.controller.fillTarget) != null) {
            $eq$collections$listAdd(marks, Spreadsheet.mark(preview, new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, border: new Border(1.5, palette.fillPreview) }))));
        }
        let cleared: any; 
        if ((cleared = this.controller.fillClear) != null) {
            $eq$collections$listAdd(marks, Spreadsheet.mark(cleared, new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, background: palette.dimmedOutline.withOpacity(Math.fround(0.45)) }))));
        }
        if (this.controller.editing) {
            this.references(marks, palette);
            $eq$collections$listAdd(marks, Spreadsheet.mark(this.controller.editorRange, this.editor(palette, theme)));
            return marks;
        }
        $eq$collections$listAdd(marks, Spreadsheet.mark(new SheetRange(this.controller.activeCell), new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, border: new Border(2, focused ? palette.activeOutline : palette.dimmedOutline) })), Spreadsheet.cursorKey, Motion.state));
        let corner = new Stack();
        corner.add(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill })));
        let $n1: any; let $n2: any; let $n3: any; 
        corner.add(new Positioned(($n1 = new Box(new BoxStyle({ width: SizeValue.fixed(Spreadsheet.fillHandle), height: SizeValue.fixed(Spreadsheet.fillHandle), background: focused ? palette.fillHandle : palette.dimmedOutline, border: new Border(1, palette.cellBackground) })), $n2 = -1, $n3 = -1, $n1), null, $n3, $n2));
        $eq$collections$listAdd(marks, Spreadsheet.mark(new SheetRange(new CellRef(selection.bottomRow, selection.rightCol)), corner));
        return marks;
    }

    references(marks: TableViewCell[], palette: SheetPalette) {
        let references = this.controller.entryReferences;
        if ($eq$collections$count(references) === 0) return;
        let pointed = this.controller.pointed;
        let outlined: number[] = [];
        for (const reference of $eq$collections$sequenceWalk(references)) {
            if (outlined.includes(reference.tint)) continue;
            $eq$collections$listAdd(outlined, reference.tint);
            let tone = palette.reference(reference.tint);
            let range = reference.range;
            let point: any; 
            if ((point = pointed) != null && point.topRow === range.topRow && point.leftCol === range.leftCol && point.bottomRow === range.bottomRow && point.rightCol === range.rightCol) {
                let dashed: any; 
                if ((dashed = this.dashed(range, tone)) != null) $eq$collections$listAdd(marks, dashed);
                continue;
            }
            $eq$collections$listAdd(marks, Spreadsheet.mark(range, new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, border: new Border(2, tone) }))));
        }
    }

    dashed(range: SheetRange, tone: ColorToken) {
        let document = this.controller.document;
        let firstRow = 0;
        let lastRow = document.rows - 1 | 0;
        let firstCol = 0;
        let lastCol = document.cols - 1 | 0;
        let viewport = this._scroll.viewport;
        if (viewport.width > 0 && viewport.height > 0) {
            let offset = this._scroll.offset;
            let lead = this._columns?.lead ?? Spreadsheet.headerWidth;
            firstRow = document.rowSpans.indexAt(offset.down);
            lastRow = document.rowSpans.indexAt(offset.down + Math.max(0, Math.fround(viewport.height - Spreadsheet.headerHeight)) - 0.5);
            firstCol = document.columnSpans.indexAt(offset.across);
            lastCol = document.columnSpans.indexAt(offset.across + Math.max(0, viewport.width - lead) - 0.5);
        }
        let top = Math.max(range.topRow, firstRow);
        let bottom = Math.min(range.bottomRow, lastRow);
        let left = Math.max(range.leftCol, firstCol);
        let right = Math.min(range.rightCol, lastCol);
        if (top > bottom || left > right) return null;
        let sides = 0;
        if (top === range.topRow) sides = sides | 1;
        if (bottom === range.bottomRow) sides = sides | 4;
        if (left === range.leftCol) sides = sides | 8;
        if (right === range.rightCol) sides = sides | 2;
        let width = Math.fround((document.columnSpans.offsetOf(right + 1 | 0) - document.columnSpans.offsetOf(left)));
        let height = Math.fround((document.rowSpans.offsetOf(bottom + 1 | 0) - document.rowSpans.offsetOf(top)));
        return Spreadsheet.mark(new SheetRange(new CellRef(top, left), new CellRef(bottom, right)), new DashedOutline(width, height, tone, sides));
    }

    editor(palette: SheetPalette, theme: any) {
        let grid = this.controller.cellEditorGrid;
        let bounds = this.controller.editorBounds;
        return new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, background: palette.cellBackground, border: new Border(2, this.controller.entryProblem === 'none' ? palette.activeOutline : theme.colors('destructive').base), clip: true }), new EntryLines(this.controller.entry, grid, new Point(bounds.x, bounds.y), Spreadsheet.cellType, palette, this.controller.entryView === 'cell', this.controller.entryReferences));
    }

    static around(range: SheetRange, hole: any) {
        let cell: any; 
        if (!((cell = hole) != null) || !range.contains(cell)) return [range];
        let pieces: SheetRange[] = [];
        if (cell.row > range.topRow) $eq$collections$listAdd(pieces, new SheetRange(new CellRef(range.topRow, range.leftCol), new CellRef(cell.row - 1 | 0, range.rightCol)));
        if (cell.row < range.bottomRow) $eq$collections$listAdd(pieces, new SheetRange(new CellRef(cell.row + 1 | 0, range.leftCol), new CellRef(range.bottomRow, range.rightCol)));
        if (cell.col > range.leftCol) $eq$collections$listAdd(pieces, new SheetRange(new CellRef(cell.row, range.leftCol), new CellRef(cell.row, cell.col - 1 | 0)));
        if (cell.col < range.rightCol) $eq$collections$listAdd(pieces, new SheetRange(new CellRef(cell.row, cell.col + 1 | 0), new CellRef(cell.row, range.rightCol)));
        return pieces;
    }

    static mark(range: SheetRange, child: VisualNode, key: any = null, glide: any = null) {
        return new TableViewCell(range.topRow + 1 | 0, range.leftCol + 1 | 0, child, true, (range.bottomRow - range.topRow | 0) + 1 | 0, (range.rightCol - range.leftCol | 0) + 1 | 0, 'cell', false, false, glide, { key: key });
    }
}

