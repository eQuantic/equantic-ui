import { InFlow, VisualNode } from "../runtime-exports";

export function UI$inFlow(child: VisualNode, key: string | null = null) {
    return new InFlow(child, { key: key });
}

