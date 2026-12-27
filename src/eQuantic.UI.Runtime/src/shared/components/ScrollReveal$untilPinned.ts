
export function ScrollReveal$untilPinned(distance: number, top: number, line: number) {
    if (Math.abs(Math.fround(top - line)) < 0.5) return 0;
    return top > line ? Math.min(distance, Math.fround(top - line)) : distance;
}
