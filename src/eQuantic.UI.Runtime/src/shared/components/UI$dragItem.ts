import { VisualNode } from "../runtime-exports";
import { DragItem } from "../zone-nodes";

export function UI$dragItem(child: VisualNode, id: string, enabled: boolean = true, name: string = '', key: string | null = null) {
    return new DragItem(child, id, { enabled: enabled, name: name, key: key });
}

