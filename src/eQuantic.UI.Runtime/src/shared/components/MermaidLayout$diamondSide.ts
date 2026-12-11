import { MermaidLayout$labelWidth, MermaidNode } from "../runtime-exports";

export function MermaidLayout$diamondSide(node: MermaidNode) {
    return MermaidLayout$labelWidth(node.label, 44, 76, 170);
}

