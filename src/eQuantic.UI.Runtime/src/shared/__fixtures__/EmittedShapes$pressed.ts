import { Pressable, VisualNode } from "@equantic/runtime";

export function EmittedShapes$pressed(node: VisualNode) {
    return (node as Pressable).child;
}

