import { DragItem, VisualNode } from "../runtime-exports";

export function UI$dragItem(child: VisualNode, id: string, enabled: boolean = true, name: string = '') {
    return new DragItem(child, id, { enabled: enabled, name: name });
}

