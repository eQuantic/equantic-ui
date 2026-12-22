import { DropTarget, PickedFile, VisualNode } from "../runtime-exports";

export function UI$dropTarget(child: VisualNode, onDropped: (value: PickedFile[]) => void, onDragOverChanged: ((bool: boolean) => void) | null = null, enabled: boolean = true, key: string | null = null) {
    return new DropTarget(child, onDropped, { onDragOverChanged: onDragOverChanged, enabled: enabled, key: key });
}

