import { $eq, Row, VisualNode } from "@equantic/runtime";

export function EmittedShapes$inARow(node: VisualNode) {
    return $eq.collections.count(($eq.castTo(node, ($x: any) => $x instanceof Row, 'eQuantic.UI.Primitives.Row') as Row).children);
}

