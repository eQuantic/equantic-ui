import { BoxConstraints, VisualNode } from "../runtime-exports";
import { LayoutBuilder } from "../layout-builder-node";

export function UI$layoutBuilder(builder: (value: BoxConstraints) => VisualNode, key: string | null = null) {
    return new LayoutBuilder(builder, { key: key });
}

