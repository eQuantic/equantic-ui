import { InView, VisualNode } from "../runtime-exports";

export function UI$inView(child: VisualNode, onChanged: (bool: boolean) => void) {
    return new InView(child, onChanged);
}

