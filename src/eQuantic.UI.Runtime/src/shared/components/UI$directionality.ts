import { $TextDirectionValue, Directionality, VisualNode } from "../runtime-exports";

export function UI$directionality(direction: $TextDirectionValue, child: VisualNode) {
    return new Directionality(direction, child);
}

