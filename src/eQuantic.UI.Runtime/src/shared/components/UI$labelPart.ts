import { LabelPart, VisualNode } from "../runtime-exports";

export function UI$labelPart(child: VisualNode, namesContainer: boolean = false, key: string | null = null) {
    return new LabelPart(child, namesContainer, { key: key });
}

