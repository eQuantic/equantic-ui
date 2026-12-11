import { CustomMultiChildLayout, MultiChildLayoutDelegate, VisualNode } from "../runtime-exports";

export function UI$customMultiChildLayout(layoutDelegate: MultiChildLayoutDelegate, children: VisualNode[] | null = null) {
    let node = new CustomMultiChildLayout(layoutDelegate);
    if (children != null) for (const child of children) node.add(child);
    return node;
}

