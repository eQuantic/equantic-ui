import { VisualNode } from "../runtime-exports";
import { CustomSingleChildLayout } from "../custom-layout-nodes";
import { SingleChildLayoutDelegate } from "../custom-layout-nodes";

export function UI$customSingleChildLayout(layoutDelegate: SingleChildLayoutDelegate, child: VisualNode, key: string | null = null) {
    return new CustomSingleChildLayout(layoutDelegate, child, { key: key });
}

