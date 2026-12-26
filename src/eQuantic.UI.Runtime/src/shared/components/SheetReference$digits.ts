import { SheetReference$maxRows } from "./SheetReference$maxRows";

export function SheetReference$digits(text: string, at: { v: number }, row: { v: number }) {
    row.v = -1;
    if (at.v < text.length && text[at.v] === '$') at.v = at.v + 1 | 0;
    let start = at.v;
    let number = 0;
    while (at.v < text.length && text[at.v] >= '0' && text[at.v] <= '9') {
        number = Math.imul(number, 10) + (text[at.v].charCodeAt(0) - 48 | 0) | 0;
        if (number > SheetReference$maxRows) return false;
        at.v = at.v + 1 | 0;
    }
    if (at.v === start || number === 0) return false;
    row.v = number - 1 | 0;
    return true;
}

