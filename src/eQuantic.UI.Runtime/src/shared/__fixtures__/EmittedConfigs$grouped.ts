import { Group, VisualNode } from "@equantic/runtime";

export function EmittedConfigs$grouped(child: VisualNode) {
    return new Group(child, { label: 'Totals', bookmark: 'totals', alignSelf: 'center', gridSpan: 2 });
}

