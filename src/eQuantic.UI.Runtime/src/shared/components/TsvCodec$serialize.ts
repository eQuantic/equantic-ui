import { $eq, CellRef, SheetDocument, SheetRange, TsvCodec$escape } from "../runtime-exports";

export function TsvCodec$serialize(document: SheetDocument, range: SheetRange) {
    let rows: string[] = [];
    for (let row = range.topRow; row <= range.bottomRow; row = row + 1 | 0) {
        let cells: string[] = [];
        for (let col = range.leftCol; col <= range.rightCol; col = col + 1 | 0) $eq.collections.listAdd(cells, TsvCodec$escape(document.getCell(new CellRef(row, col))));
        $eq.collections.listAdd(rows, $eq.text.join('\t', cells));
    }
    return $eq.text.join('\n', rows);
}

