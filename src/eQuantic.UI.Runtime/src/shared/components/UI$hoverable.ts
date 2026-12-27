import { Hoverable, VisualNode } from "../runtime-exports";

export function UI$hoverable(child: VisualNode, onChanged: (bool: boolean) => void, key: string | null = null) {
    return new Hoverable(child, onChanged, { key: key });
}

