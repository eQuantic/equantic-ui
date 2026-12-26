import { $eq } from "../runtime-exports";

export function MermaidLayout$reposition(rankOrder: number[], position: number[]) {
    for (let k = 0; k < rankOrder.length; k = k + 1 | 0) $eq.collections.arraySet(position, rankOrder[k], k);
}

