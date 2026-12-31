import { AdaptiveNode, VisualNode } from "../runtime-exports";

export function UI$adaptiveNode(compact: VisualNode, medium: VisualNode | null = null, expanded: VisualNode | null = null, mediumFrom: number = 600, expandedFrom: number = 840, key: string | null = null) {
    return new AdaptiveNode(compact, medium, expanded, mediumFrom, expandedFrom, { key: key });
}

