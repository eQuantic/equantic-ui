import { VisualNode } from "../runtime-exports";
import { SortableItem } from "../sortable-nodes";

export function UI$sortableItem(child: VisualNode, id: string, enabled: boolean = true, name: string = '', depth: number = 0, key: string | null = null) {
    return new SortableItem(child, id, { enabled: enabled, name: name, depth: depth, key: key });
}

