import { Simulated, VisualNode } from "../runtime-exports";

export function UI$simulated(state: number, child: VisualNode, key: string | null = null) {
    return new Simulated(state, child, { key: key });
}

