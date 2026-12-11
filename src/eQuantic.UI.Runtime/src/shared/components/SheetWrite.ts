import { $eq, CellRef, SheetDocument, SheetEdit, SheetRange, SheetSelection } from "../runtime-exports";

export class SheetWrite {
    constructor(document: SheetDocument, selectionBefore: SheetSelection) {
        this._document = null!;
        this.edit = null!;
        this._document = document;
        let $n0: SheetEdit; 
        this.edit = ($n0 = new SheetEdit(), $n0.kind = 'setCells', $n0.selectionBefore = selectionBefore, $n0);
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
        $eq.collections.listAdd(this.edit.before, old);
    }

    putRange(range: SheetRange, input: string, from: CellRef | null = null) {
        for (let index = 0; index < range.cellCount; index = index + 1 | 0) {
            let cell = range.cellAt(index);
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

