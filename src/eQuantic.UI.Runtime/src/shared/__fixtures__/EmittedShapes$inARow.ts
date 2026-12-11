import { $eq, Row, VisualNode } from "@equantic/runtime";

export function EmittedShapes$inARow(node: VisualNode) {
    return $eq.collections.count((node as Row).children);
}

