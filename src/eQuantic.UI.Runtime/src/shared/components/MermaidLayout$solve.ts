import { MermaidGraph, MermaidLayout$solveFlowchart, MermaidLayout$solveSequence } from "../runtime-exports";

export function MermaidLayout$solve(graph: MermaidGraph) {
    return graph.kind === 'sequence' ? MermaidLayout$solveSequence(graph) : MermaidLayout$solveFlowchart(graph);
}

