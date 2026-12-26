import { VisualNode } from "../runtime-exports";
import { CustomMultiChildLayout } from "../custom-layout-nodes";
import { MultiChildLayoutDelegate } from "../custom-layout-nodes";

export function UI$customMultiChildLayout(layoutDelegate: MultiChildLayoutDelegate, key: string | null = null, children: VisualNode[] | null = null) {
    let node = new CustomMultiChildLayout(layoutDelegate, { key: key });
    if (children != null) for (const child of children) node.add(child);
    return node;
}

