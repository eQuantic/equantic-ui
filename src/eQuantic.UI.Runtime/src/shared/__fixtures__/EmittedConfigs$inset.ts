import { SafeArea, VisualNode } from "@equantic/runtime";

export function EmittedConfigs$inset(child: VisualNode) {
    return new SafeArea(child, 15, { edges: 3 });
}

