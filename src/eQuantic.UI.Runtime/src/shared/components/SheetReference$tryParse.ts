import { toUpper as $eq$text$toUpper } from "../../utils/casing";
import { substring as $eq$text$substring } from "../../utils/overflow";
import { trim as $eq$text$trim } from "../../utils/white-space";
import { CellRef } from "./CellRef";
import { SheetRange } from "./SheetRange";
import { SheetReference$inside } from "./SheetReference$inside";
import { SheetReference$ordered } from "./SheetReference$ordered";
import { SheetReference$readCell } from "./SheetReference$readCell";
import { SheetReference$readColumn } from "./SheetReference$readColumn";
import { SheetReference$readRow } from "./SheetReference$readRow";

export function SheetReference$tryParse(text: string, rows: number, cols: number, range: { v: SheetRange }) {
    range.v = new SheetRange(new CellRef(0, 0));
    let trimmed = $eq$text$toUpper($eq$text$trim(text), true);
    if (trimmed.length === 0) return false;
    let colon = trimmed.indexOf(':');
    let first = colon < 0 ? trimmed : $eq$text$substring(trimmed, 0, colon);
    let second = colon < 0 ? null : $eq$text$substring(trimmed, colon + 1 | 0);
    if (second == null) {
        let cell!: CellRef; 
        if (!SheetReference$readCell(first, { get v() { return cell; }, set v($v) { cell = $v; } }) || !SheetReference$inside(cell, rows, cols)) return false;
        range.v = new SheetRange(cell);
        return true;
    }
    let from!: CellRef; let to!: CellRef; 
    if (SheetReference$readCell(first, { get v() { return from; }, set v($v) { from = $v; } }) && SheetReference$readCell(second, { get v() { return to; }, set v($v) { to = $v; } })) {
        if (!SheetReference$inside(from, rows, cols) || !SheetReference$inside(to, rows, cols)) return false;
        range.v = SheetReference$ordered(from, to);
        return true;
    }
    let top: any; let bottom: any; 
    if (SheetReference$readRow(first, { get v() { return top; }, set v($v) { top = $v; } }) && SheetReference$readRow(second, { get v() { return bottom; }, set v($v) { bottom = $v; } })) {
        if (top >= rows || bottom >= rows) return false;
        range.v = SheetReference$ordered(new CellRef(top, 0), new CellRef(bottom, cols - 1 | 0));
        return true;
    }
    let left: any; let right: any; 
    if (SheetReference$readColumn(first, { get v() { return left; }, set v($v) { left = $v; } }) && SheetReference$readColumn(second, { get v() { return right; }, set v($v) { right = $v; } })) {
        if (left >= cols || right >= cols) return false;
        range.v = SheetReference$ordered(new CellRef(0, left), new CellRef(rows - 1 | 0, right));
        return true;
    }
    return false;
}

