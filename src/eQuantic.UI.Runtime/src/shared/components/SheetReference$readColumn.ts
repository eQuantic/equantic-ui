import { SheetReference$letters } from "./SheetReference$letters";

export function SheetReference$readColumn(text: string, col: { v: number }) {
    let at = 0;
    return SheetReference$letters(text, { get v() { return at; }, set v($v) { at = $v; } }, col) && at === text.length;
}

