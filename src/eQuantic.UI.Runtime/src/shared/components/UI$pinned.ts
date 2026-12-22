import { Pinned, Space, VisualNode } from "../runtime-exports";

export function UI$pinned(child: VisualNode, offset: Space = new Space(), collapseExtent: number = 0, key: string | null = null) {
    return new Pinned(child, offset, { collapseExtent: collapseExtent, key: key });
}

