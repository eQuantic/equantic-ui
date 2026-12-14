import { Simulated, VisualNode } from "../runtime-exports";

export function UI$simulated(state: number, child: VisualNode) {
    return new Simulated(state, child);
}

