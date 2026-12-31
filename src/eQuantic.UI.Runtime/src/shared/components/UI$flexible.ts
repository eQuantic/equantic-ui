import { Flexible, VisualNode } from "../runtime-exports";

export function UI$flexible(child: VisualNode, flex: number = 1, basis: number = 0, shrink: number = 1, animateChanges: boolean = false, key: string | null = null) {
    return new Flexible(child, flex, basis, shrink, animateChanges, { key: key });
}

