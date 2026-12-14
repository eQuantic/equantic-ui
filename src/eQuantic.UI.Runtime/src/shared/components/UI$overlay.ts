import { Overlay, VisualNode } from "../runtime-exports";

export function UI$overlay(child: VisualNode) {
    return new Overlay(child);
}

