import { DragDismiss, VisualNode } from "../runtime-exports";

export function UI$dragDismiss(child: VisualNode, onDismiss: (() => void) | null = null, key: string | null = null) {
    return new DragDismiss(child, onDismiss, { key: key });
}

