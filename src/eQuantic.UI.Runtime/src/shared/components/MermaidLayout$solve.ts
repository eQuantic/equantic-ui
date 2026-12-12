import { MermaidGraph } from "./MermaidGraph";
import { MermaidLayout$solveFlowchart } from "./MermaidLayout$solveFlowchart";
import { MermaidLayout$solveSequence } from "./MermaidLayout$solveSequence";

export function MermaidLayout$solve(graph: MermaidGraph) {
    return graph.kind === 'sequence' ? MermaidLayout$solveSequence(graph) : MermaidLayout$solveFlowchart(graph);
}

