import { CellRef } from "./CellRef";
import { SheetReference$digits } from "./SheetReference$digits";
import { SheetReference$letters } from "./SheetReference$letters";

export function SheetReference$readCell(text: string, cell: { v: CellRef }) {
    cell.v = new CellRef(0, 0);
    let at = 0;
    let col: any; 
    if (!SheetReference$letters(text, { get v() { return at; }, set v($v) { at = $v; } }, { get v() { return col; }, set v($v) { col = $v; } })) return false;
    let row: any; 
    if (!SheetReference$digits(text, { get v() { return at; }, set v($v) { at = $v; } }, { get v() { return row; }, set v($v) { row = $v; } })) return false;
    if (at !== text.length) return false;
    cell.v = new CellRef(row, col);
    return true;
}

