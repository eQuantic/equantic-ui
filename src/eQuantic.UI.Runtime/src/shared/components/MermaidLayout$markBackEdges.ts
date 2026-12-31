import { $eq } from "../runtime-exports";
import { MermaidGraph } from "./MermaidGraph";

export function MermaidLayout$markBackEdges(graph: MermaidGraph, index: any, count: number) {
    let back = new Array(graph.edges.length).fill(false);
    let outgoing: number[][] = [];
    for (let i = 0; i < count; i = i + 1 | 0) $eq.collections.listAdd(outgoing, []);
    for (let e = 0; e < graph.edges.length; e = e + 1 | 0) {
        let edge = graph.edges[e];
        let from = $eq.mapGet(index, edge.from);
        if (from === $eq.mapGet(index, edge.to)) (back[e >= 0 && e < back?.length ? e : $eq.collections.arrayIndex(back, e)] = true); else $eq.collections.listAdd(outgoing[from], e);
    }
    let state = new Array(count).fill(0);
    let stackNode: number[] = [];
    let stackNext: number[] = [];
    for (let root = 0; root < count; root = root + 1 | 0) {
        if (state[root] !== 0) continue;
        (state[root >= 0 && root < state?.length ? root : $eq.collections.arrayIndex(state, root)] = 1);
        $eq.collections.listAdd(stackNode, root);
        $eq.collections.listAdd(stackNext, 0);
        while (stackNode.length > 0) {
            let node = stackNode[stackNode.length - 1 | 0];
            let next = stackNext[stackNext.length - 1 | 0];
            if (next >= outgoing[node].length) {
                (state[node >= 0 && node < state?.length ? node : $eq.collections.arrayIndex(state, node)] = 2);
                $eq.collections.listRemoveAt(stackNode, stackNode.length - 1 | 0);
                $eq.collections.listRemoveAt(stackNext, stackNext.length - 1 | 0);
                continue;
            }
            $eq.collections.listSet(stackNext, stackNext.length - 1 | 0, next + 1 | 0);
            let e = outgoing[node][next];
            let to = $eq.mapGet(index, graph.edges[e].to);
            if (state[to] === 1) (back[e >= 0 && e < back?.length ? e : $eq.collections.arrayIndex(back, e)] = true); else if (state[to] === 0) {
                (state[to >= 0 && to < state?.length ? to : $eq.collections.arrayIndex(state, to)] = 1);
                $eq.collections.listAdd(stackNode, to);
                $eq.collections.listAdd(stackNext, 0);
            }
        }
    }
    return back;
}

