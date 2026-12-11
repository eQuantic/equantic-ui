import { CustomSingleChildLayout, SingleChildLayoutDelegate, VisualNode } from "../runtime-exports";

export function UI$customSingleChildLayout(layoutDelegate: SingleChildLayoutDelegate, child: VisualNode) {
    return new CustomSingleChildLayout(layoutDelegate, child);
}

