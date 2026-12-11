import { MermaidLayout$labelWidth, MermaidNode } from "../runtime-exports";

export function MermaidLayout$circleSide(node: MermaidNode) {
    return MermaidLayout$labelWidth(node.label, 24, 48, 130);
}

