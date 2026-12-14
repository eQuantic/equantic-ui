import { DragDismiss, VisualNode } from "../runtime-exports";

export function UI$dragDismiss(child: VisualNode, onDismiss: (() => void) | null = null) {
    return new DragDismiss(child, onDismiss);
}

