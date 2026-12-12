import { SingleChildLayoutDelegate, VisualNode } from "../runtime-exports";
import { CustomSingleChildLayout } from "../custom-layout-nodes";

export function UI$customSingleChildLayout(layoutDelegate: SingleChildLayoutDelegate, child: VisualNode) {
    return new CustomSingleChildLayout(layoutDelegate, child);
}

