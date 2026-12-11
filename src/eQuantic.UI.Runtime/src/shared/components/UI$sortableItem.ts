import { SortableItem, VisualNode } from "../runtime-exports";

export function UI$sortableItem(child: VisualNode, id: string, enabled: boolean = true, name: string = '', depth: number = 0) {
    return new SortableItem(child, id, { enabled: enabled, name: name, depth: depth });
}

