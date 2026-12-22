import { MermaidLayout$circleSide } from "./MermaidLayout$circleSide";
import { MermaidLayout$diamondSide } from "./MermaidLayout$diamondSide";
import { MermaidLayout$nodeHeight } from "./MermaidLayout$nodeHeight";
import { MermaidNode } from "./MermaidNode";

export function MermaidLayout$nodeHeightOf(node: MermaidNode) {
    if (node.shape === 'circle') return MermaidLayout$circleSide(node);
    if (node.shape === 'diamond') return MermaidLayout$diamondSide(node);
    return MermaidLayout$nodeHeight;
}

