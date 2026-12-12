import { Semantics, VisualNode } from "../runtime-exports";

export function UI$semantics(child: VisualNode, label: string = '') {
    return new Semantics(child, { label: label });
}

