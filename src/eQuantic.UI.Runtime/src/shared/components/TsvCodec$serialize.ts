import { $eq } from "../runtime-exports";
import { CellRef } from "./CellRef";
import { SheetDocument } from "./SheetDocument";
import { SheetRange } from "./SheetRange";
import { TsvCodec$escape } from "./TsvCodec$escape";

export function TsvCodec$serialize(document: SheetDocument, range: SheetRange) {
    let rows: string[] = [];
    for (let row = range.topRow; row <= range.bottomRow; row = row + 1 | 0) {
        let cells: string[] = [];
        for (let col = range.leftCol; col <= range.rightCol; col = col + 1 | 0) $eq.collections.listAdd(cells, TsvCodec$escape(document.getCell(new CellRef(row, col))));
        $eq.collections.listAdd(rows, $eq.text.join('\t', cells));
    }
    return $eq.text.join('\n', rows);
}

