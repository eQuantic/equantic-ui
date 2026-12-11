import { BadgeTheme, EmptyState, VisualNode } from "../runtime-exports";

export function UI$emptyState(icon: VisualNode, title: VisualNode, content: VisualNode | null = null, style: BadgeTheme | null = null) {
    return new EmptyState(icon, title, content, style);
}

