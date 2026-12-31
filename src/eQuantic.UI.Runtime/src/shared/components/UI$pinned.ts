import { Pinned, Space, StyleDiff, TransitionSpec, VisualNode } from "../runtime-exports";

export function UI$pinned(child: VisualNode, offset: Space = new Space(), collapseExtent: number = 0, float: boolean = false, scrolledStyle: StyleDiff | null = null, transition: TransitionSpec | null = null, key: string | null = null) {
    return new Pinned(child, offset, collapseExtent, float, scrolledStyle, transition, { key: key });
}

