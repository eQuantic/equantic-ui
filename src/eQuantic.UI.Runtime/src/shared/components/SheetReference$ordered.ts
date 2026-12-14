import { CellRef } from "./CellRef";
import { SheetRange } from "./SheetRange";

export function SheetReference$ordered(a: CellRef, b: CellRef) {
    return new SheetRange(new CellRef(Math.min(a.row, b.row), Math.min(a.col, b.col)), new CellRef(Math.max(a.row, b.row), Math.max(a.col, b.col)));
}

