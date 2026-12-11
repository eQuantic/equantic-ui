import { AdaptiveNode } from "../runtime-exports";
import { NodeSlots } from "./NodeSlots";

export function ChildSlots$oneArm(node: AdaptiveNode, windowWidth: number) {
    let shown = node.resolveIndex(windowWidth);
    return NodeSlots.three(shown === 0 ? node.compact : null, shown === 1 ? node.medium : null, shown === 2 ? node.expanded : null);
}

