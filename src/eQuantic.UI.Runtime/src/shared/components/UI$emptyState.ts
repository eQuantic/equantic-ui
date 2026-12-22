import { BadgeTheme, VisualNode } from "../runtime-exports";
import { Button } from "./Button";
import { EmptyState } from "./EmptyState";

export function UI$emptyState(icon: VisualNode, title: VisualNode, content: VisualNode | null = null, style: BadgeTheme | null = null, action: Button | null = null, secondaryAction: Button | null = null, key: string | null = null) {
    return new EmptyState(icon, title, content, style, action, secondaryAction, { key: key });
}

