import { Dialog, DialogAction, ModalTheme, VisualNode } from "../runtime-exports";

export function UI$dialog(title: VisualNode, content: VisualNode, actions: DialogAction[], dismissible: boolean = false, onDismiss: (() => void) | null = null, style: ModalTheme | null = null) {
    return new Dialog(title, content, actions, dismissible, onDismiss, style);
}

