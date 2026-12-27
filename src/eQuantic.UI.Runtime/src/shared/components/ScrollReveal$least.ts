export function ScrollReveal$least(toStart: number, toEnd: number) {
    if (toStart < 0 && toEnd < 0) return Math.max(toStart, toEnd);
    if (toStart > 0 && toEnd > 0) return Math.min(toStart, toEnd);
    return 0;
}

