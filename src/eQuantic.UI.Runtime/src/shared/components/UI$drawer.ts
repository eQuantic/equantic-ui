import { Drawer, ModalTheme, VisualNode } from "../runtime-exports";

export function UI$drawer(content: VisualNode, open: boolean, onDismiss: (() => void) | null = null, style: ModalTheme | null = null) {
    return new Drawer(content, open, onDismiss, style);
}

