import { Row, VisualNode } from "@equantic/runtime";
import { count as $eq$collections$count } from "../../utils/collections";

export function EmittedShapes$inARow(node: VisualNode) {
    return $eq$collections$count((node as Row).children);
}

