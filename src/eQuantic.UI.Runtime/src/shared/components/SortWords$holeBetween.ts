export function SortWords$holeBetween(text: string, start: number, end: number) {
    let hole = 0;
    for (let at = start; at < end; at = at + 1 | 0) {
        let digit = text[at].charCodeAt(0) - 48 | 0;
        if (digit < 0 || digit > 9) return -1;
        hole = Math.imul(hole, 10) + digit | 0;
    }
    return hole;
}

