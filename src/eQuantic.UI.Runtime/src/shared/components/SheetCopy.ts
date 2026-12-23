import { $eq } from "../runtime-exports";
import { CellRef } from "./CellRef";
import { SheetCellInput } from "./SheetCellInput";
import { SheetDocument } from "./SheetDocument";
import { SheetRange } from "./SheetRange";
import { SheetWrite } from "./SheetWrite";
import { TsvCodec$written } from "./TsvCodec$written";

export class SheetCopy {
    constructor(document: SheetDocument, source: SheetRange, cut: boolean) {
        this._source = SheetRange.$zero();
        this._cut = false;
        this._cells = [];
        this.consumed = false;
        this.text = null!;
        this._source = source;
        this._cut = cut;
        let held = document.heldIn(source);
        this.text = TsvCodec$written(document, source, held);
        for (const cell of $eq.collections.listWalk(held)) $eq.collections.listAdd(this._cells, new SheetCellInput(cell, document.getCell(cell)));
    }

    _source!: SheetRange;
    _cut!: boolean;
    _cells!: SheetCellInput[];
    consumed!: boolean;
    text!: string;

    get isCut(): boolean {
        return this._cut;
    }

    get rows(): number {
        return this._source.rowCount;
    }

    get cols(): number {
        return this._source.colCount;
    }

    consume() {
        return this.consumed = this._cut;
    }

    matches(pasted: string) {
        return pasted.length > 0 && SheetCopy.plain(pasted) === SheetCopy.plain(this.text);
    }

    pasteInto(document: SheetDocument, landed: SheetRange, write: SheetWrite) {
        let kept: Set<bigint> = $eq.collections.hashSet<bigint>();
        for (const held of $eq.collections.listWalk(this._cells)) {
            let to = new CellRef((landed.topRow + held.cell.row | 0) - this._source.topRow | 0, (landed.leftCol + held.cell.col | 0) - this._source.leftCol | 0);
            if (!landed.contains(to)) continue;
            $eq.collections.setAdd(kept, to.key);
            write.put(to, this._cut ? held.input : document.relocated(held.input, held.cell, to));
        }
        for (const cell of $eq.collections.listWalk(document.heldIn(landed))) if (!kept.has(cell.key)) write.put(cell, '');
    }

    static plain(text: string) {
        let plain = $eq.text.replace(text, '\r', '', 'ordinal');
        let end = plain.length;
        while (end > 0 && plain[end - 1 | 0] === '\n') end = end - 1 | 0;
        return $eq.text.substring(plain, 0, end);
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetCopy';
    }
}

