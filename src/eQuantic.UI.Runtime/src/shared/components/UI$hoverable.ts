import { Hoverable, VisualNode } from "../runtime-exports";

export function UI$hoverable(child: VisualNode, onChanged: (bool: boolean) => void) {
    return new Hoverable(child, onChanged);
}

