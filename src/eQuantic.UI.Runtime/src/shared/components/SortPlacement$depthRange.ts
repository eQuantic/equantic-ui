export function SortPlacement$depthRange(above: number | null, below: number | null): [number, number] {
    let shallowest = below ?? 0;
    let before: any; 
    return [shallowest, (before = above) != null ? Math.max(before + 1 | 0, shallowest) : shallowest];
}

