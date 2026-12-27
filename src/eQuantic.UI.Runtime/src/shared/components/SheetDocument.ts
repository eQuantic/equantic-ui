import { $SheetAxisValue } from "../runtime-exports";
import { CellRef } from "./CellRef";
import { SheetCellInput } from "./SheetCellInput";
import { SheetCellSnapshot } from "./SheetCellSnapshot";
import { SheetEdit } from "./SheetEdit";
import { SheetRange } from "./SheetRange";
import { SheetRecalculation } from "./SheetRecalculation";
import { SheetShift } from "./SheetShift";
import { SheetSpans } from "./SheetSpans";
import { SheetStep } from "./SheetStep";
import { SheetValue } from "./SheetValue";
import { SheetValueReader } from "./SheetValueReader";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { dateTime as $eq$time$dateTime, DateTime } from "../../utils/datetime";
import { dictionary as $eq$collections$dictionary } from "../../utils/dictionary";
import { equals as $eq$equals } from "../../utils/equals";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { addRange as $eq$collections$addRange, listCopy as $eq$collections$listCopy, listSortBy as $eq$collections$listSortBy } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { mapSet as $eq$mapSet } from "../../utils/overflow";
import { equals as $eq$text$equals } from "../../utils/string-statics";
import { twinJson as $eq$json } from "../../utils/twin-json";
import { trim as $eq$text$trim } from "../../utils/white-space";

export class SheetDocument {
    constructor(rows: number = 1000, cols: number = 26) {
        this._cells = $eq$collections$dictionary<bigint, string>();
        this._values = $eq$collections$dictionary<bigint, SheetValue>();
        this._rowHeights = $eq$collections$dictionary<number, number>();
        this._colWidths = $eq$collections$dictionary<number, number>();
        this._depth = 0;
        this._stepCells = [];
        this._stepOpen = $eq$collections$dictionary<bigint, boolean>();
        this.rowSpans = null!;
        this.columnSpans = null!;
        this.sizeVersion = 0;
        this.version = 0;
        this.$rows = 0;
        this.$cols = 0;
        this._reader = SheetValueReader.default;
        this.now = () => $eq$time$dateTime.now();
        this._calculator = null;
        this.rows = rows;
        this.cols = cols;
        this.rowSpans = new SheetSpans(this, 'rows');
        this.columnSpans = new SheetSpans(this, 'cols');
    }

    _cells!: any;
    _values!: any;
    _rowHeights!: any;
    _colWidths!: any;
    _depth!: number;
    _stepCells!: CellRef[];
    _stepOpen!: any;
    rowSpans!: SheetSpans;
    columnSpans!: SheetSpans;
    sizeVersion!: number;
    version!: number;
    $rows!: number;
    $cols!: number;
    _reader!: SheetValueReader;
    now!: () => DateTime;
    _calculator!: any;
    static defaultRowHeight: number = 28;
    static defaultColWidth: number = 96;

    get rowHeights(): any {
        return this._rowHeights;
    }

    get colWidths(): any {
        return this._colWidths;
    }

    set rows(value: number) {
        this.$rows = $eq$num$clamp(value, 1, 1048576, 'int32');
    }

    get rows(): number {
        return this.$rows;
    }

    set cols(value: number) {
        this.$cols = $eq$num$clamp(value, 1, 16384, 'int32');
    }

    get cols(): number {
        return this.$cols;
    }

    get cells(): any {
        return this._cells;
    }

    get values(): any {
        return this._values;
    }

    get reader(): SheetValueReader {
        return this._reader;
    }

    set reader(value: SheetValueReader) {
        let before = this._reader;
        this._reader = value;
        let changed: CellRef[] = [];
        for (const [key, input] of this._cells) {
            let text = $eq$text$trim(input);
            if (SheetDocument.isWord(text, before) || SheetDocument.isWord(text, value)) $eq$collections$listAdd(changed, CellRef.fromKey(key));
        }
        const step = this.beginStep();
        try {
            for (const cell of $eq$collections$listWalk(changed)) {
                let input = this.getCell(cell);
                let calculator: any; 
                if ((calculator = this._calculator) != null && calculator.claims(input)) continue;
                let read = value.read(input);
                if ($eq$equals(read, this.getValue(cell))) continue;
                $eq$mapSet(this._values, cell.key, read);
                this.version = this.version + 1 | 0;
                this.touch(cell, false);
            }
            let words = !$eq$text$equals(before.trueWord, value.trueWord, 'ordinal') || !$eq$text$equals(before.falseWord, value.falseWord, 'ordinal');
            let calculating: any; 
            if (words && (calculating = this._calculator) != null) for (const [key, input] of this._cells) if (calculating.claims(input)) this.touch(CellRef.fromKey(key), true);
        } finally {
            if (step && typeof step.dispose === 'function') {
                step.dispose();
            }
        }
    }

    get calculator(): any {
        return this._calculator;
    }

    set calculator(value: any) {
        if ((this._calculator === value)) return;
        if (!(value == null) && !(value.holder == null) && !(value.holder === this)) throw $eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A calculator serves one sheet: its graph is that sheet\'s, and another document already holds it.');
        const step = this.beginStep();
        try {
            let former: CellRef[] = [];
            let before: any; 
            if ((before = this._calculator) != null) {
                for (const [key, input] of this._cells) {
                    let cell = CellRef.fromKey(key);
                    if (before.claims(input)) $eq$collections$listAdd(former, cell);
                    before.bind(cell, '');
                }
                before.holder = null;
            }
            this._calculator = value;
            if (!(value == null)) {
                value.holder = this;
                for (const [key, input] of this._cells) value.bind(CellRef.fromKey(key), input);
            }
            for (const cell of $eq$collections$listWalk(former)) {
                let input = this.getCell(cell);
                if (!(value == null) && value.claims(input)) continue;
                $eq$mapSet(this._values, cell.key, this.reader.read(input));
                this.version = this.version + 1 | 0;
                this.touch(cell, false);
            }
            if (value == null) return;
            for (const [key, input] of this._cells) if (value.claims(input)) this.touch(CellRef.fromKey(key), true);
        } finally {
            if (step && typeof step.dispose === 'function') {
                step.dispose();
            }
        }
    }

    static isWord(text: string, reader: SheetValueReader) {
        return $eq$text$equals(text, reader.trueWord, 'ordinalIgnoreCase') || $eq$text$equals(text, reader.falseWord, 'ordinalIgnoreCase');
    }

    beginStep() {
        this._depth = this._depth + 1 | 0;
        return new SheetStep(this);
    }

    getCell(cell: CellRef) {
        let input: any; 
        return (($0, $1) => ($0.has($1) ? ((input = $0.get($1)), true) : ((input = null!), false)))(this._cells, cell.key) ? input : '';
    }

    entered(cell: CellRef) {
        let input = this.getCell(cell);
        return this.claims(input) ? (this._calculator!).display(input) : input;
    }

    getValue(cell: CellRef) {
        let value!: SheetValue; 
        return (($0, $1) => ($0.has($1) ? ((value = $0.get($1)), true) : ((value = SheetValue.$zero()), false)))(this._values, cell.key) ? value : SheetValue.empty;
    }

    setCell(cell: CellRef, input: string) {
        if (this.getCell(cell) === input) return;
        const step = this.beginStep();
        try {
            let calculator: any; 
            if ((calculator = this._calculator) != null) calculator.bind(cell, input);
            let open = this.claims(input);
            this.store(cell, input, input.length === 0 || open ? SheetValue.empty : this.reader.read(input), open);
        } finally {
            if (step && typeof step.dispose === 'function') {
                step.dispose();
            }
        }
    }

    setValue(cell: CellRef, input: string, value: SheetValue) {
        if (input.length === 0) value = SheetValue.empty;
        if (this.getCell(cell) === input && $eq$equals(this.getValue(cell), value)) return;
        const step = this.beginStep();
        try {
            let calculator: any; 
            if ((calculator = this._calculator) != null) calculator.bind(cell, input);
            this.store(cell, input, value, false);
        } finally {
            if (step && typeof step.dispose === 'function') {
                step.dispose();
            }
        }
    }

    shown(cell: CellRef) {
        let input = this.getCell(cell);
        return this.claims(input) ? this.reader.write(this.getValue(cell)) : input;
    }

    heldIn(range: SheetRange) {
        let held: CellRef[] = [];
        if (range.rowCount * range.colCount <= this._cells.size) {
            for (let cell = range.topLeft; range.contains(cell); cell = range.after(cell)) if (this._cells.has(cell.key)) $eq$collections$listAdd(held, cell);
            return held;
        }
        for (const key of this._cells.keys()) {
            let cell = CellRef.fromKey(key);
            if (range.contains(cell)) $eq$collections$listAdd(held, cell);
        }
        $eq$collections$listSortBy(held, (a, b) => a.compareTo(b), 'System.Comparison`1[eQuantic.UI.Sheet.CellRef]');
        return held;
    }

    claims(input: string) {
        let calculator: any; 
        return input.length > 0 && (calculator = this._calculator) != null && calculator.claims(input);
    }

    relocated(input: string, from: CellRef, to: CellRef) {
        return this.claims(input) ? (this._calculator!).relocate(input, from, to) : input;
    }

    snapshot(cell: CellRef) {
        return new SheetCellSnapshot(cell, this.getCell(cell), this.getValue(cell));
    }

    settle(edit: SheetEdit) {
        for (const snapshot of $eq$collections$listWalk(edit.before)) $eq$collections$listAdd(edit.after, this.snapshot(snapshot.cell));
    }

    restore(snapshot: SheetCellSnapshot) {
        return this.setValue(snapshot.cell, snapshot.input, snapshot.value);
    }

    store(cell: CellRef, input: string, value: SheetValue, open: boolean) {
        if (input.length === 0) {
            this._cells.delete(cell.key);
            this._values.delete(cell.key);
        } else {
            $eq$mapSet(this._cells, cell.key, input);
            $eq$mapSet(this._values, cell.key, value);
        }
        if (!open) this.version = this.version + 1 | 0;
        this.touch(cell, open);
    }

    touch(cell: CellRef, open: boolean) {
        if (this._calculator == null) return;
        if (!this._stepOpen.has(cell.key)) $eq$collections$listAdd(this._stepCells, cell);
        $eq$mapSet(this._stepOpen, cell.key, open);
    }

    endStep() {
        this._depth = this._depth - 1 | 0;
        if (this._depth === 0) this.recalculate();
    }

    recalculate() {
        let cells = this._stepCells;
        let open = this._stepOpen;
        this._stepCells = [];
        this._stepOpen = $eq$collections$dictionary<bigint, boolean>();
        let calculator: any; 
        if (cells.length === 0 || !((calculator = this._calculator) != null)) return;
        calculator.recalculate(new SheetRecalculation(this, cells, open));
    }

    hold(cell: CellRef, value: SheetValue, open: boolean) {
        if (this.getCell(cell).length === 0) return;
        if (!open && $eq$equals(value, this.getValue(cell))) return;
        $eq$mapSet(this._values, cell.key, value);
        this.version = this.version + 1 | 0;
    }

    rowHeight(row: number) {
        let height: any; 
        return (($0) => ($0.has(row) ? ((height = $0.get(row)), true) : ((height = 0), false)))(this._rowHeights) ? height : SheetDocument.defaultRowHeight;
    }

    colWidth(col: number) {
        let width: any; 
        return (($0) => ($0.has(col) ? ((width = $0.get(col)), true) : ((width = 0), false)))(this._colWidths) ? width : SheetDocument.defaultColWidth;
    }

    setRowHeight(row: number, height: number) {
        if (Math.abs(Math.fround(height - SheetDocument.defaultRowHeight)) < Math.fround(0.01)) this._rowHeights.delete(row); else $eq$mapSet(this._rowHeights, row, Math.max(12, height));
        this.sizeVersion = this.sizeVersion + 1 | 0;
    }

    setColWidth(col: number, width: number) {
        if (Math.abs(Math.fround(width - SheetDocument.defaultColWidth)) < Math.fround(0.01)) this._colWidths.delete(col); else $eq$mapSet(this._colWidths, col, Math.max(24, width));
        this.sizeVersion = this.sizeVersion + 1 | 0;
    }

    clamp(cell: CellRef) {
        return new CellRef($eq$num$clamp(cell.row, 0, this.rows - 1 | 0, 'int32'), $eq$num$clamp(cell.col, 0, this.cols - 1 | 0, 'int32'));
    }

    hasValue(cell: CellRef) {
        return this._cells.has(cell.key);
    }

    hasRoom(axis: $SheetAxisValue, at: number, count: number) {
        let rows = axis === 'rows';
        let last = (rows ? 1048576 : 16384) - count | 0;
        if (at > last) return false;
        for (const key of this._cells.keys()) {
            let cell = CellRef.fromKey(key);
            if ((rows ? cell.row : cell.col) >= last) return false;
        }
        return true;
    }

    shift(axis: $SheetAxisValue, at: number, delta: number, followed: SheetEdit | null) {
        let rows = axis === 'rows';
        const step = this.beginStep();
        try {
            let rewritten: SheetCellInput[] = [];
            let calculator: any; 
            if (!(followed == null) && (calculator = this._calculator) != null) rewritten = calculator.shift(new SheetShift(axis, at, delta));
            let removed: SheetCellSnapshot[] = [];
            let moved: SheetCellSnapshot[] = [];
            for (const key of this._cells.keys()) {
                let cell = CellRef.fromKey(key);
                let line = rows ? cell.row : cell.col;
                if (line < at) continue;
                if (delta < 0 && line < (at - delta | 0)) {
                    $eq$collections$listAdd(removed, this.snapshot(cell));
                    continue;
                }
                $eq$collections$listAdd(moved, this.snapshot(cell));
            }
            this.move(removed, moved, rows ? delta : 0, rows ? 0 : delta);
            let gone = rows ? SheetDocument.shiftSizes(this._rowHeights, at, delta, 1048576) : SheetDocument.shiftSizes(this._colWidths, at, delta, 16384);
            if (rows) this.rows = this.rows + delta | 0; else this.cols = this.cols + delta | 0;
            this.sizeVersion = this.sizeVersion + 1 | 0;
            this.version = this.version + 1 | 0;
            if (followed == null) return;
            $eq$collections$addRange(followed.removed, removed);
            for (const size of gone) $eq$mapSet(followed.removedSizes, size.key, size.value);
            for (const formula of $eq$collections$sequenceWalk(rewritten)) {
                $eq$collections$listAdd(followed.before, this.snapshot(formula.cell));
                this.setCell(formula.cell, formula.input);
            }
        } finally {
            if (step && typeof step.dispose === 'function') {
                step.dispose();
            }
        }
    }

    move(removed: SheetCellSnapshot[], moved: SheetCellSnapshot[], rows: number, cols: number) {
        for (const snapshot of $eq$collections$listWalk(removed)) this.vacate(snapshot.cell);
        for (const snapshot of $eq$collections$listWalk(moved)) this.vacate(snapshot.cell);
        for (const snapshot of $eq$collections$listWalk(moved)) {
            let to = new CellRef(snapshot.cell.row + rows | 0, snapshot.cell.col + cols | 0);
            $eq$mapSet(this._cells, to.key, snapshot.input);
            $eq$mapSet(this._values, to.key, snapshot.value);
            let calculator: any; 
            if ((calculator = this._calculator) != null) calculator.bind(to, snapshot.input);
            this.touch(to, false);
        }
    }

    vacate(cell: CellRef) {
        this._cells.delete(cell.key);
        this._values.delete(cell.key);
        let calculator: any; 
        if ((calculator = this._calculator) != null) calculator.bind(cell, '');
        this.touch(cell, false);
    }

    static shiftSizes(sizes: any, at: number, delta: number, limit: number) {
        let gone: any = $eq$collections$dictionary<number, number>();
        let entries: any[] = $eq$collections$listCopy(sizes);
        for (const entry of $eq$collections$listWalk(entries)) {
            if (entry.key < at) continue;
            sizes.delete(entry.key);
        }
        for (const entry of $eq$collections$listWalk(entries)) {
            if (entry.key < at) continue;
            if (entry.key < (at - delta | 0) || (entry.key + delta | 0) >= limit) $eq$mapSet(gone, entry.key, entry.value); else $eq$mapSet(sizes, entry.key + delta | 0, entry.value);
        }
        return gone;
    }

    restoreSizes(axis: $SheetAxisValue, sizes: any) {
        let held = axis === 'rows' ? this._rowHeights : this._colWidths;
        for (const size of sizes) $eq$mapSet(held, size.key, size.value);
        this.sizeVersion = this.sizeVersion + 1 | 0;
    }

    toJSON() {
        return $eq$json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetDocument';
    }
}

