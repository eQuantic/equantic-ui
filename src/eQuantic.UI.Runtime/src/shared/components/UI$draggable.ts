import { Draggable, VisualNode } from "../runtime-exports";

export function UI$draggable(child: VisualNode, onReleased: ((float: number) => void) | null = null, key: string | null = null) {
    return new Draggable(child, onReleased, { key: key });
}

