import { BadgeTheme, VisualNode } from "../runtime-exports";
import { EmptyState } from "./EmptyState";

export function UI$emptyState(icon: VisualNode, title: VisualNode, content: VisualNode | null = null, style: BadgeTheme | null = null) {
    return new EmptyState(icon, title, content, style);
}

