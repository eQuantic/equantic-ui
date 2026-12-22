import { AdaptiveNode, VisualNode } from "../runtime-exports";

export function UI$adaptiveNode(compact: VisualNode, medium: VisualNode | null = null, expanded: VisualNode | null = null, key: string | null = null) {
    return new AdaptiveNode(compact, medium, expanded, { key: key });
}

