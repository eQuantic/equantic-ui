import { BottomSheet, ModalTheme, VisualNode } from "../runtime-exports";

export function UI$bottomSheet(content: VisualNode, onDismiss: (() => void) | null = null, dismissible: boolean = true, label: string | null = null, style: ModalTheme | null = null) {
    return new BottomSheet(content, onDismiss, dismissible, label, style);
}

