import { Group, VisualNode } from "../runtime-exports";

export function UI$group(child: VisualNode, label: string = '') {
    return new Group(child, { label: label });
}

