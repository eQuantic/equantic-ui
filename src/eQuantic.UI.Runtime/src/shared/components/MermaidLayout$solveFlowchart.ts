import { $eq } from "../runtime-exports";
import { MermaidGraph } from "./MermaidGraph";
import { MermaidLayout$labelChipWidth } from "./MermaidLayout$labelChipWidth";
import { MermaidLayout$margin } from "./MermaidLayout$margin";
import { MermaidLayout$markBackEdges } from "./MermaidLayout$markBackEdges";
import { MermaidLayout$nodeHeightOf } from "./MermaidLayout$nodeHeightOf";
import { MermaidLayout$nodeWidth } from "./MermaidLayout$nodeWidth";
import { MermaidLayout$rankGap } from "./MermaidLayout$rankGap";
import { MermaidLayout$reposition } from "./MermaidLayout$reposition";
import { MermaidLayout$routeFlowEdge } from "./MermaidLayout$routeFlowEdge";
import { MermaidLayout$siblingGap } from "./MermaidLayout$siblingGap";
import { MermaidLayout$sortByNeighbors } from "./MermaidLayout$sortByNeighbors";
import { MermaidPlacedNode } from "./MermaidPlacedNode";
import { MermaidScene } from "./MermaidScene";

export function MermaidLayout$solveFlowchart(graph: MermaidGraph) {
    let count = graph.nodes.length;
    let index: any = $eq.collections.dictionary<string, number>();
    for (let i = 0; i < count; i = i + 1 | 0) $eq.mapSet(index, graph.nodes[i].id, i);
    let back = MermaidLayout$markBackEdges(graph, index, count);
    let rank = new Array(count).fill(0);
    for (let pass = 0; pass < count; pass = pass + 1 | 0) {
        let changed = false;
        for (let e = 0; e < graph.edges.length; e = e + 1 | 0) {
            if (back[e]) continue;
            let edge = graph.edges[e];
            let from = $eq.mapGet(index, edge.from);
            let to = $eq.mapGet(index, edge.to);
            if (from === to) continue;
            if (rank[to] < (rank[from] + 1 | 0)) {
                { const $0 = rank, $1 = to, $2 = rank[from] + 1 | 0; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
                changed = true;
            }
        }
        if (!changed) break;
    }
    let rankCount = 0;
    for (let i = 0; i < count; i = i + 1 | 0) if ((rank[i] + 1 | 0) > rankCount) rankCount = rank[i] + 1 | 0;
    let order: number[][] = [];
    for (let r = 0; r < rankCount; r = r + 1 | 0) $eq.collections.listAdd(order, []);
    for (let i = 0; i < count; i = i + 1 | 0) $eq.collections.listAdd(order[rank[i]], i);
    let position = new Array(count).fill(0);
    for (let r = 0; r < rankCount; r = r + 1 | 0) MermaidLayout$reposition(order[r], position);
    for (let r = 1; r < rankCount; r = r + 1 | 0) {
        MermaidLayout$sortByNeighbors(order[r], graph, index, position, true);
        MermaidLayout$reposition(order[r], position);
    }
    for (let r = rankCount - 2 | 0; r >= 0; r = r - 1 | 0) {
        MermaidLayout$sortByNeighbors(order[r], graph, index, position, false);
        MermaidLayout$reposition(order[r], position);
    }
    let mainSize = new Array(count).fill(0);
    let crossSize = new Array(count).fill(0);
    for (let i = 0; i < count; i = i + 1 | 0) {
        let node = graph.nodes[i];
        { const $0 = mainSize, $1 = i, $2 = graph.vertical ? MermaidLayout$nodeHeightOf(node) : MermaidLayout$nodeWidth(node); ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
        { const $0 = crossSize, $1 = i, $2 = graph.vertical ? MermaidLayout$nodeWidth(node) : MermaidLayout$nodeHeightOf(node); ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
    }
    let rankSpan = new Array(rankCount).fill(0);
    let rankThickness = new Array(rankCount).fill(0);
    for (let r = 0; r < rankCount; r = r + 1 | 0) {
        let span = 0;
        let thick = 0;
        for (const i of $eq.collections.listWalk(order[r])) {
            span = Math.fround(span + Math.fround(crossSize[i] + (span > 0 ? MermaidLayout$siblingGap : 0)));
            if (mainSize[i] > thick) thick = mainSize[i];
        }
        (rankSpan[r >= 0 && r < rankSpan?.length ? r : $eq.collections.arrayIndex(rankSpan, r)] = span);
        (rankThickness[r >= 0 && r < rankThickness?.length ? r : $eq.collections.arrayIndex(rankThickness, r)] = thick);
    }
    let maxSpan = 0;
    for (let r = 0; r < rankCount; r = r + 1 | 0) if (rankSpan[r] > maxSpan) maxSpan = rankSpan[r];
    let gapAfter = new Array(rankCount).fill(0);
    for (let r = 0; r < rankCount; r = r + 1 | 0) (gapAfter[r >= 0 && r < gapAfter?.length ? r : $eq.collections.arrayIndex(gapAfter, r)] = MermaidLayout$rankGap);
    if (!graph.vertical) {
        for (const edge of $eq.collections.listWalk(graph.edges)) {
            if (edge.label.length === 0) continue;
            let fromRank = rank[$eq.mapGet(index, edge.from)];
            let toRank = rank[$eq.mapGet(index, edge.to)];
            let lower = fromRank < toRank ? fromRank : toRank;
            let needed = Math.fround(MermaidLayout$labelChipWidth(edge.label) + 24);
            if (lower >= 0 && lower < rankCount && gapAfter[lower] < needed) (gapAfter[lower >= 0 && lower < gapAfter?.length ? lower : $eq.collections.arrayIndex(gapAfter, lower)] = needed);
        }
    }
    let mainStart = new Array(rankCount).fill(0);
    let cursor = MermaidLayout$margin;
    for (let r = 0; r < rankCount; r = r + 1 | 0) {
        (mainStart[r >= 0 && r < mainStart?.length ? r : $eq.collections.arrayIndex(mainStart, r)] = cursor);
        cursor = Math.fround(cursor + Math.fround(rankThickness[r] + gapAfter[r]));
    }
    let crossCenter = new Array(count).fill(0);
    let mainCenter = new Array(count).fill(0);
    for (let r = 0; r < rankCount; r = r + 1 | 0) {
        let at = Math.fround(MermaidLayout$margin + Math.fround(Math.fround(maxSpan - rankSpan[r]) / 2));
        for (const i of $eq.collections.listWalk(order[r])) {
            { const $0 = crossCenter, $1 = i, $2 = Math.fround(at + Math.fround(crossSize[i] / 2)); ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
            at = Math.fround(at + Math.fround(crossSize[i] + MermaidLayout$siblingGap));
            { const $0 = mainCenter, $1 = i, $2 = Math.fround(mainStart[rank[i]] + Math.fround(rankThickness[rank[i]] / 2)); ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
        }
    }
    let scene = new MermaidScene();
    for (let i = 0; i < count; i = i + 1 | 0) {
        let node = graph.nodes[i];
        let w = MermaidLayout$nodeWidth(node);
        let h = MermaidLayout$nodeHeightOf(node);
        let x = Math.fround((graph.vertical ? crossCenter[i] : mainCenter[i]) - Math.fround(w / 2));
        let y = Math.fround((graph.vertical ? mainCenter[i] : crossCenter[i]) - Math.fround(h / 2));
        let $n0: MermaidPlacedNode; 
        $eq.collections.listAdd(scene.nodes, ($n0 = new MermaidPlacedNode(), $n0.node = node, $n0.x = x, $n0.y = y, $n0.w = w, $n0.h = h, $n0));
    }
    for (const edge of $eq.collections.listWalk(graph.edges)) {
        let from = scene.nodes[$eq.mapGet(index, edge.from)];
        let to = scene.nodes[$eq.mapGet(index, edge.to)];
        MermaidLayout$routeFlowEdge(scene, graph.vertical, from, to, edge);
    }
    let mainExtent = Math.fround(Math.fround(cursor - gapAfter[rankCount - 1 | 0]) + MermaidLayout$margin);
    scene.width = graph.vertical ? Math.fround(maxSpan + Math.fround(MermaidLayout$margin * 2)) : mainExtent;
    scene.height = graph.vertical ? mainExtent : Math.fround(maxSpan + Math.fround(MermaidLayout$margin * 2));
    return scene;
}

