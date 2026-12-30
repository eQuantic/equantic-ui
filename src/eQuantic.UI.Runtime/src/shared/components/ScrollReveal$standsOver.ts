export function ScrollReveal$standsOver(headerStart: number, headerEnd: number, start: number, end: number) {
    return start < Math.fround(headerEnd - 1) && (end > Math.fround(headerStart + 1) || start >= headerStart);
}

