export function ScrollReveal$headerTop(top: number, line: number, last: number, shift: number) {
    return Math.max(Math.fround(top - shift), Math.min(line, Math.fround(last - shift)));
}

