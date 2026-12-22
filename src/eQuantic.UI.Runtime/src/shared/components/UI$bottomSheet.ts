import { ModalTheme, VisualNode } from "../runtime-exports";
import { BottomSheet } from "./BottomSheet";

export function UI$bottomSheet(content: VisualNode, onDismiss: (() => void) | null = null, dismissible: boolean = true, label: string | null = null, style: ModalTheme | null = null, key: string | null = null) {
    return new BottomSheet(content, onDismiss, dismissible, label, style, { key: key });
}

