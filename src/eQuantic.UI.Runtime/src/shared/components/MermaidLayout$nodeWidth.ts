import { MermaidLayout$circleSide } from "./MermaidLayout$circleSide";
import { MermaidLayout$diamondSide } from "./MermaidLayout$diamondSide";
import { MermaidLayout$labelWidth } from "./MermaidLayout$labelWidth";
import { MermaidNode } from "./MermaidNode";

export function MermaidLayout$nodeWidth(node: MermaidNode) {
    if (node.shape === 'circle') return MermaidLayout$circleSide(node);
    if (node.shape === 'diamond') return MermaidLayout$diamondSide(node);
    return MermaidLayout$labelWidth(node.label, 32, 72, 280);
}

