import { Group, VisualNode } from "@equantic/runtime";

export function EmittedConfigs$reparented(first: VisualNode, second: VisualNode) {
    return new Group(first, '', { child: second });
}

