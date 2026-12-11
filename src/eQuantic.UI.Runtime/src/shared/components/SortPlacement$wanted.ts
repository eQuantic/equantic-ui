import { $eq, SortPlacement$hasDepths } from "../runtime-exports";

export function SortPlacement$wanted(depth: number, travelled: number, indent: number) {
    return SortPlacement$hasDepths(indent) ? depth + $eq.num.saturate(Math.floor(Math.fround(Math.fround(travelled / indent) + 0.5))) | 0 : depth;
}

