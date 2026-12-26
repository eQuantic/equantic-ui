import { SheetReference$maxRows } from "./SheetReference$maxRows";

export function SheetReference$digits(text: string, at: number) {
    let row: any;
    const $r = (() => {
        row = -1;
        if (at < text.length && text[at] === '$') at = at + 1 | 0;
        let start = at;
        let number = 0;
        while (at < text.length && text[at] >= '0' && text[at] <= '9') {
            number = Math.imul(number, 10) + (text[at].charCodeAt(0) - 48 | 0) | 0;
            if (number > SheetReference$maxRows) return false;
            at = at + 1 | 0;
        }
        if (at === start || number === 0) return false;
        row = number - 1 | 0;
        return true;
    })();
    return { $: $r, at, row };
}

