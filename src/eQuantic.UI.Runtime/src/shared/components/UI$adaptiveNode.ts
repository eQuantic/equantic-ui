import { AdaptiveNode, VisualNode } from "../runtime-exports";

export function UI$adaptiveNode(compact: VisualNode, medium: VisualNode | null = null, expanded: VisualNode | null = null) {
    return new AdaptiveNode(compact, medium, expanded);
}

