import { MenuTheme, Tooltip, VisualNode } from "../runtime-exports";

export function UI$tooltip(child: VisualNode, message: VisualNode, style: MenuTheme | null = null) {
    return new Tooltip(child, message, style);
}

