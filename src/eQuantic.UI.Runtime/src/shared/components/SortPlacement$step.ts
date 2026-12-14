export function SortPlacement$step(index: number, step: number, count: number) {
    return Math.max(0, Math.min(index + step | 0, count - 1 | 0));
}

