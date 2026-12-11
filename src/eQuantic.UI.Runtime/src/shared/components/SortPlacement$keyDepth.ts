import { SortPlacement$depthRange } from "../runtime-exports";

export function SortPlacement$keyDepth(depth: number, step: number, above: number | null, below: number | null) {
    let [shallowest, deepest] = SortPlacement$depthRange(above, below);
    let next = depth + step | 0;
    return next < shallowest || next > deepest ? depth : next;
}

