import { Group, VisualNode } from "../runtime-exports";

export function UI$group(child: VisualNode, label: string = '', key: string | null = null) {
    return new Group(child, { label: label, key: key });
}

