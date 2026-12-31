import { EdgeInsets, SafeArea, VisualNode } from "../runtime-exports";

export function UI$safeArea(child: VisualNode, edges: number = 15, extra: EdgeInsets | null = null, key: string | null = null) {
    return new SafeArea(child, edges, extra, { key: key });
}

