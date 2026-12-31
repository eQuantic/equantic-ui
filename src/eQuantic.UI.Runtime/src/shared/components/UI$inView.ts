import { InView, VisualNode } from "../runtime-exports";

export function UI$inView(child: VisualNode, onChanged: (bool: boolean) => void, threshold: number = 0, key: string | null = null) {
    return new InView(child, onChanged, threshold, { key: key });
}

