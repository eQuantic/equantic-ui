import { $eq } from "../runtime-exports";
import { NodeSlots } from "./NodeSlots";
import { CodeSurface } from "../code-surface-node";

export function ChildSlots$codeSurfaceSlots(node: CodeSurface) {
    let options: any; 
    return $eq.collections.count(node.notes) === 0 ? NodeSlots.two(node.child, node.options) : (options = node.options) != null ? NodeSlots.listed([node.child, options, ...node.notes]) : NodeSlots.listed([node.child, ...node.notes]);
}

