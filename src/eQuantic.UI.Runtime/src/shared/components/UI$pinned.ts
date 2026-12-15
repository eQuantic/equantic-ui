import { Pinned, VisualNode } from "../runtime-exports";

export function UI$pinned(child: VisualNode, offset: number = 0, collapseExtent: number = 0) {
    return new Pinned(child, offset, { collapseExtent: collapseExtent });
}

