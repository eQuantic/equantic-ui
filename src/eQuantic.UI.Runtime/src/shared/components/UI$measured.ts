import { Size, VisualNode } from "../runtime-exports";
import { Measured } from "../measured-node";

export function UI$measured(child: VisualNode, onChanged: (size: Size) => void, key: string | null = null) {
    return new Measured(child, onChanged, { key: key });
}

