import { $ScrollAlignmentValue } from "../runtime-exports";
import { ScrollReveal$least } from "./ScrollReveal$least";

export function ScrollReveal$distance(start: number, end: number, roomStart: number, roomEnd: number, alignment: $ScrollAlignmentValue) {
    let toStart = Math.fround(start - roomStart);
    let toEnd = Math.fround(end - roomEnd);
    return (() => { const $s = alignment; if ($s === 'start') return toStart; if ($s === 'center') return Math.fround(Math.fround(toStart + toEnd) / 2); if ($s === 'end') return toEnd; return ScrollReveal$least(toStart, toEnd); })();
}

