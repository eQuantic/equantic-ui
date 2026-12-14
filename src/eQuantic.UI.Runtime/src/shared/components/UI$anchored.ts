import { Anchored, VisualNode } from "../runtime-exports";

export function UI$anchored(anchor: VisualNode, panel: VisualNode) {
    return new Anchored(anchor, panel);
}

