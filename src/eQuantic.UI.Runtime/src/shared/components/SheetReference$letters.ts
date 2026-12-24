export function SheetReference$letters(text: string, at: { v: number }, col: { v: number }) {
    col.v = -1;
    if (at.v < text.length && text[at.v] === '$') at.v = at.v + 1 | 0;
    let start = at.v;
    let number = 0;
    while (at.v < text.length && text[at.v] >= 'A' && text[at.v] <= 'Z') {
        if ((at.v - start | 0) === 3) return false;
        number = Math.imul(number, 26) + ((text[at.v].charCodeAt(0) - 65 | 0) + 1 | 0) | 0;
        at.v = at.v + 1 | 0;
    }
    if (at.v === start) return false;
    col.v = number - 1 | 0;
    return true;
}

