import { LayoutId, VisualNode } from "../runtime-exports";

export function UI$layoutId(id: any, child: VisualNode, key: string | null = null) {
    return new LayoutId(id, child, { key: key });
}

