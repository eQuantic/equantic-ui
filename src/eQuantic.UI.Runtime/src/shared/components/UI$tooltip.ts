import { $AnchorPlacementValue, MenuTheme, VisualNode } from "../runtime-exports";
import { Tooltip } from "./Tooltip";

export function UI$tooltip(child: VisualNode, message: VisualNode, style: MenuTheme | null = null, placement: $AnchorPlacementValue = 'topCenter') {
    return new Tooltip(child, message, style, placement);
}

