import { $DragAxisValue, Draggable, VisualNode } from "../runtime-exports";

export function UI$draggable(child: VisualNode, onReleased: ((float: number) => void) | null = null, axis: $DragAxisValue = 'vertical', min: number = 0, max: number = 0, restOffset: number = 0, onMoved: ((float: number) => void) | null = null, normalized: boolean = false, follows: boolean = true, key: string | null = null) {
    return new Draggable(child, onReleased, axis, min, max, restOffset, onMoved, normalized, follows, { key: key });
}

