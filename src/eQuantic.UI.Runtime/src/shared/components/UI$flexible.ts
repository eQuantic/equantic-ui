import { Flexible, VisualNode } from "../runtime-exports";

export function UI$flexible(child: VisualNode, flex: number = 1, basis: number = 0, shrink: number = 1) {
    return new Flexible(child, flex, basis, shrink);
}

