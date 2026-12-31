import { $eq, Pressable, VisualNode } from "@equantic/runtime";

export function EmittedShapes$pressed(node: VisualNode) {
    return ($eq.castTo(node, ($x: any) => $x instanceof Pressable, 'eQuantic.UI.Primitives.Pressable') as Pressable).child;
}

