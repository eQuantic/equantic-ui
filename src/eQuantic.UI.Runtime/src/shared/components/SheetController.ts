import { $CodeCommandValue, $KeyboardConventionValue, $PointerKindValue, $PointerPhaseValue, $SheetAxisValue, $SheetEditModeValue, $SheetEntryProblemValue, $SheetEntryViewValue, $SheetMotionValue, $SheetMoveValue, Point, Rect, Size, SpaceScale } from "../runtime-exports";
import { CellRef } from "./CellRef";
import { CodeDocument } from "./CodeDocument";
import { CodeEditorController } from "./CodeEditorController";
import { CodeGrid } from "./CodeGrid";
import { CodeKeymap } from "./CodeKeymap";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { FocusNode } from "./FocusNode";
import { SheetCopy } from "./SheetCopy";
import { SheetDocument } from "./SheetDocument";
import { SheetEdit } from "./SheetEdit";
import { SheetEntryCompletion } from "./SheetEntryCompletion";
import { SheetEntryLanguage } from "./SheetEntryLanguage";
import { SheetEntrySignatures } from "./SheetEntrySignatures";
import { SheetFormulaBar } from "./SheetFormulaBar";
import { SheetGrid } from "./SheetGrid";
import { SheetHistory } from "./SheetHistory";
import { SheetKeymap$claimsEscape } from "./SheetKeymap$claimsEscape";
import { SheetKeymap$handle } from "./SheetKeymap$handle";
import { SheetNameBox } from "./SheetNameBox";
import { SheetRange } from "./SheetRange";
import { SheetReference$tryParse } from "./SheetReference$tryParse";
import { SheetReferenceMark } from "./SheetReferenceMark";
import { SheetSelection } from "./SheetSelection";
import { SheetSeries } from "./SheetSeries";
import { SheetSummary } from "./SheetSummary";
import { SheetValue } from "./SheetValue";
import { SheetWrite } from "./SheetWrite";
import { TsvCodec$parse } from "./TsvCodec$parse";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { add as $eq$collections$add, clear as $eq$collections$clear, count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { dec as $eq$num$dec, decFromDouble as $eq$num$decFromDouble } from "../../utils/decimal";
import { boundDelegate as $eq$delegates$bound, combineDelegate as $eq$delegates$combine } from "../../utils/delegates";
import { dictionary as $eq$collections$dictionary } from "../../utils/dictionary";
import { equals as $eq$equals } from "../../utils/equals";
import { format as $eq$text$format } from "../../utils/format";
import { addRange as $eq$collections$addRange, arrayIndexOf as $eq$collections$arrayIndexOf, listCapacity as $eq$collections$listCapacity } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listClear as $eq$collections$listClear, listSet as $eq$collections$listSet, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { unwrap as $eq$nullable$value } from "../../utils/nullable";
import { mapGet as $eq$mapGet, mapSet as $eq$mapSet, abs as $eq$num$abs, intRem as $eq$num$intRem, substring as $eq$text$substring } from "../../utils/overflow";
import { plain as $eq$text$plain } from "../../utils/plain-text";
import { startsWith as $eq$text$startsWith } from "../../utils/string-search";
import { equals as $eq$text$equals } from "../../utils/string-statics";
import { trim as $eq$text$trim } from "../../utils/white-space";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export class SheetController {
    constructor(rows: number = 1000, cols: number = 26, calculator: any = null) {
        this._selection = new SheetRange(new CellRef(0, 0));
        this._active = new CellRef(0, 0);
        this._others = [];
        this.formulaBar = null!;
        this.nameBox = null!;
        this.document = null!;
        this.history = new SheetHistory();
        this.changed = null;
        this.refreshed = null;
        this.moved = 'activeCell';
        this.circularNoticed = false;
        this._refreshedCircular = null;
        this._refreshedActive = new CellRef(0, 0);
        this._refreshedSelection = new SheetRange(new CellRef(0, 0));
        this.addingRanges = false;
        this.revealVersion = 0;
        this.revealCell = CellRef.$zero();
        this._tabRun = null;
        this.summaryReads = 0;
        this._summaryRanges = [];
        this._summaryAt = -1;
        this._summary = SheetSummary.$zero();
        this._lastInUseAt = -1;
        this._lastInUse = CellRef.$zero();
        this.editing = false;
        this.entry = null!;
        this._editMode = 'enter';
        this.entryView = 'cell';
        this._refused = '';
        this._refusal = 'none';
        this._referencesOf = null;
        this._references = [];
        this._pointSpan = null;
        this._pointAnchor = CellRef.$zero();
        this._pointFocus = CellRef.$zero();
        this._pointBand = null;
        this._pointing = false;
        this._hintAtPress = false;
        this._copy = null;
        this.fillSource = null;
        this.fillTarget = null;
        this.fillClear = null;
        this.grid = SheetGrid.default;
        this._selecting = false;
        this._tapped = null;
        this._tappedHeader = null;
        this._headerDrag = null;
        this._entryPressed = false;
        this._slide = 0;
        this._rise = 0;
        this._dragAt = null;
        this._widestOf = null;
        this._widestBy = null;
        this._widest = 0;
        this.focusNode = new FocusNode();
        this.tabReleased = false;
        this._entryKeysFor = null;
        this.document = new SheetDocument(rows, cols);
        this.document.calculator = calculator;
        this.entry = new CodeEditorController('', new SheetEntryLanguage());
        this.entry.folding.enabled = false;
        $eq$collections$add(this.entry.completion.providers, new SheetEntryCompletion(this.document));
        $eq$collections$add(this.entry.signatureHelp.providers, new SheetEntrySignatures(this.document));
        this.entry.completion.changed = $eq$delegates$combine(this.entry.completion.changed, $eq$delegates$bound(this, this.refresh));
        this.entry.signatureHelp.changed = $eq$delegates$combine(this.entry.signatureHelp.changed, $eq$delegates$bound(this, this.refresh));
        this.entry.goTo.changed = $eq$delegates$combine(this.entry.goTo.changed, $eq$delegates$bound(this, this.refresh));
        this.formulaBar = new SheetFormulaBar(this);
        this.nameBox = new SheetNameBox(this);
        this.focusNode.changed = $eq$delegates$combine(this.focusNode.changed, $eq$delegates$bound(this, this.keyboardMoved));
    }

    _selection!: SheetRange;
    _active!: CellRef;
    _others!: SheetRange[];
    formulaBar!: SheetFormulaBar;
    nameBox!: SheetNameBox;
    document!: SheetDocument;
    history!: SheetHistory;
    changed!: ((sheetEdit: SheetEdit) => void) | null;
    refreshed!: (() => void) | null;
    moved!: $SheetMoveValue;
    circularNoticed!: boolean;
    _refreshedCircular!: CellRef | null;
    _refreshedActive!: CellRef;
    _refreshedSelection!: SheetRange;
    addingRanges!: boolean;
    revealVersion!: number;
    revealCell!: CellRef;
    _tabRun!: [number, CellRef] | null;
    summaryReads!: number;
    _summaryRanges!: SheetRange[];
    _summaryAt!: number;
    _summary!: SheetSummary;
    _lastInUseAt!: number;
    _lastInUse!: CellRef;
    editing!: boolean;
    entry!: CodeEditorController;
    _editMode!: $SheetEditModeValue;
    entryView!: $SheetEntryViewValue;
    _refused!: string;
    _refusal!: $SheetEntryProblemValue;
    _referencesOf!: CodeDocument | null;
    _references!: SheetReferenceMark[];
    _pointSpan!: CodeRange | null;
    _pointAnchor!: CellRef;
    _pointFocus!: CellRef;
    _pointBand!: $SheetAxisValue | null;
    _pointing!: boolean;
    _hintAtPress!: boolean;
    _copy!: SheetCopy | null;
    fillSource!: SheetRange | null;
    fillTarget!: SheetRange | null;
    fillClear!: SheetRange | null;
    grid!: SheetGrid;
    _selecting!: boolean;
    _tapped!: CellRef | null;
    _tappedHeader!: [$SheetAxisValue | null, number, boolean] | null;
    _headerDrag!: $SheetAxisValue | null;
    _entryPressed!: boolean;
    _slide!: number;
    _rise!: number;
    _dragAt!: Point | null;
    _widestOf!: CodeDocument | null;
    _widestBy!: ((value: string) => number) | null;
    _widest!: number;
    focusNode!: FocusNode;
    tabReleased!: boolean;
    _entryKeysFor!: $KeyboardConventionValue | null;
    static fillHandleGrab: number = 8;
    static completionReach: number = 10000;

    get circular(): CellRef | null {
        let calculator: any; 
        if (!((calculator = this.document.calculator) != null)) return null;
        let cells = calculator.circular;
        return $eq$collections$count(cells) === 0 ? null : $eq$collections$item(cells, 0);
    }

    get selection(): SheetRange {
        return this._selection;
    }

    set selection(value: SheetRange) {
        this.select(value);
        this.reveal();
    }

    get ranges(): SheetRange[] {
        let ranges: SheetRange[] = ($eq$collections$listCapacity(this._others.length + 1 | 0), []);
        $eq$collections$addRange(ranges, this._others);
        $eq$collections$listAdd(ranges, this._selection);
        return ranges;
    }

    get activeCell(): CellRef {
        return this._active;
    }

    get summary(): SheetSummary {
        const read = (value: SheetValue) => {
            count = count + 1 | 0;
            if (!value.isNumeric) return;
            numbers = numbers + 1 | 0;
            if (!fits) return;
            if (!(Math.abs(value.number) < 7.9228e28)) {
                fits = false;
                return;
            }
            let number = $eq$num$decFromDouble(value.number);
            if ((number.compareTo($eq$num$dec(0)) > 0) ? (sum.compareTo($eq$num$dec("79228162514264337593543950335").sub(number)) > 0) : (sum.compareTo($eq$num$dec("-79228162514264337593543950335").sub(number)) < 0)) fits = false; else sum = sum.add(number);
        };
        let ranges = this.ranges;
        if (this._summaryAt === this.document.version && this.sameRanges(ranges)) return this._summary;
        let count = 0;
        let numbers = 0;
        let sum = $eq$num$dec("0");
        let fits = true;
        let area = 0;
        for (const range of $eq$collections$sequenceWalk(ranges)) area += range.rowCount * range.colCount;
        if (area <= this.document.cells.size) {
            for (let i = 0; i < $eq$collections$count(ranges); i = i + 1 | 0) {
                let range = $eq$collections$item(ranges, i);
                for (let row = range.topRow; row <= range.bottomRow; row = row + 1 | 0) {
                    for (let col = range.leftCol; col <= range.rightCol; col = col + 1 | 0) {
                        this.summaryReads = this.summaryReads + 1 | 0;
                        let cell = new CellRef(row, col);
                        if (SheetController.coveredBefore(ranges, i, cell)) continue;
                        if (this.document.hasValue(cell)) read(this.document.getValue(cell));
                    }
                }
            }
        } else {
            for (const [key, value] of this.document.values) {
                this.summaryReads = this.summaryReads + 1 | 0;
                if (SheetController.coveredBefore(ranges, $eq$collections$count(ranges), CellRef.fromKey(key))) read(value);
            }
        }
        let total = fits ? sum : null;
        this._summary = new SheetSummary(count, numbers, total, fits && numbers > 0 ? sum.div($eq$num$dec(numbers)) : null);
        this._summaryAt = this.document.version;
        $eq$collections$listClear(this._summaryRanges);
        $eq$collections$addRange(this._summaryRanges, ranges);
        return this._summary;
    }

    get editMode(): $SheetEditModeValue {
        return this._editMode;
    }

    set editMode(value: $SheetEditModeValue) {
        this._editMode = value;
        if (value !== 'point') this._pointSpan = null;
    }

    get selecting(): boolean {
        return this._selecting && !this._selection.isSingleCell;
    }

    get entryProblem(): $SheetEntryProblemValue {
        return this.editing && this._refusal !== 'none' && this._refused === this.entry.document.text ? this._refusal : 'none';
    }

    get assist(): any {
        return (this.document.calculator?.assist ?? null);
    }

    get assisted(): boolean {
        let calculator: any; 
        return this.editing && (calculator = this.document.calculator) != null && !(calculator.assist == null) && calculator.claims(this.entry.document.text);
    }

    get entryReferences(): SheetReferenceMark[] {
        let assist: any; 
        if (!this.editing || !((assist = this.assist) != null)) return [];
        let document = this.entry.document;
        if (!(document === this._referencesOf)) {
            this._referencesOf = document;
            this._references = assist.references(document.text);
        }
        return this._references;
    }

    get entryCallStart(): CodePosition | null {
        let assist: any; 
        return this.editing && (assist = this.assist) != null ? assist.callStart(this.entry.document.text, this.entry.caret) : null;
    }

    get pointed(): SheetRange | null {
        return this.editing && this.editMode === 'point' && !(this._pointSpan == null) ? this.pointedRange() : null;
    }

    get filling(): boolean {
        return !(this.fillSource == null);
    }

    get lineHeight(): number {
        return this.grid.lineHeight > 0 ? this.grid.lineHeight : 20;
    }

    get editorRange(): SheetRange {
        let active = this._active;
        if (!this.editing) return new SheetRange(active);
        let padding = this.grid.cellPadding.resolve(SpaceScale.default);
        let wide = Math.fround(Math.fround(Math.fround(this.widestEntryLine() + padding.start) + padding.end) + 2);
        let tall = Math.fround(Math.fround(Math.fround(Math.fround(this.entry.document.lineCount) * this.lineHeight) + padding.top) + padding.bottom);
        let last = this.lastInView();
        let right = active.col;
        let width = this.document.columnSpans.extentOf(right);
        while (width < wide && right < last.col) {
            right = right + 1 | 0;
            width += this.document.columnSpans.extentOf(right);
        }
        let bottom = active.row;
        let height = this.document.rowSpans.extentOf(bottom);
        while (height < tall && bottom < last.row) {
            bottom = bottom + 1 | 0;
            height += this.document.rowSpans.extentOf(bottom);
        }
        return new SheetRange(active, new CellRef(bottom, right));
    }

    get editorBounds(): Rect {
        return this.boundsOf(this.editorRange);
    }

    get cellEditorGrid(): CodeGrid {
        let bounds = this.editorBounds;
        let padding = this.grid.cellPadding.resolve(SpaceScale.default);
        let shown = bounds.intersect(this.body());
        let left = Math.max(Math.fround(bounds.x + padding.start), shown.x);
        let right = Math.fround(Math.min(Math.fround(bounds.right - padding.end), shown.right) - 2);
        let top = Math.max(Math.fround(bounds.y + padding.top), shown.y);
        let bottom = Math.min(Math.fround(bounds.bottom - padding.bottom), shown.bottom);
        this.entry.grid = this.cellGrid(bounds, this._slide, this._rise);
        let caret = this.entry.caretRect(this.entry.caret);
        let slide = this._slide;
        if (caret.x > right) slide = Math.fround(slide + Math.fround(caret.x - right)); else if (caret.x < left) slide = Math.fround(slide - Math.fround(left - caret.x));
        let rise = this._rise;
        if (caret.bottom > bottom) rise = Math.fround(rise + Math.fround(caret.bottom - bottom)); else if (caret.y < top) rise = Math.fround(rise - Math.fround(top - caret.y));
        slide = Math.min(slide, Math.fround(Math.fround(caret.x + this._slide) - left));
        rise = Math.min(rise, Math.fround(Math.fround(caret.y + this._rise) - top));
        slide = $eq$num$clamp(slide, 0, Math.max(0, Math.fround(this.widestEntryLine() - Math.fround(right - left))), 'single');
        rise = $eq$num$clamp(rise, 0, Math.max(0, Math.fround(Math.fround(Math.fround(this.entry.document.lineCount) * this.lineHeight) - Math.fround(bottom - top))), 'single');
        if (slide !== this._slide || rise !== this._rise) {
            this._slide = slide;
            this._rise = rise;
            this.entry.grid = this.cellGrid(bounds, slide, rise);
        }
        return this.entry.grid;
    }

    get carets(): Rect[] {
        if (!this.editing || this.entryView !== 'cell') return [];
        this.cellEditorGrid;
        let shown = this.editorBounds.intersect(this.body());
        let carets: Rect[] = [];
        for (const caret of $eq$collections$sequenceWalk(this.entry.carets)) {
            let clipped = caret.intersect(shown);
            if (clipped.width > 0 && clipped.height > 0) $eq$collections$listAdd(carets, clipped);
        }
        return carets;
    }

    get inputBounds(): Rect {
        let carets: any; 
        return (($0) => (($0 != null && $eq$collections$count($0) > 0) && (carets = $0, true)))(this.carets) ? $eq$collections$item(carets, 0) : this.boundsOf(new SheetRange(this._active));
    }

    refresh() {
        if (!$eq$equals(this._selection, this._refreshedSelection) && !this._selection.isSingleCell) this.moved = 'activeRange'; else if (!$eq$equals(this._active, this._refreshedActive)) this.moved = 'activeCell';
        let circular = this.circular;
        if (circular == null) this.circularNoticed = false; else if (!$eq$equals(circular, this._refreshedCircular)) this.circularNoticed = true; else if (!$eq$equals(this._active, this._refreshedActive) || !$eq$equals(this._selection, this._refreshedSelection)) this.circularNoticed = false;
        this._refreshedCircular = circular;
        this._refreshedActive = this._active;
        this._refreshedSelection = this._selection;
        this.refreshed?.();
    }

    selected() {
        return new SheetSelection(this.ranges, this._active);
    }

    restore(selection: SheetSelection) {
        $eq$collections$listClear(this._others);
        this._tabRun = null;
        for (let i = 0; i < ($eq$collections$count(selection.ranges) - 1 | 0); i = i + 1 | 0) $eq$collections$listAdd(this._others, $eq$collections$item(selection.ranges, i));
        this._selection = selection.range;
        this._active = selection.active;
    }

    select(range: SheetRange) {
        $eq$collections$listClear(this._others);
        this._tabRun = null;
        this.setActiveRange(range);
    }

    setActiveRange(range: SheetRange) {
        this._selection = new SheetRange(this.document.clamp(range.anchor), this.document.clamp(range.focus));
        this._active = this._selection.anchor;
    }

    keepActiveInRange() {
        return this._active = this._selection.contains(this._active) ? this._active : this._selection.anchor;
    }

    addRange(range: SheetRange) {
        $eq$collections$listAdd(this._others, this._selection);
        this.setActiveRange(range);
    }

    move(dRow: number, dCol: number, motion: $SheetMotionValue = 'cell', extend: boolean = false) {
        let from = extend ? this._selection.focus : this.activeCell;
        let landed = (() => { const $s = motion; if ($s === 'dataEdge') return this.dataEdge(from, dRow, dCol); if ($s === 'rowBoundary') return new CellRef(from.row, dCol < 0 ? 0 : this.document.cols - 1 | 0); if ($s === 'sheetBoundary') return dRow < 0 || dCol < 0 ? new CellRef(0, 0) : this.lastCellInUse(); return new CellRef(from.row + dRow | 0, from.col + dCol | 0); })();
        landed = this.document.clamp(landed);
        this.land(landed, extend);
        this._tabRun = null;
        this.reveal();
    }

    land(landed: CellRef, extend: boolean) {
        if (!extend) {
            $eq$collections$listClear(this._others);
            this._selection = new SheetRange(landed);
            this._active = landed;
            return;
        }
        this._selection = new SheetRange(this._selection.anchor, landed);
        this.keepActiveInRange();
    }

    movePage(direction: number, extend: boolean = false) {
        let scroll: any; 
        if (!((scroll = this.grid.scroll) != null)) return false;
        let at = extend ? this._selection.focus : this._active;
        let page = Math.max(this.document.rowSpans.extentOf(at.row), Math.fround(scroll.viewport.height - this.grid.headerHeight));
        let from = this.document.rowSpans.offsetOf(at.row);
        let row = this.document.rowSpans.indexAt(from + Math.sign(direction) * page);
        this.land(this.document.clamp(new CellRef(row, at.col)), extend);
        this.reveal();
        return true;
    }

    reveal() {
        this.revealVersion = this.revealVersion + 1 | 0;
        this.revealCell = this._active;
    }

    moveTo(cell: CellRef) {
        let landed = this.document.clamp(cell);
        $eq$collections$listClear(this._others);
        this._selection = new SheetRange(landed);
        this._active = landed;
        this._tabRun = null;
        this.reveal();
    }

    showActiveCell() {
        return this.reveal();
    }

    nextCorner() {
        let range = this._selection;
        let corners = [new CellRef(range.topRow, range.leftCol), new CellRef(range.topRow, range.rightCol), new CellRef(range.bottomRow, range.rightCol), new CellRef(range.bottomRow, range.leftCol)];
        let at = $eq$collections$arrayIndexOf(corners, this._active, true);
        let next = corners[0];
        if (at >= 0) {
            for (let step = 1; step <= 4; step = step + 1 | 0) {
                next = corners[(at + step | 0) % 4];
                if (!$eq$equals(next, this._active)) break;
            }
        }
        this._active = next;
        this.reveal();
    }

    movePageAcross(direction: number, extend: boolean = false) {
        let scroll: any; 
        if (!((scroll = this.grid.scroll) != null)) return false;
        let at = extend ? this._selection.focus : this._active;
        let page = Math.max(this.document.columnSpans.extentOf(at.col), Math.fround(scroll.viewport.width - this.grid.headerWidth));
        let from = this.document.columnSpans.offsetOf(at.col);
        let col = this.document.columnSpans.indexAt(from + Math.sign(direction) * page);
        this.land(this.document.clamp(new CellRef(at.row, col)), extend);
        this._tabRun = null;
        this.reveal();
        return true;
    }

    selectActiveRows() {
        let active = this._active;
        this.setActiveRange(this.rowBand(this._selection.anchor.row, this._selection.focus.row));
        this._active = active;
    }

    selectActiveColumns() {
        let active = this._active;
        this.setActiveRange(this.columnBand(this._selection.anchor.col, this._selection.focus.col));
        this._active = active;
    }

    selectRegionThenSheet() {
        let region = this.currentRegion(this._active);
        if ($eq$equals(region, this._selection) || region.isSingleCell && !this.document.hasValue(this._active)) {
            this.selectAll();
            return;
        }
        let active = this._active;
        this.select(region);
        this._active = active;
    }

    currentRegion(cell: CellRef) {
        let top = cell.row;
        let bottom = cell.row;
        let left = cell.col;
        let right = cell.col;
        let grew = null;
        do {
            grew = false;
            while (top > 0 && this.anyInUse(top - 1 | 0, left - 1 | 0, top - 1 | 0, right + 1 | 0)) {
                top = top - 1 | 0;
                grew = true;
            }
            while (bottom < (this.document.rows - 1 | 0) && this.anyInUse(bottom + 1 | 0, left - 1 | 0, bottom + 1 | 0, right + 1 | 0)) {
                bottom = bottom + 1 | 0;
                grew = true;
            }
            while (left > 0 && this.anyInUse(top - 1 | 0, left - 1 | 0, bottom + 1 | 0, left - 1 | 0)) {
                left = left - 1 | 0;
                grew = true;
            }
            while (right < (this.document.cols - 1 | 0) && this.anyInUse(top - 1 | 0, right + 1 | 0, bottom + 1 | 0, right + 1 | 0)) {
                right = right + 1 | 0;
                grew = true;
            }
        } while (grew);
        return new SheetRange(new CellRef(top, left), new CellRef(bottom, right));
    }

    anyInUse(top: number, left: number, bottom: number, right: number) {
        top = Math.max(0, top);
        left = Math.max(0, left);
        bottom = Math.min(this.document.rows - 1 | 0, bottom);
        right = Math.min(this.document.cols - 1 | 0, right);
        for (let row = top; row <= bottom; row = row + 1 | 0) for (let col = left; col <= right; col = col + 1 | 0) if (this.document.hasValue(new CellRef(row, col))) return true;
        return false;
    }

    static coveredBefore(ranges: SheetRange[], before: number, cell: CellRef) {
        for (let i = 0; i < before; i = i + 1 | 0) if ($eq$collections$item(ranges, i).contains(cell)) return true;
        return false;
    }

    sameRanges(ranges: SheetRange[]) {
        if ($eq$collections$count(ranges) !== this._summaryRanges.length) return false;
        for (let i = 0; i < $eq$collections$count(ranges); i = i + 1 | 0) if (!$eq$equals($eq$collections$item(ranges, i), this._summaryRanges[i])) return false;
        return true;
    }

    lastCellInUse() {
        if (this._lastInUseAt === this.document.version) return this._lastInUse;
        let row = 0;
        let col = 0;
        for (const key of $eq$collections$sequenceWalk(this.document.cells.keys())) {
            let cell = CellRef.fromKey(key);
            row = Math.max(row, cell.row);
            col = Math.max(col, cell.col);
        }
        this._lastInUse = new CellRef(row, col);
        this._lastInUseAt = this.document.version;
        return this._lastInUse;
    }

    dataEdge(from: CellRef, dRow: number, dCol: number) {
        let cell = from;
        let next = new CellRef(cell.row + dRow | 0, cell.col + dCol | 0);
        if (!this.inBounds(next)) return cell;
        if (this.document.hasValue(cell) && this.document.hasValue(next)) {
            while (this.inBounds(next) && this.document.hasValue(next)) {
                cell = next;
                next = new CellRef(cell.row + dRow | 0, cell.col + dCol | 0);
            }
            return cell;
        }
        cell = next;
        while (this.inBounds(cell) && !this.document.hasValue(cell)) cell = new CellRef(cell.row + dRow | 0, cell.col + dCol | 0);
        return this.inBounds(cell) ? cell : this.edge(from, dRow, dCol);
    }

    edge(from: CellRef, dRow: number, dCol: number) {
        return new CellRef(dRow === 0 ? from.row : dRow < 0 ? 0 : this.document.rows - 1 | 0, dCol === 0 ? from.col : dCol < 0 ? 0 : this.document.cols - 1 | 0);
    }

    inBounds(cell: CellRef) {
        return cell.row >= 0 && cell.row < this.document.rows && cell.col >= 0 && cell.col < this.document.cols;
    }

    step(dRow: number, dCol: number) {
        if (this._selection.isSingleCell) {
            if (dRow === 0 && dCol > 0) {
                let run: any; 
                let start = (run = this._tabRun) != null && $eq$equals(run[1], this._active) ? run[0] : this._active.col;
                this.move(0, dCol);
                this._tabRun = [start, this._active];
                return;
            }
            let ended: any; 
            if (dRow > 0 && dCol === 0 && (ended = this._tabRun) != null && $eq$equals(ended[1], this._active)) {
                this.moveTo(new CellRef(this._active.row + dRow | 0, ended[0]));
                return;
            }
            this.move(dRow, dCol);
            return;
        }
        let range = this._selection;
        let row = this._active.row;
        let col = this._active.col;
        if (dCol !== 0) {
            col = col + dCol | 0;
            if (col > range.rightCol) {
                col = range.leftCol;
                row = row === range.bottomRow ? range.topRow : row + 1 | 0;
            } else if (col < range.leftCol) {
                col = range.rightCol;
                row = row === range.topRow ? range.bottomRow : row - 1 | 0;
            }
        } else {
            row = row + dRow | 0;
            if (row > range.bottomRow) {
                row = range.topRow;
                col = col === range.rightCol ? range.leftCol : col + 1 | 0;
            } else if (row < range.topRow) {
                row = range.bottomRow;
                col = col === range.leftCol ? range.rightCol : col - 1 | 0;
            }
        }
        this._active = new CellRef(row, col);
        this.reveal();
    }

    selectRows(anchor: number, focus: number, add: boolean) {
        let band = this.rowBand(anchor, focus);
        if (add) this.addRange(band); else this.select(band);
        this._active = this.document.clamp(new CellRef(anchor, this.firstColumnShown()));
    }

    selectCols(anchor: number, focus: number, add: boolean) {
        let band = this.columnBand(anchor, focus);
        if (add) this.addRange(band); else this.select(band);
        this._active = this.document.clamp(new CellRef(this.firstRowShown(), anchor));
    }

    rowBand(anchor: number, focus: number) {
        return new SheetRange(new CellRef(anchor, 0), new CellRef(focus, this.document.cols - 1 | 0));
    }

    columnBand(anchor: number, focus: number) {
        return new SheetRange(new CellRef(0, anchor), new CellRef(this.document.rows - 1 | 0, focus));
    }

    firstRowShown() {
        return this.document.rowSpans.indexAt(this.grid.offset.down);
    }

    firstColumnShown() {
        return this.document.columnSpans.indexAt(this.grid.offset.across);
    }

    selectAll() {
        $eq$collections$listClear(this._others);
        this._selection = new SheetRange(new CellRef(0, 0), new CellRef(this.document.rows - 1 | 0, this.document.cols - 1 | 0));
        this._active = this.document.clamp(this._active);
    }

    selectTo(cell: CellRef) {
        return this._selection = new SheetRange(this._selection.anchor, this.document.clamp(cell));
    }

    adds(modifiers: number) {
        return this.addingRanges || (modifiers & 4) !== 0;
    }

    beginEdit(seed: string, mode: $SheetEditModeValue) {
        this.editing = true;
        this.editMode = mode;
        this.entryView = 'cell';
        this._slide = 0;
        this._rise = 0;
        this.entry.document = CodeDocument.fromText(seed);
        this.entry.selection = new CodeRange(this.entry.document.end);
    }

    enterEditMode() {
        if (this.editing) this.editMode = 'edit';
    }

    holdEntryIn(view: $SheetEntryViewValue) {
        this.entryView = view;
        this.useView();
    }

    useView() {
        if (this.entryView === 'formulaBar') this.entry.grid = this.formulaBar.grid; else this.cellEditorGrid;
    }

    goTo(reference: string) {
        let range!: SheetRange; 
        if (!SheetReference$tryParse(reference, this.document.rows, this.document.cols, { get v() { return range; }, set v($v) { range = $v; } })) return false;
        if (!this.closeEntry()) return false;
        $eq$collections$listClear(this._others);
        this._selection = range;
        this._active = range.topLeft;
        this.reveal();
        this.focusNode.requestFocus();
        return true;
    }

    toggleEditMode() {
        if (this.editing) this.editMode = this.editMode === 'edit' ? 'enter' : 'edit';
    }

    commitEdit() {
        if (!this.editing) return false;
        let input: any; 
        if (!this.accept(this.entry.document.text, { get v() { return input; }, set v($v) { input = $v; } })) return false;
        let changed = this.setCell(this.activeCell, input);
        this.endEdit();
        return changed;
    }

    closeEntry() {
        if (this.editing) this.commitEdit();
        return !this.editing;
    }

    accept(typed: string, input: { v: string }) {
        input.v = typed;
        this._refusal = 'none';
        let calculator: any; 
        if (!((calculator = this.document.calculator) != null) || !calculator.claims(typed)) return true;
        let reading = calculator.store(typed);
        if (reading.problem === 'none') {
            input.v = reading.input;
            return true;
        }
        this._refused = typed;
        this._refusal = reading.problem;
        return false;
    }

    cancelEdit() {
        if (this.editing) this.endEdit();
    }

    fillSelectionWithEntry() {
        if (!this.editing) return false;
        let value: any; 
        if (!this.accept(this.entry.document.text, { get v() { return value; }, set v($v) { value = $v; } })) return false;
        this.endEdit();
        return this.fillSelection(value);
    }

    endEdit() {
        this.endCopy();
        this.leavePoint();
        this.editing = false;
        this._refusal = 'none';
        this.entryView = 'cell';
        this.entry.document = CodeDocument.fromText('');
    }

    pointedRange() {
        return (() => { const $s = this._pointBand; if ($s === 'cols') return this.columnBand(this._pointAnchor.col, this._pointFocus.col); if ($s === 'rows') return this.rowBand(this._pointAnchor.row, this._pointFocus.row); return new SheetRange(this._pointAnchor, this._pointFocus); })();
    }

    pointedText() {
        let range = this.pointedRange();
        let bottomRight = new CellRef(range.bottomRow, range.rightCol);
        return (() => { const $s = this._pointBand; if ($s === 'cols') return CellRef.columnName(range.leftCol) + ':' + CellRef.columnName(range.rightCol); if ($s === 'rows') return $eq$text$plain(range.topRow + 1 | 0, 'int32') + ':' + $eq$text$plain(range.bottomRow + 1 | 0, 'int32'); return range.isSingleCell ? range.topLeft.toA1() : range.topLeft.toA1() + ':' + bottomRight.toA1(); })();
    }

    writePointed() {
        let span = $eq$nullable$value(this._pointSpan!);
        this.entry.apply(span, this.pointedText());
        this._pointSpan = new CodeRange(span.start, this.entry.caret);
    }

    startPoint(slot: CodeRange, anchor: CellRef, focus: CellRef, band: $SheetAxisValue | null) {
        this.editMode = 'point';
        this._pointSpan = slot;
        this._pointAnchor = anchor;
        this._pointFocus = focus;
        this._pointBand = band;
        this.writePointed();
    }

    leavePoint() {
        if (this.editMode === 'point') this.editMode = this.entryView === 'formulaBar' ? 'edit' : 'enter';
    }

    stepped(from: CellRef, dRow: number, dCol: number, dataEdge: boolean) {
        return this.document.clamp(dataEdge ? this.dataEdge(from, dRow, dCol) : new CellRef(from.row + dRow | 0, from.col + dCol | 0));
    }

    pointByKey(dRow: number, dCol: number, extend: boolean, dataEdge: boolean) {
        if (!this.editing) return false;
        if (this.editMode === 'point' && !(this._pointSpan == null)) {
            let landed = this.stepped(this._pointFocus, dRow, dCol, dataEdge);
            this._pointBand = null;
            if (!extend) this._pointAnchor = landed;
            this._pointFocus = landed;
            this.writePointed();
        } else {
            if (this.editMode !== 'enter' || !this.assisted || (($0) => ($0 != null && $0.isOpen === true && $0.isDrawn === true))(this.entry.completion)) return false;
            let slot: any; 
            if (!((slot = this.pointSlot()) != null)) return false;
            let edited = this.activeCell;
            let first = this.stepped(edited, dRow, dCol, dataEdge);
            this.startPoint(slot, extend ? edited : first, first, null);
        }
        this.revealVersion = this.revealVersion + 1 | 0;
        this.revealCell = this._pointFocus;
        return true;
    }

    pointSlot() {
        let selection = this.entry.selection;
        let slot: any; 
        if (!((slot = (this.assist!).referenceSlot(this.entry.document.text, selection.start)) != null)) return null;
        return selection.isEmpty ? slot : new CodeRange(selection.start, selection.end);
    }

    pointsByPress() {
        return this.assisted && (this.editMode === 'point' || !(this.pointSlot() == null));
    }

    pressBegins() {
        return this._hintAtPress = this.entryView === 'formulaBar' && this.entry.signatureHelp.isOpen;
    }

    pointByPress(band: $SheetAxisValue | null, cell: CellRef, stretch: boolean) {
        let resume = this._hintAtPress;
        if (this.editMode !== 'point' || this._pointSpan == null) {
            this.startPoint($eq$nullable$value(this.pointSlot()!), cell, cell, band);
        } else {
            if (!stretch || this._pointBand !== band) {
                this._pointBand = band;
                this._pointAnchor = cell;
            }
            this._pointFocus = cell;
            this.writePointed();
        }
        this._pointing = true;
        if (this.entryView === 'formulaBar') this.formulaBar.focusNode.requestFocus();
        if (resume) this.entry.signatureHelp.invoke();
    }

    cycleAnchor() {
        if (!this.assisted) return false;
        let before = this.entry.document.text;
        let pointed = this.editMode === 'point' ? this._pointSpan : null;
        let [text, selected] = (this.assist!).cycleAnchor(before, pointed ?? this.entry.selection);
        if (text === before) return true;
        this.useView();
        let start = 0;
        while (start < before.length && start < text.length && before[start] === text[start]) start = start + 1 | 0;
        let end = 0;
        while (end < (before.length - start | 0) && end < (text.length - start | 0) && before[(before.length - 1 | 0) - end | 0] === text[(text.length - 1 | 0) - end | 0]) end = end + 1 | 0;
        let document = this.entry.document;
        this.entry.apply(new CodeRange(document.positionOf(start), document.positionOf(before.length - end | 0)), $eq$text$substring(text, start, (text.length - end | 0) - start | 0));
        this.entry.selection = selected;
        if (!(pointed == null)) this._pointSpan = selected;
        return true;
    }

    typeNow(time: boolean) {
        let text = $eq$text$format(this.document.now(), time ? 't' : 'd');
        if (!this.editing) this.beginEdit(text, 'enter'); else {
            this.leavePoint();
            this.entry.insert(text);
        }
    }

    breakLine() {
        if (!this.editing) return;
        this.leavePoint();
        this.entry.insert('\n');
    }

    setCell(cell: CellRef, value: string) {
        cell = this.document.clamp(cell);
        let old = this.document.snapshot(cell);
        if (old.input === value) return false;
        let selected = this.selected();
        {
            const $disposable = this.document.beginStep();
            try {
                this.document.setCell(cell, value);
            } finally {
                if ($disposable && typeof $disposable.dispose === 'function') {
                    $disposable.dispose();
                }
            }
        }
        let $n2: SheetEdit; 
        let edit = ($n2 = new SheetEdit(), $n2.kind = 'setCells', $n2.before = [old], $n2.after = [this.document.snapshot(cell)], $n2.rowsBefore = this.document.rows, $n2.colsBefore = this.document.cols, $n2.selectionBefore = selected, $n2.selectionAfter = selected, $n2);
        this.commit(edit);
        return true;
    }

    clearSelection() {
        return this.fillRanges('');
    }

    fillSelection(value: string) {
        return this.fillRanges(value);
    }

    fillRanges(value: string) {
        let selected = this.selected();
        let write = new SheetWrite(this.document, selected);
        {
            const $disposable = this.document.beginStep();
            try {
                for (const range of $eq$collections$sequenceWalk(this.ranges)) write.putRange(range, value, this._active);
            } finally {
                if ($disposable && typeof $disposable.dispose === 'function') {
                    $disposable.dispose();
                }
            }
        }
        if (write.isEmpty) return false;
        write.settle();
        write.edit.selectionAfter = selected;
        this.commit(write.edit);
        return true;
    }

    insert(axis: $SheetAxisValue, at: number, count: number = 1) {
        if (count < 1 || at < 0 || !this.document.hasRoom(axis, at, count)) return false;
        this.restructure(axis, at, count);
        return true;
    }

    delete(axis: $SheetAxisValue, at: number, count: number = 1) {
        let deleted = Math.min(count, (axis === 'rows' ? this.document.rows : this.document.cols) - at | 0);
        if (deleted < 1 || at < 0) return false;
        this.restructure(axis, at, -deleted | 0);
        return true;
    }

    restructure(axis: $SheetAxisValue, at: number, delta: number) {
        this.endCopy();
        let inserting = delta > 0;
        let $n3: SheetEdit; 
        let edit = ($n3 = new SheetEdit(), $n3.kind = axis === 'rows' ? inserting ? 'insertRows' : 'deleteRows' : inserting ? 'insertCols' : 'deleteCols', $n3.at = at, $n3.count = $eq$num$abs(delta, 32), $n3.rowsBefore = this.document.rows, $n3.colsBefore = this.document.cols, $n3.selectionBefore = this.selected(), $n3);
        {
            const $disposable = this.document.beginStep();
            try {
                this.document.shift(axis, at, delta, edit);
            } finally {
                if ($disposable && typeof $disposable.dispose === 'function') {
                    $disposable.dispose();
                }
            }
        }
        this.document.settle(edit);
        if (!inserting) {
            for (let i = 0; i < this._others.length; i = i + 1 | 0) $eq$collections$listSet(this._others, i, new SheetRange(this.document.clamp(this._others[i].anchor), this.document.clamp(this._others[i].focus)));
            this.setActiveRange(this._selection);
        }
        edit.selectionAfter = this.selected();
        this.commit(edit);
    }

    resize(axis: $SheetAxisValue, index: number, size: number) {
        let old = axis === 'rows' ? this.document.rowHeight(index) : this.document.colWidth(index);
        if (Math.abs(Math.fround(old - size)) < Math.fround(0.01)) return;
        if (axis === 'rows') this.document.setRowHeight(index, size); else this.document.setColWidth(index, size);
        let selected = this.selected();
        let $n4: SheetEdit; 
        this.commit(($n4 = new SheetEdit(), $n4.kind = axis === 'rows' ? 'resizeRow' : 'resizeCol', $n4.at = index, $n4.oldSize = old, $n4.newSize = axis === 'rows' ? this.document.rowHeight(index) : this.document.colWidth(index), $n4.rowsBefore = this.document.rows, $n4.colsBefore = this.document.cols, $n4.selectionBefore = selected, $n4.selectionAfter = selected, $n4));
    }

    copyText() {
        return this.editing ? this.entry.document.textIn(this.entry.selection) : this.copy();
    }

    copy() {
        let copy = new SheetCopy(this.document, this._selection, false);
        if (copy.text.length > 0) this._copy = copy;
        return copy.text;
    }

    endCopy() {
        return this._copy = null;
    }

    cut() {
        if (this.editing) {
            if (this.entry.selection.isEmpty) return '';
            this.leavePoint();
            return this.entry.cut();
        }
        let cut = new SheetCopy(this.document, this._selection, true);
        if (cut.text.length === 0) return '';
        this.clearSelection();
        this._copy = cut;
        return cut.text;
    }

    async pasteFromAsync(clipboard: any) {
        let pasted: any; 
        if ((($0) => !((($0 != null && $0.length > 0) && (pasted = $0, true))))(await clipboard.readAsync())) return;
        this.paste(pasted);
        this.refresh();
    }

    paste(text: string) {
        if (this.editing) {
            this.leavePoint();
            return this.entry.paste(text);
        }
        let copy = !(this._copy == null) && this._copy.matches(text) ? this._copy : null;
        if ((copy != null && copy.consumed === true)) return false;
        let grid = copy == null ? TsvCodec$parse(text) : [];
        let rows = copy == null ? grid.length : copy.rows;
        if (rows === 0) return false;
        copy?.consume();
        this._copy = copy;
        let origin = this._selection.topLeft;
        let cols = copy == null ? 0 : copy.cols;
        for (const line of $eq$collections$listWalk(grid)) cols = Math.max(cols, line.length);
        let write = new SheetWrite(this.document, this.selected());
        if ((origin.row + rows | 0) > this.document.rows) this.document.rows = origin.row + rows | 0;
        if ((origin.col + cols | 0) > this.document.cols) this.document.cols = origin.col + cols | 0;
        let landed = new SheetRange(origin, this.document.clamp(new CellRef((origin.row + rows | 0) - 1 | 0, (origin.col + cols | 0) - 1 | 0)));
        {
            const $disposable = this.document.beginStep();
            try {
                copy?.pasteInto(this.document, landed, write);
                for (let r = 0; r < grid.length; r = r + 1 | 0) {
                    let line = grid[r];
                    for (let c = 0; c < line.length; c = c + 1 | 0) {
                        let cell = new CellRef(origin.row + r | 0, origin.col + c | 0);
                        if (this.inBounds(cell)) write.put(cell, line[c]);
                    }
                }
            } finally {
                if ($disposable && typeof $disposable.dispose === 'function') {
                    $disposable.dispose();
                }
            }
        }
        return this.landed(write, landed, origin);
    }

    landed(write: SheetWrite, selection: SheetRange, active: CellRef) {
        write.settle();
        $eq$collections$listClear(this._others);
        this._selection = selection;
        this._active = active;
        this.reveal();
        if (write.isEmpty) return false;
        write.edit.selectionAfter = this.selected();
        let kept = this._copy;
        this.commit(write.edit);
        this._copy = kept;
        return true;
    }

    moveRange(source: SheetRange, to: CellRef) {
        let target = new SheetRange(to, new CellRef((to.row + source.rowCount | 0) - 1 | 0, (to.col + source.colCount | 0) - 1 | 0));
        if ($eq$equals(to, source.topLeft) || !this.inBounds(to) || !this.inBounds(target.focus)) return false;
        this.endCopy();
        let inputs: any = $eq$collections$dictionary<bigint, string>();
        let moving = this.document.heldIn(source);
        for (const cell of $eq$collections$listWalk(moving)) $eq$mapSet(inputs, cell.key, '');
        for (const cell of $eq$collections$listWalk(this.document.heldIn(target))) $eq$mapSet(inputs, cell.key, '');
        for (const cell of $eq$collections$listWalk(moving)) $eq$mapSet(inputs, new CellRef((cell.row + to.row | 0) - source.topRow | 0, (cell.col + to.col | 0) - source.leftCol | 0).key, this.document.getCell(cell));
        let calculator: any; 
        if ((calculator = this.document.calculator) != null) {
            for (const formula of $eq$collections$sequenceWalk(calculator.move(source.onTheGrid(this.document.rows, this.document.cols), to))) $eq$mapSet(inputs, formula.cell.key, formula.input);
        }
        let write = new SheetWrite(this.document, this.selected());
        {
            const $disposable = this.document.beginStep();
            try {
                for (const [key, input] of inputs) write.put(CellRef.fromKey(key), input);
            } finally {
                if ($disposable && typeof $disposable.dispose === 'function') {
                    $disposable.dispose();
                }
            }
        }
        return this.landed(write, target, to);
    }

    beginFill() {
        this.fillSource = this._selection;
        this.fillTarget = null;
        this.fillClear = null;
    }

    updateFill(at: CellRef) {
        let source: any; 
        if (!((source = this.fillSource) != null)) return;
        at = this.document.clamp(at);
        let dRow = at.row < source.topRow ? at.row - source.topRow | 0 : at.row > source.bottomRow ? at.row - source.bottomRow | 0 : 0;
        let dCol = at.col < source.leftCol ? at.col - source.leftCol | 0 : at.col > source.rightCol ? at.col - source.rightCol | 0 : 0;
        this.fillClear = null;
        if (dRow === 0 && dCol === 0) {
            this.fillTarget = null;
            let rows = source.bottomRow - at.row | 0;
            let cols = source.rightCol - at.col | 0;
            if (rows > 0 && rows >= cols) this.fillClear = new SheetRange(new CellRef(at.row + 1 | 0, source.leftCol), new CellRef(source.bottomRow, source.rightCol)); else if (cols > 0) this.fillClear = new SheetRange(new CellRef(source.topRow, at.col + 1 | 0), new CellRef(source.bottomRow, source.rightCol));
            return;
        }
        this.fillTarget = $eq$num$abs(dRow, 32) >= $eq$num$abs(dCol, 32) ? dRow > 0 ? new SheetRange(new CellRef(source.bottomRow + 1 | 0, source.leftCol), new CellRef(at.row, source.rightCol)) : new SheetRange(new CellRef(at.row, source.leftCol), new CellRef(source.topRow - 1 | 0, source.rightCol)) : dCol > 0 ? new SheetRange(new CellRef(source.topRow, source.rightCol + 1 | 0), new CellRef(source.bottomRow, at.col)) : new SheetRange(new CellRef(source.topRow, at.col), new CellRef(source.bottomRow, source.leftCol - 1 | 0));
    }

    commitFill(swapped: boolean = false) {
        let source = this.fillSource;
        let target = this.fillTarget;
        let clear = this.fillClear;
        this.fillSource = null;
        this.fillTarget = null;
        this.fillClear = null;
        let kept: any; let gone: any; 
        if ((kept = source) != null && (gone = clear) != null) return this.clearBack(kept, gone);
        if (source == null || target == null) return false;
        let selectionBefore = this.selected();
        $eq$collections$listClear(this._others);
        this._selection = new SheetRange(new CellRef(Math.min($eq$nullable$value(source).topRow, $eq$nullable$value(target).topRow), Math.min($eq$nullable$value(source).leftCol, $eq$nullable$value(target).leftCol)), new CellRef(Math.max($eq$nullable$value(source).bottomRow, $eq$nullable$value(target).bottomRow), Math.max($eq$nullable$value(source).rightCol, $eq$nullable$value(target).rightCol)));
        this._active = $eq$nullable$value(source).topLeft;
        return this.fill($eq$nullable$value(source), $eq$nullable$value(target), selectionBefore, true, swapped);
    }

    clearBack(source: SheetRange, gone: SheetRange) {
        let write = new SheetWrite(this.document, this.selected());
        {
            const $disposable = this.document.beginStep();
            try {
                write.putRange(gone, '');
            } finally {
                if ($disposable && typeof $disposable.dispose === 'function') {
                    $disposable.dispose();
                }
            }
        }
        write.settle();
        $eq$collections$listClear(this._others);
        this._selection = gone.topRow > source.topRow ? new SheetRange(source.topLeft, new CellRef(gone.topRow - 1 | 0, source.rightCol)) : new SheetRange(source.topLeft, new CellRef(source.bottomRow, gone.leftCol - 1 | 0));
        this._active = source.topLeft;
        this.reveal();
        if (write.isEmpty) {
            this.refresh();
            return false;
        }
        write.edit.selectionAfter = this.selected();
        this.commit(write.edit);
        return true;
    }

    fillToData() {
        let source = this._selection;
        let beside = source.leftCol > 0 && this.document.hasValue(new CellRef(source.topRow, source.leftCol - 1 | 0)) ? source.leftCol - 1 | 0 : source.rightCol + 1 | 0;
        if (beside >= this.document.cols || !this.document.hasValue(new CellRef(source.topRow, beside))) return false;
        let last = source.topRow;
        while ((last + 1 | 0) < this.document.rows && this.document.hasValue(new CellRef(last + 1 | 0, beside))) last = last + 1 | 0;
        if (last <= source.bottomRow) return false;
        this.fillSource = source;
        this.fillTarget = new SheetRange(new CellRef(source.bottomRow + 1 | 0, source.leftCol), new CellRef(last, source.rightCol));
        this.fillClear = null;
        return this.commitFill();
    }

    cancelFill() {
        this.fillSource = null;
        this.fillTarget = null;
        this.fillClear = null;
    }

    fill(source: SheetRange, target: SheetRange, selectionBefore: SheetSelection | null = null, series: boolean = false, swapped: boolean = false) {
        let down = target.topRow > source.bottomRow || target.bottomRow < source.topRow;
        let lines: any = $eq$collections$dictionary<number, SheetSeries | null>();
        let write = new SheetWrite(this.document, selectionBefore ?? this.selected());
        let sourceRows = (source.bottomRow - source.topRow | 0) + 1 | 0;
        let sourceCols = (source.rightCol - source.leftCol | 0) + 1 | 0;
        {
            const $disposable = this.document.beginStep();
            try {
                for (let cell = target.topLeft; target.contains(cell); cell = target.after(cell)) {
                    if (!this.inBounds(cell) || source.contains(cell)) continue;
                    let line = down ? cell.col : cell.row;
                    if (series && !lines.has(line)) $eq$mapSet(lines, line, this.line(source, line, down, swapped));
                    let run = series ? $eq$mapGet(lines, line) : null;
                    if (!(run == null)) {
                        write.put(cell, run.at(down ? cell.row - source.topRow | 0 : cell.col - source.leftCol | 0));
                        continue;
                    }
                    let from = new CellRef(source.topRow + SheetController.mod(cell.row - source.topRow | 0, sourceRows) | 0, source.leftCol + SheetController.mod(cell.col - source.leftCol | 0, sourceCols) | 0);
                    write.put(cell, this.document.relocated(this.document.getCell(from), from, cell));
                }
            } finally {
                if ($disposable && typeof $disposable.dispose === 'function') {
                    $disposable.dispose();
                }
            }
        }
        if (write.isEmpty) return false;
        write.settle();
        write.edit.selectionAfter = this.selected();
        this.commit(write.edit);
        this.reveal();
        return true;
    }

    static mod(value: number, size: number) {
        return $eq$num$intRem($eq$num$intRem(value, size) + size | 0, size);
    }

    line(source: SheetRange, line: number, down: boolean, swapped: boolean) {
        let inputs: string[] = [];
        let values: SheetValue[] = [];
        let first = down ? source.topRow : source.leftCol;
        let last = down ? source.bottomRow : source.rightCol;
        for (let at = first; at <= last; at = at + 1 | 0) {
            let cell = down ? new CellRef(at, line) : new CellRef(line, at);
            let input = this.document.getCell(cell);
            if (this.document.claims(input)) return null;
            $eq$collections$listAdd(inputs, input);
            $eq$collections$listAdd(values, this.document.getValue(cell));
        }
        return new SheetSeries(inputs, values, this.document.reader, !swapped);
    }

    fillDown() {
        let selection = this._selection;
        if (selection.topRow === selection.bottomRow) {
            if (selection.topRow === 0) return false;
            let above = new SheetRange(new CellRef(selection.topRow - 1 | 0, selection.leftCol), new CellRef(selection.topRow - 1 | 0, selection.rightCol));
            return this.fill(above, selection);
        }
        let first = new SheetRange(new CellRef(selection.topRow, selection.leftCol), new CellRef(selection.topRow, selection.rightCol));
        return this.fill(first, selection);
    }

    fillRight() {
        let selection = this._selection;
        if (selection.leftCol === selection.rightCol) {
            if (selection.leftCol === 0) return false;
            let left = new SheetRange(new CellRef(selection.topRow, selection.leftCol - 1 | 0), new CellRef(selection.bottomRow, selection.leftCol - 1 | 0));
            return this.fill(left, selection);
        }
        let first = new SheetRange(new CellRef(selection.topRow, selection.leftCol), new CellRef(selection.bottomRow, selection.leftCol));
        return this.fill(first, selection);
    }

    cellAt(point: Point) {
        let offset = this.grid.offset;
        let across = Math.max(Math.fround(point.x - this.grid.headerWidth), 0) + offset.across;
        let down = Math.max(Math.fround(point.y - this.grid.headerHeight), 0) + offset.down;
        return this.document.clamp(new CellRef(this.document.rowSpans.indexAt(down), this.document.columnSpans.indexAt(across)));
    }

    fillHandleCorner() {
        let offset = this.grid.offset;
        return new Point(Math.fround((this.grid.headerWidth + this.document.columnSpans.offsetOf(this._selection.rightCol + 1 | 0) - offset.across)), Math.fround((this.grid.headerHeight + this.document.rowSpans.offsetOf(this._selection.bottomRow + 1 | 0) - offset.down)));
    }

    boundsOf(range: SheetRange) {
        let offset = this.grid.offset;
        let left = this.grid.headerWidth + this.document.columnSpans.offsetOf(range.leftCol) - offset.across;
        let top = this.grid.headerHeight + this.document.rowSpans.offsetOf(range.topRow) - offset.down;
        let right = this.grid.headerWidth + this.document.columnSpans.offsetOf(range.rightCol + 1 | 0) - offset.across;
        let bottom = this.grid.headerHeight + this.document.rowSpans.offsetOf(range.bottomRow + 1 | 0) - offset.down;
        return new Rect(Math.fround(left), Math.fround(top), Math.fround((right - left)), Math.fround((bottom - top)));
    }

    lastInView() {
        let scroll: any; 
        if (!((scroll = this.grid.scroll) != null) || scroll.viewport.width <= 0 || scroll.viewport.height <= 0) return new CellRef(this.document.rows - 1 | 0, this.document.cols - 1 | 0);
        let offset = this.grid.offset;
        let across = offset.across + Math.max(0, Math.fround(scroll.viewport.width - this.grid.headerWidth)) - 0.5;
        let down = offset.down + Math.max(0, Math.fround(scroll.viewport.height - this.grid.headerHeight)) - 0.5;
        return this.document.clamp(new CellRef(this.document.rowSpans.indexAt(down), this.document.columnSpans.indexAt(across)));
    }

    widestEntryLine() {
        let measure: any; 
        if (!((measure = this.grid.measure) != null)) return 0;
        let document = this.entry.document;
        if ((document === this._widestOf) && (measure === this._widestBy)) return this._widest;
        let widest = 0;
        for (let line = 0; line < document.lineCount; line = line + 1 | 0) widest = Math.max(widest, measure(document.line(line)));
        this._widestOf = document;
        this._widestBy = measure;
        this._widest = widest;
        return widest;
    }

    cellGrid(bounds: Rect, slide: number, rise: number) {
        let padding = this.grid.cellPadding.resolve(SpaceScale.default);
        let origin = new Point(Math.fround(Math.fround(bounds.x + padding.start) - slide), Math.fround(Math.fround(bounds.y + padding.top) - rise));
        let measure: any; 
        return (measure = this.grid.measure) != null ? new CodeGrid(origin, new Size(Math.max(measure(' '), 4), this.lineHeight), undefined, measure) : new CodeGrid(origin, new Size(8, this.lineHeight));
    }

    useCellView() {
        this.entryView = 'cell';
        this.cellEditorGrid;
    }

    inEditor(position: Point) {
        return this.editing && this.editorBounds.contains(position);
    }

    onFillHandle(position: Point) {
        if (this.editing) return false;
        let corner = this.fillHandleCorner();
        return corner.x > this.grid.headerWidth && corner.y > this.grid.headerHeight && Math.abs(Math.fround(position.x - corner.x)) <= SheetController.fillHandleGrab && Math.abs(Math.fround(position.y - corner.y)) <= SheetController.fillHandleGrab;
    }

    cursorAt(position: Point) {
        return this.inEditor(position) ? 'text' : this.onFillHandle(position) ? 'crosshair' : 'default';
    }

    handleKey(key: string, modifiers: number, convention: $KeyboardConventionValue, clipboard: any) {
        return SheetKeymap$handle(this, key, modifiers, convention, clipboard);
    }

    claimsEscape(_convention: $KeyboardConventionValue) {
        return SheetKeymap$claimsEscape(this);
    }

    handleText(text: string) {
        if (text.length === 0) return false;
        this.tabReleased = false;
        if (!this.editing) this.beginEdit('', 'enter');
        this.useCellView();
        this.leavePoint();
        if (!this.entry.handleText(text)) return false;
        this.complete();
        return true;
    }

    complete() {
        let document = this.entry.document;
        let end = document.end;
        if (document.lineCount !== 1 || !$eq$equals(this.entry.selection, new CodeRange(end, end))) return;
        let typed = document.text;
        if ($eq$text$trim(typed).length === 0 || this.document.reader.read(typed).isNumeric) return;
        let calculator: any; 
        if ((calculator = this.document.calculator) != null && calculator.claims(typed)) return;
        let found: string | null = null;
        for (const candidate of $eq$collections$listWalk(this.columnTexts(this.activeCell))) {
            if (candidate.length <= typed.length || !$eq$text$startsWith(candidate, typed, 'ordinalIgnoreCase')) continue;
            if (found == null) found = candidate; else if (!$eq$text$equals(found, candidate, 'ordinalIgnoreCase')) return;
        }
        if (found == null) return;
        this.entry.apply(new CodeRange(CodePosition.start, end), found);
        this.entry.selection = new CodeRange(new CodePosition(0, typed.length), this.entry.document.end);
    }

    columnTexts(cell: CellRef) {
        let texts: string[] = [];
        for (let row = cell.row - 1 | 0; row >= 0 && (cell.row - row | 0) <= SheetController.completionReach; row = row - 1 | 0) {
            let at = new CellRef(row, cell.col);
            if (!this.document.hasValue(at)) break;
            if (this.isWord(at)) $eq$collections$listAdd(texts, this.document.getCell(at));
        }
        for (let row = cell.row + 1 | 0; row < this.document.rows && (row - cell.row | 0) <= SheetController.completionReach; row = row + 1 | 0) {
            let at = new CellRef(row, cell.col);
            if (!this.document.hasValue(at)) break;
            if (this.isWord(at)) $eq$collections$listAdd(texts, this.document.getCell(at));
        }
        return texts;
    }

    isWord(at: CellRef) {
        let calculator: any; 
        return this.document.getValue(at).kind === 'text' && !((calculator = this.document.calculator) != null && calculator.claims(this.document.getCell(at)));
    }

    setComposition(text: string) {
        if (!this.editing) {
            if (text.length === 0) return false;
            this.tabReleased = false;
            this.beginEdit('', 'enter');
        }
        this.useCellView();
        if (text.length > 0) this.leavePoint();
        return this.entry.setComposition(text);
    }

    body() {
        let scroll: any; 
        return (scroll = this.grid.scroll) != null && scroll.viewport.width > 0 && scroll.viewport.height > 0 ? Rect.fromLTRB(this.grid.headerWidth, this.grid.headerHeight, scroll.viewport.width, scroll.viewport.height) : this.editorBounds;
    }

    keyboardMoved() {
        if (this.focusNode.hasFocus) this.tabReleased = false; else if (this.editing && this.entryView === 'cell') this.entry.keyboardLeft();
    }

    static notACellsCommand(command: $CodeCommandValue) {
        return (((((((((((((((command === 'indent' || command === 'outdent') || command === 'toggleLineComment') || command === 'moveLinesUp') || command === 'moveLinesDown') || command === 'copyLinesUp') || command === 'copyLinesDown') || command === 'deleteLines') || command === 'joinLines') || command === 'insertLineAbove') || command === 'insertLineBelow') || command === 'completionShow') || command === 'signatureHelpShow') || command === 'hoverShow') || command === 'problemNext') || command === 'problemPrevious');
    }

    entryKey(key: string, modifiers: number, convention: $KeyboardConventionValue) {
        if (this._entryKeysFor !== convention) {
            $eq$collections$clear(this.entry.keyBindings);
            for (const binding of $eq$collections$sequenceWalk(CodeKeymap.defaults(convention))) {
                if (SheetController.notACellsCommand(binding.command)) $eq$collections$add(this.entry.keyBindings, $eq$withPatch(binding, { command: 'none' }));
            }
            this._entryKeysFor = convention;
        }
        this.useView();
        let claimed = this.entry.handleKey(key, modifiers, convention, null);
        if (claimed) this.leavePoint();
        return claimed;
    }

    handlePointer(phase: $PointerPhaseValue, position: Point, modifiers: number, clicks: number, kind: $PointerKindValue) {
        let changed = this.pointerAt(phase, position, modifiers, clicks, kind);
        if ((phase === 'up' || phase === 'cancel')) this._hintAtPress = false;
        return changed;
    }

    pointerAt(phase: $PointerPhaseValue, position: Point, modifiers: number, clicks: number, kind: $PointerKindValue) {
        switch (phase) {
            case 'down':
                {
                    this._selecting = false;
                    this._headerDrag = null;
                    this._tapped = null;
                    this._tappedHeader = null;
                    this._entryPressed = false;
                    this._pointing = false;
                    if (this.filling) this.cancelFill();
                    let header = this.headerAt(position);
                    if (header[3]) return false;
                    let onHeader = header[2] || !(header[0] == null);
                    if (kind === 'touch') {
                        if (onHeader) this._tappedHeader = [header[0], header[1], header[2]]; else this._tapped = this.cellAt(position);
                        return false;
                    }
                    let stretch = (modifiers & 1) !== 0;
                    if (onHeader) {
                        let band: any; 
                        if ((band = header[0]) != null && this.pointsByPress()) {
                            this.pointByPress(band, SheetController.bandCell(band, header[1]), stretch);
                            this._headerDrag = band;
                            this._dragAt = position;
                            return true;
                        }
                        if (!this.closeEntry()) return true;
                        this.pressHeader(header[0], header[1], header[2], modifiers);
                        this._selecting = !header[2];
                        this._headerDrag = header[0];
                        if (this._selecting) this._dragAt = position;
                        return true;
                    }
                    if (this.inEditor(position)) {
                        this.editMode = 'edit';
                        this.useCellView();
                        this._entryPressed = true;
                        this.entry.handlePointer('down', position, modifiers, clicks);
                        return true;
                    }
                    if (this.pointsByPress()) {
                        this.pointByPress(null, this.cellAt(position), stretch);
                        this._dragAt = position;
                        return true;
                    }
                    if (!this.closeEntry()) return true;
                    if (this.onFillHandle(position)) {
                        if (clicks >= 2) {
                            this.fillToData();
                            return true;
                        }
                        this.beginFill();
                        this._dragAt = position;
                        return true;
                    }
                    this.press(this.cellAt(position), position, modifiers, clicks);
                    this._selecting = clicks < 2 && (modifiers & 1) === 0;
                    if (this._selecting) this._dragAt = position;
                    return true;
                }
            case 'move':
                {
                    if (this._entryPressed) {
                        this.useCellView();
                        return this.entry.handlePointer('move', position, modifiers, clicks);
                    }
                    if (!this.filling && !this._selecting && !this._pointing) return false;
                    position = this.alongTheHeaders(position);
                    this._dragAt = position;
                    let past = this.pastTheCells(position);
                    this.grid.scroll?.autoScroll(past ? position : null);
                    return this.drag(position) || past;
                }
            case 'up':
                {
                    let wasSelecting = this.selecting;
                    let wasPointing = this._pointing;
                    this.stopDrag();
                    if (wasPointing) return true;
                    if (this._entryPressed) {
                        this._entryPressed = false;
                        this.useCellView();
                        this.entry.handlePointer('up', position, modifiers, clicks);
                        return true;
                    }
                    let tappedHeader: any; 
                    if ((tappedHeader = this._tappedHeader) != null) {
                        this._tappedHeader = null;
                        let tappedBand: any; 
                        if ((tappedBand = tappedHeader[0]) != null && this.pointsByPress()) {
                            this.pointByPress(tappedBand, SheetController.bandCell(tappedBand, tappedHeader[1]), (modifiers & 1) !== 0);
                            this.stopDrag();
                            return true;
                        }
                        if (!this.closeEntry()) return true;
                        this.pressHeader(tappedHeader[0], tappedHeader[1], tappedHeader[2], modifiers);
                        return true;
                    }
                    let tapped: any; 
                    if ((tapped = this._tapped) != null) {
                        this._tapped = null;
                        if (this.inEditor(position)) {
                            this.editMode = 'edit';
                            this.useCellView();
                            this.entry.selection = new CodeRange(this.entry.positionAt(position));
                            return true;
                        }
                        if (this.pointsByPress()) {
                            this.pointByPress(null, tapped, (modifiers & 1) !== 0);
                            this.stopDrag();
                            return true;
                        }
                        if (!this.closeEntry()) return true;
                        this.press(tapped, position, modifiers, clicks);
                        return true;
                    }
                    if (!this.filling) return wasSelecting;
                    this.commitFill((modifiers & (4 | 8 | 2)) !== 0);
                    return true;
                }
            case 'cancel':
                {
                    this.stopDrag();
                    this._tapped = null;
                    this._tappedHeader = null;
                    if (this._entryPressed) {
                        this._entryPressed = false;
                        this.entry.handlePointer('cancel', position, modifiers, clicks);
                        return true;
                    }
                    if (!this.filling) return false;
                    this.cancelFill();
                    return true;
                }
            default:
                return false;
        }
    }

    follow() {
        let at: any; 
        return (at = this._dragAt) != null && (this.filling || this._selecting || this._pointing) && this.drag(at);
    }

    static bandCell(band: $SheetAxisValue, index: number) {
        return band === 'cols' ? new CellRef(0, index) : new CellRef(index, 0);
    }

    press(cell: CellRef, position: Point, modifiers: number, clicks: number) {
        if ((modifiers & 1) !== 0) this.selectTo(cell); else if (this.adds(modifiers)) this.addRange(new SheetRange(cell)); else this.select(new SheetRange(cell));
        if (clicks < 2) return;
        this.beginEdit(this.document.entered(cell), 'edit');
        this.useCellView();
        this.entry.selection = new CodeRange(this.entry.positionAt(position));
    }

    drag(position: Point) {
        let cell = this.cellAt(this.insideTheCells(position));
        if (this._pointing) {
            let focus = (() => { const $s = this._pointBand; if ($s === 'cols') return new CellRef(0, cell.col); if ($s === 'rows') return new CellRef(cell.row, 0); return cell; })();
            if ($eq$equals(focus, this._pointFocus)) return false;
            this._pointFocus = focus;
            this.writePointed();
            return true;
        }
        let axis: any; 
        if ((axis = this._headerDrag) != null) {
            let active = this._active;
            let band = axis === 'cols' ? this.columnBand(this._selection.anchor.col, cell.col) : this.rowBand(this._selection.anchor.row, cell.row);
            if ($eq$equals(band, this._selection)) return false;
            this.setActiveRange(band);
            this._active = active;
            return true;
        }
        if (this.filling) {
            let before = this.fillTarget;
            this.updateFill(cell);
            return !$eq$equals(this.fillTarget, before);
        }
        if ($eq$equals(cell, this._selection.focus)) return false;
        this.setActiveRange(new SheetRange(this._selection.anchor, cell));
        return true;
    }

    headerAt(point: Point): [$SheetAxisValue | null, number, boolean, boolean] {
        let overColumns = point.y >= 0 && point.y < this.grid.headerHeight;
        let overRows = point.x >= 0 && point.x < this.grid.headerWidth;
        if (!overColumns && !overRows) return [null, 0, false, false];
        if (overColumns && overRows) return [null, 0, true, false];
        let offset = this.grid.offset;
        if (overColumns) {
            let col = this.document.columnSpans.indexAt(Math.max(0, Math.fround(point.x - this.grid.headerWidth)) + offset.across);
            col = $eq$num$clamp(col, 0, this.document.cols - 1 | 0, 'int32');
            let right = this.grid.headerWidth + this.document.columnSpans.offsetOf(col + 1 | 0) - offset.across;
            return ['cols', col, false, this.grid.resizeGrip > 0 && point.x >= right - this.grid.resizeGrip];
        }
        let row = this.document.rowSpans.indexAt(Math.max(0, Math.fround(point.y - this.grid.headerHeight)) + offset.down);
        row = $eq$num$clamp(row, 0, this.document.rows - 1 | 0, 'int32');
        let bottom = this.grid.headerHeight + this.document.rowSpans.offsetOf(row + 1 | 0) - offset.down;
        return ['rows', row, false, this.grid.resizeGrip > 0 && point.y >= bottom - this.grid.resizeGrip];
    }

    pressHeader(axis: $SheetAxisValue | null, index: number, corner: boolean, modifiers: number) {
        let along: any; 
        if (corner || !((along = axis) != null)) {
            this.selectAll();
            return;
        }
        if ((modifiers & 1) !== 0) {
            let active = this._active;
            this.setActiveRange(along === 'cols' ? this.columnBand(this._selection.anchor.col, index) : this.rowBand(this._selection.anchor.row, index));
            this._active = this._selection.contains(active) ? active : this._selection.anchor;
            return;
        }
        if (along === 'cols') this.selectCols(index, index, this.adds(modifiers)); else this.selectRows(index, index, this.adds(modifiers));
    }

    alongTheHeaders(position: Point) {
        return (() => { const $s = this._headerDrag; if ($s === 'cols') return new Point(position.x, Math.max(position.y, this.grid.headerHeight)); if ($s === 'rows') return new Point(Math.max(position.x, this.grid.headerWidth), position.y); return position; })();
    }

    pastTheCells(position: Point) {
        let scroll: any; 
        return (scroll = this.grid.scroll) != null && (position.x < this.grid.headerWidth || position.y < this.grid.headerHeight || position.x >= scroll.viewport.width || position.y >= scroll.viewport.height);
    }

    insideTheCells(position: Point) {
        let scroll: any; 
        if (!((scroll = this.grid.scroll) != null) || scroll.viewport.width <= 0 || scroll.viewport.height <= 0) return position;
        return new Point($eq$num$clamp(position.x, this.grid.headerWidth, Math.max(this.grid.headerWidth, Math.fround(scroll.viewport.width - 1)), 'single'), $eq$num$clamp(position.y, this.grid.headerHeight, Math.max(this.grid.headerHeight, Math.fround(scroll.viewport.height - 1)), 'single'));
    }

    stopDrag() {
        this._selecting = false;
        this._pointing = false;
        this._headerDrag = null;
        if (this._dragAt == null) return;
        this._dragAt = null;
        this.grid.scroll?.autoScroll(null);
    }

    undo() {
        let edit = this.history.popUndo();
        if (edit == null) return false;
        this.endCopy();
        {
            const $disposable = this.document.beginStep();
            try {
                this.apply(edit, false);
                this.document.rows = edit.rowsBefore ?? this.document.rows;
                this.document.cols = edit.colsBefore ?? this.document.cols;
            } finally {
                if ($disposable && typeof $disposable.dispose === 'function') {
                    $disposable.dispose();
                }
            }
        }
        this.restore(edit.selectionBefore);
        this.reveal();
        this.changed?.(edit);
        return true;
    }

    redo() {
        let edit = this.history.popRedo();
        if (edit == null) return false;
        this.endCopy();
        {
            const $disposable = this.document.beginStep();
            try {
                this.apply(edit, true);
                this.document.rows = edit.rowsAfter ?? this.document.rows;
                this.document.cols = edit.colsAfter ?? this.document.cols;
            } finally {
                if ($disposable && typeof $disposable.dispose === 'function') {
                    $disposable.dispose();
                }
            }
        }
        this.restore(edit.selectionAfter);
        this.reveal();
        this.changed?.(edit);
        return true;
    }

    apply(edit: SheetEdit, forward: boolean) {
        switch (edit.kind) {
            case 'setCells':
                let cells = forward ? edit.after : edit.before;
                for (const snapshot of $eq$collections$listWalk(cells)) this.document.restore(snapshot);
                break;
            case 'insertRows':
            case 'deleteRows':
                this.restructured(edit, 'rows', forward);
                break;
            case 'insertCols':
            case 'deleteCols':
                this.restructured(edit, 'cols', forward);
                break;
            case 'resizeRow':
                this.document.setRowHeight(edit.at, forward ? edit.newSize : edit.oldSize);
                break;
            case 'resizeCol':
                this.document.setColWidth(edit.at, forward ? edit.newSize : edit.oldSize);
                break;
        }
    }

    restructured(edit: SheetEdit, axis: $SheetAxisValue, forward: boolean) {
        let deleting = edit.kind === 'deleteRows' || edit.kind === 'deleteCols';
        let grows = deleting !== forward;
        if (!forward) {
            for (const snapshot of $eq$collections$listWalk(edit.before)) this.document.restore(snapshot);
        }
        this.document.shift(axis, edit.at, grows ? edit.count : -edit.count | 0, null);
        if (forward) {
            for (const snapshot of $eq$collections$listWalk(edit.after)) this.document.restore(snapshot);
        } else {
            this.document.restoreSizes(axis, edit.removedSizes);
            for (const snapshot of $eq$collections$listWalk(edit.removed)) this.document.restore(snapshot);
        }
    }

    commit(edit: SheetEdit) {
        if (edit.kind !== 'resizeRow' && edit.kind !== 'resizeCol') this.endCopy();
        edit.rowsAfter = this.document.rows;
        edit.colsAfter = this.document.cols;
        this.history.push(edit);
        this.changed?.(edit);
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetController';
    }
}

