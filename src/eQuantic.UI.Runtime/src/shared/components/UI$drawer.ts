import { ModalTheme, VisualNode } from "../runtime-exports";
import { Drawer } from "./Drawer";

export function UI$drawer(content: VisualNode, open: boolean, onDismiss: (() => void) | null = null, style: ModalTheme | null = null, edge: string = 'start', width: number = 320, key: string | null = null) {
    return new Drawer(content, open, onDismiss, style, edge, width, { key: key });
}

