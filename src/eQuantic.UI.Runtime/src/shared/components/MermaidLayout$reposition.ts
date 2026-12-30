import { $eq } from "../runtime-exports";

export function MermaidLayout$reposition(rankOrder: number[], position: number[]) {
    for (let k = 0; k < rankOrder.length; k = k + 1 | 0) { const $0 = position, $1 = rankOrder[k]; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = k); }
}

