import { MermaidLayout$circleSide, MermaidLayout$diamondSide, MermaidLayout$nodeHeight, MermaidNode } from "../runtime-exports";

export function MermaidLayout$nodeHeightOf(node: MermaidNode) {
    if (node.shape === 'circle') return MermaidLayout$circleSide(node);
    if (node.shape === 'diamond') return MermaidLayout$diamondSide(node);
    return MermaidLayout$nodeHeight;
}

