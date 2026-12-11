import { SafeArea, VisualNode } from "../runtime-exports";

export function UI$safeArea(child: VisualNode, edges: number = 15) {
    return new SafeArea(child, edges);
}

