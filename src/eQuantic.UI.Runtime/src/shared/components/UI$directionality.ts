import { $TextDirectionValue, Directionality, VisualNode } from "../runtime-exports";

export function UI$directionality(direction: $TextDirectionValue, child: VisualNode, key: string | null = null) {
    return new Directionality(direction, child, { key: key });
}

