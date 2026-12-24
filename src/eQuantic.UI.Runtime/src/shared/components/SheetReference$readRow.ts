import { SheetReference$digits } from "./SheetReference$digits";

export function SheetReference$readRow(text: string, row: { v: number }) {
    let at = 0;
    return SheetReference$digits(text, { get v() { return at; }, set v($v) { at = $v; } }, row) && at === text.length;
}

