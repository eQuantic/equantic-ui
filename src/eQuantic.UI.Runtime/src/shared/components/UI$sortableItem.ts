import { VisualNode } from "../runtime-exports";
import { SortableItem } from "../sortable-nodes";

export function UI$sortableItem(child: VisualNode, id: string, enabled: boolean = true, name: string = '', depth: number = 0) {
    return new SortableItem(child, id, { enabled: enabled, name: name, depth: depth });
}

