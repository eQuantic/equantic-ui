import { ModalTheme, VisualNode } from "../runtime-exports";
import { Dialog } from "./Dialog";
import { DialogAction } from "./DialogAction";

export function UI$dialog(title: VisualNode, content: VisualNode, actions: DialogAction[], dismissible: boolean = false, onDismiss: (() => void) | null = null, style: ModalTheme | null = null, key: string | null = null) {
    return new Dialog(title, content, actions, dismissible, onDismiss, style, { key: key });
}

