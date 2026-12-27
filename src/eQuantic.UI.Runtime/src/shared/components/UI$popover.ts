import { $AnchorPlacementValue, MenuTheme, VisualNode } from "../runtime-exports";
import { Popover } from "./Popover";

export function UI$popover(trigger: VisualNode, content: VisualNode, open: boolean, onDismiss: (() => void) | null = null, style: MenuTheme | null = null, placement: $AnchorPlacementValue = 'bottomStart', key: string | null = null) {
    return new Popover(trigger, content, open, onDismiss, style, placement, { key: key });
}

