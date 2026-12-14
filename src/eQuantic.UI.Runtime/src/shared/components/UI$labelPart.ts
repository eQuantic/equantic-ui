import { LabelPart, VisualNode } from "../runtime-exports";

export function UI$labelPart(child: VisualNode, namesContainer: boolean = false) {
    return new LabelPart(child, namesContainer);
}

