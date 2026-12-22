export function SheetReference$letters(text: string, at: number) {
    let col: any;
    const $r = (() => {
        col = -1;
        if (at < text.length && text[at] === '$') at = at + 1 | 0;
        let start = at;
        let number = 0;
        while (at < text.length && text[at] >= 'A' && text[at] <= 'Z') {
            if ((at - start | 0) === 3) return false;
            number = Math.imul(number, 26) + ((text[at].charCodeAt(0) - 65 | 0) + 1 | 0) | 0;
            at = at + 1 | 0;
        }
        if (at === start) return false;
        col = number - 1 | 0;
        return true;
    })();
    return { $: $r, at, col };
}

