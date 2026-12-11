import { BoxConstraints, VisualNode } from "../runtime-exports";
import { LayoutBuilder } from "../layout-builder-node";

export function UI$layoutBuilder(builder: (value: BoxConstraints) => VisualNode) {
    return new LayoutBuilder(builder);
}

