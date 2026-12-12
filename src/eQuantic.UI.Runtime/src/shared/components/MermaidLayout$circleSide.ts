import { MermaidLayout$labelWidth } from "./MermaidLayout$labelWidth";
import { MermaidNode } from "./MermaidNode";

export function MermaidLayout$circleSide(node: MermaidNode) {
    return MermaidLayout$labelWidth(node.label, 24, 48, 130);
}

