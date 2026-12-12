import { MenuTheme, VisualNode } from "../runtime-exports";
import { Tooltip } from "./Tooltip";

export function UI$tooltip(child: VisualNode, message: VisualNode, style: MenuTheme | null = null) {
    return new Tooltip(child, message, style);
}

