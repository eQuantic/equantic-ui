import { AdaptiveNode, NodeSlots } from "../runtime-exports";

export function ChildSlots$everyArm(node: AdaptiveNode) {
    return NodeSlots.three(node.compact, node.medium, node.expanded);
}

