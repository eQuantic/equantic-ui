import { $eq } from "../runtime-exports";
import { MermaidGraph } from "./MermaidGraph";

export function MermaidLayout$sortByNeighbors(rankOrder: number[], graph: MermaidGraph, index: any, position: number[], byPredecessors: boolean) {
    let sums = new Array(rankOrder.length).fill(0);
    let counts = new Array(rankOrder.length).fill(0);
    for (let k = 0; k < rankOrder.length; k = k + 1 | 0) {
        let node = rankOrder[k];
        let sum = 0;
        let n = 0;
        for (const edge of $eq.collections.listWalk(graph.edges)) {
            let from = $eq.mapGet(index, edge.from);
            let to = $eq.mapGet(index, edge.to);
            let neighbor = -1;
            if (byPredecessors && to === node) neighbor = from;
            if (!byPredecessors && from === node) neighbor = to;
            if (neighbor < 0) continue;
            sum = sum + position[neighbor] | 0;
            n = n + 1 | 0;
        }
        { const $0 = sums, $1 = k, $2 = n === 0 ? position[node] : sum; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
        { const $0 = counts, $1 = k, $2 = n === 0 ? 1 : n; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
    }
    for (let k = 1; k < rankOrder.length; k = k + 1 | 0) {
        let node = rankOrder[k];
        let sum = sums[k];
        let n = counts[k];
        let j = k - 1 | 0;
        while (j >= 0 && Math.imul(sums[j], n) > Math.imul(sum, counts[j])) {
            $eq.collections.listSet(rankOrder, j + 1 | 0, rankOrder[j]);
            { const $0 = sums, $1 = j + 1 | 0, $2 = sums[j]; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
            { const $0 = counts, $1 = j + 1 | 0, $2 = counts[j]; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
            j = j - 1 | 0;
        }
        $eq.collections.listSet(rankOrder, j + 1 | 0, node);
        { const $0 = sums, $1 = j + 1 | 0; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = sum); }
        { const $0 = counts, $1 = j + 1 | 0; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = n); }
    }
}

