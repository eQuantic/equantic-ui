import { $eq } from "../runtime-exports";
import { CellRef } from "./CellRef";
import { SheetDocument } from "./SheetDocument";
import { SheetRange } from "./SheetRange";

export class SheetCopy {
    constructor(document: SheetDocument, source: SheetRange, text: string, cut: boolean) {
        this._origin = CellRef.$zero();
        this._cut = false;
        this.consumed = false;
        this.text = null!;
        this.inputs = [];
        this._origin = source.topLeft;
        this._cut = cut;
        this.text = text;
        for (let row = source.topRow; row <= source.bottomRow; row = row + 1 | 0) {
            let line: string[] = [];
            for (let col = source.leftCol; col <= source.rightCol; col = col + 1 | 0) $eq.collections.listAdd(line, document.getCell(new CellRef(row, col)));
            $eq.collections.listAdd(this.inputs, line);
        }
    }

    _origin!: CellRef;
    _cut!: boolean;
    consumed!: boolean;
    text!: string;
    inputs!: string[][];

    get isCut(): boolean {
        return this._cut;
    }

    consume() {
        return this.consumed = this._cut;
    }

    matches(pasted: string) {
        return SheetCopy.plain(pasted) === SheetCopy.plain(this.text);
    }

    written(document: SheetDocument, row: number, col: number, to: CellRef) {
        return this._cut ? this.inputs[row][col] : document.relocated(this.inputs[row][col], new CellRef(this._origin.row + row | 0, this._origin.col + col | 0), to);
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

