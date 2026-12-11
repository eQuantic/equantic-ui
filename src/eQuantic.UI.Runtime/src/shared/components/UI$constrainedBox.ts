import { BoxConstraints, ConstrainedBox, VisualNode } from "../runtime-exports";

export function UI$constrainedBox(constraints: BoxConstraints, child: VisualNode) {
    return new ConstrainedBox(constraints, child);
}

