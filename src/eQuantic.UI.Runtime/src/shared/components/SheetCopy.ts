import { setAdd as $eq$collections$setAdd } from "../../utils/collections";
import { hashSet as $eq$collections$hashSet } from "../../utils/hash-set";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { replace as $eq$text$replace } from "../../utils/string-search";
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
        for (const cell of $eq$collections$listWalk(held)) $eq$collections$listAdd(this._cells, new SheetCellInput(cell, document.getCell(cell)));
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
        let [given, plain] = [SheetCopy.plain(this.text), SheetCopy.plain(pasted)];
        return plain.length > 0 && (plain === given || plain === given + '\n');
    }

    pasteInto(document: SheetDocument, landed: SheetRange, write: SheetWrite) {
        let kept: Set<bigint> = $eq$collections$hashSet<bigint>();
        for (const held of $eq$collections$listWalk(this._cells)) {
            let to = new CellRef((landed.topRow + held.cell.row | 0) - this._source.topRow | 0, (landed.leftCol + held.cell.col | 0) - this._source.leftCol | 0);
            if (!landed.contains(to)) continue;
            $eq$collections$setAdd(kept, to.key);
            write.put(to, this._cut ? held.input : document.relocated(held.input, held.cell, to));
        }
        for (const cell of $eq$collections$listWalk(document.heldIn(landed))) if (!kept.has(cell.key)) write.put(cell, '');
    }

    static plain(text: string) {
        return $eq$text$replace(text, '\r', '', 'ordinal');
    }

    toString(): string {
        return 'eQuantic.UI.Sheet.SheetCopy';
    }
}

