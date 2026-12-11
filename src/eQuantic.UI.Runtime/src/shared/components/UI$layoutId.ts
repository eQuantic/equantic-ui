import { LayoutId, VisualNode } from "../runtime-exports";

export function UI$layoutId(id: any, child: VisualNode) {
    return new LayoutId(id, child);
}

