import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { CellRef } from "./CellRef";
import { SheetDocument } from "./SheetDocument";
import { SheetEdit } from "./SheetEdit";
import { SheetRange } from "./SheetRange";
import { SheetSelection } from "./SheetSelection";

export class SheetWrite {
    constructor(document: SheetDocument, selectionBefore: SheetSelection) {
        this._document = null!;
        this.edit = null!;
        this._document = document;
        let $n0: SheetEdit; 
        this.edit = ($n0 = new SheetEdit(), $n0.kind = 'setCells', $n0.rowsBefore = document.rows, $n0.colsBefore = document.cols, $n0.selectionBefore = selectionBefore, $n0);
    }

    _document!: SheetDocument;
    edit!: SheetEdit;

    get isEmpty(): boolean {
        return this.edit.before.length === 0;
    }

    put(cell: CellRef, input: string) {
        let old = this._document.snapshot(cell);
        if (old.input === input) return;
        this._document.setCell(cell, input);
        $eq$collections$listAdd(this.edit.before, old);
    }

    putRange(range: SheetRange, input: string, from: CellRef | null = null) {
        if (input.length === 0) {
            for (const held of $eq$collections$listWalk(this._document.heldIn(range))) this.put(held, '');
            return;
        }
        for (let cell = range.topLeft; range.contains(cell); cell = range.after(cell)) {
            let source: any; 
            this.put(cell, (source = from) != null ? this._document.relocated(input, source, cell) : input);
        }
    }

    settle() {
        return this._document.settle(this.edit);
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetWrite';
    }
}

