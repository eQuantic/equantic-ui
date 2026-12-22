import { BoxConstraints, VisualNode } from "../runtime-exports";
import { ConstrainedBox } from "./ConstrainedBox";

export function UI$constrainedBox(constraints: BoxConstraints, child: VisualNode, key: string | null = null) {
    return new ConstrainedBox(constraints, child, { key: key });
}

