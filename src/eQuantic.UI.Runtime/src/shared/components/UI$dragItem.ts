import { VisualNode } from "../runtime-exports";
import { DragItem } from "../zone-nodes";

export function UI$dragItem(child: VisualNode, id: string, enabled: boolean = true, name: string = '') {
    return new DragItem(child, id, { enabled: enabled, name: name });
}

