import { $eq, CellRef, SheetDocument, SheetEdit, SheetRange, SheetSelection } from "../runtime-exports";

export class SheetWrite {
    constructor(document: SheetDocument, selectionBefore: SheetSelection) {
        this._document = null!;
        this._written = [];
        this.edit = null!;
        this._document = document;
        let $n0: SheetEdit; 
        this.edit = ($n0 = new SheetEdit(), $n0.kind = 'setCells', $n0.selectionBefore = selectionBefore, $n0);
    }

    _document!: SheetDocument;
    _written!: CellRef[];
    edit!: SheetEdit;

    get isEmpty(): boolean {
        return this.edit.before.length === 0;
    }

    put(cell: CellRef, input: string) {
        let old = this._document.snapshot(cell);
        if (old.input === input) return;
        this._document.setCell(cell, input);
        $eq.collections.listAdd(this.edit.before, old);
        $eq.collections.listAdd(this._written, cell);
    }

    putRange(range: SheetRange, input: string) {
        for (let row = range.topRow; row <= range.bottomRow; row = row + 1 | 0) {
            for (let col = range.leftCol; col <= range.rightCol; col = col + 1 | 0) this.put(new CellRef(row, col), input);
        }
    }

    settle() {
        for (const cell of $eq.collections.listWalk(this._written)) $eq.collections.listAdd(this.edit.after, this._document.snapshot(cell));
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetWrite';
    }
}

