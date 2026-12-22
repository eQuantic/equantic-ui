import { MermaidLayout$labelWidth } from "./MermaidLayout$labelWidth";
import { MermaidNode } from "./MermaidNode";

export function MermaidLayout$diamondSide(node: MermaidNode) {
    return MermaidLayout$labelWidth(node.label, 44, 76, 170);
}

