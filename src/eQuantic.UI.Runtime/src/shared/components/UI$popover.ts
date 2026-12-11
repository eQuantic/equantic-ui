import { MenuTheme, Popover, VisualNode } from "../runtime-exports";

export function UI$popover(trigger: VisualNode, content: VisualNode, open: boolean, onDismiss: (() => void) | null = null, style: MenuTheme | null = null) {
    return new Popover(trigger, content, open, onDismiss, style);
}

