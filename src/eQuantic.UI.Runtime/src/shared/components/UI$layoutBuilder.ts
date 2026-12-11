import { BoxConstraints, LayoutBuilder, VisualNode } from "../runtime-exports";

export function UI$layoutBuilder(builder: (value: BoxConstraints) => VisualNode) {
    return new LayoutBuilder(builder);
}

