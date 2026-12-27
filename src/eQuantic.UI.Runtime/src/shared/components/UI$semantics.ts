import { Semantics, VisualNode } from "../runtime-exports";

export function UI$semantics(child: VisualNode, label: string = '', key: string | null = null) {
    return new Semantics(child, { label: label, key: key });
}

