import { MermaidLayout$circleSide, MermaidLayout$diamondSide, MermaidLayout$labelWidth, MermaidNode } from "../runtime-exports";

export function MermaidLayout$nodeWidth(node: MermaidNode) {
    if (node.shape === 'circle') return MermaidLayout$circleSide(node);
    if (node.shape === 'diamond') return MermaidLayout$diamondSide(node);
    return MermaidLayout$labelWidth(node.label, 32, 72, 280);
}

