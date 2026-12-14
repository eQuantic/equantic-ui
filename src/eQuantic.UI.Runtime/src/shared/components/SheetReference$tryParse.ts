import { $eq } from "../runtime-exports";
import { CellRef } from "./CellRef";
import { SheetRange } from "./SheetRange";
import { SheetReference$inside } from "./SheetReference$inside";
import { SheetReference$ordered } from "./SheetReference$ordered";
import { SheetReference$readCell } from "./SheetReference$readCell";
import { SheetReference$readColumn } from "./SheetReference$readColumn";
import { SheetReference$readRow } from "./SheetReference$readRow";

export function SheetReference$tryParse(text: string, rows: number, cols: number) {
    let range!: SheetRange;
    const $r = (() => {
        range = new SheetRange(new CellRef(0, 0));
        let trimmed = $eq.text.toUpper($eq.text.trim(text), true);
        if (trimmed.length === 0) return false;
        let colon = trimmed.indexOf(':');
        let first = colon < 0 ? trimmed : $eq.text.substring(trimmed, 0, colon);
        let second = colon < 0 ? null : $eq.text.substring(trimmed, colon + 1 | 0);
        if (second == null) {
            let cell!: CellRef; 
            if (!($o => (cell = $o.cell, $o.$))(SheetReference$readCell(first)) || !SheetReference$inside(cell, rows, cols)) return false;
            range = new SheetRange(cell);
            return true;
        }
        let from!: CellRef; let to!: CellRef; 
        if (($o => (from = $o.cell, $o.$))(SheetReference$readCell(first)) && ($o => (to = $o.cell, $o.$))(SheetReference$readCell(second))) {
            if (!SheetReference$inside(from, rows, cols) || !SheetReference$inside(to, rows, cols)) return false;
            range = SheetReference$ordered(from, to);
            return true;
        }
        let top: any; let bottom: any; 
        if (($o => (top = $o.row, $o.$))(SheetReference$readRow(first)) && ($o => (bottom = $o.row, $o.$))(SheetReference$readRow(second))) {
            if (top >= rows || bottom >= rows) return false;
            range = SheetReference$ordered(new CellRef(top, 0), new CellRef(bottom, cols - 1 | 0));
            return true;
        }
        let left: any; let right: any; 
        if (($o => (left = $o.col, $o.$))(SheetReference$readColumn(first)) && ($o => (right = $o.col, $o.$))(SheetReference$readColumn(second))) {
            if (left >= cols || right >= cols) return false;
            range = SheetReference$ordered(new CellRef(0, left), new CellRef(rows - 1 | 0, right));
            return true;
        }
        return false;
    })();
    return { $: $r, range };
}

