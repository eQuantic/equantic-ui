import { AdaptiveNode } from "../runtime-exports";
import { NodeSlots } from "./NodeSlots";

export function ChildSlots$everyArm(node: AdaptiveNode) {
    return NodeSlots.three(node.compact, node.medium, node.expanded);
}

