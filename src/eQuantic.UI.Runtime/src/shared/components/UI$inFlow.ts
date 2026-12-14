import { InFlow, VisualNode } from "../runtime-exports";

export function UI$inFlow(child: VisualNode) {
    return new InFlow(child);
}

