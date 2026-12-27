import { SafeArea, VisualNode } from "../runtime-exports";

export function UI$safeArea(child: VisualNode, edges: number = 15, key: string | null = null) {
    return new SafeArea(child, edges, { key: key });
}

