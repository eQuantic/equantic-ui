import { InView, VisualNode } from "../runtime-exports";

export function UI$inView(child: VisualNode, onChanged: (bool: boolean) => void, key: string | null = null) {
    return new InView(child, onChanged, { key: key });
}

