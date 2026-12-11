import { CellRef } from "./CellRef";
import { SheetReference$digits } from "./SheetReference$digits";
import { SheetReference$letters } from "./SheetReference$letters";

export function SheetReference$readCell(text: string) {
    let cell!: CellRef;
    const $r = (() => {
        cell = new CellRef(0, 0);
        let at = 0;
        let col: any; 
        if (!($o => (at = $o.at, col = $o.col, $o.$))(SheetReference$letters(text, at))) return false;
        let row: any; 
        if (!($o => (at = $o.at, row = $o.row, $o.$))(SheetReference$digits(text, at))) return false;
        if (at !== text.length) return false;
        cell = new CellRef(row, col);
        return true;
    })();
    return { $: $r, cell };
}

