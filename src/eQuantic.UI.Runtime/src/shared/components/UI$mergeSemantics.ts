import { MergeSemantics, VisualNode } from "../runtime-exports";

export function UI$mergeSemantics(child: VisualNode, headingLevel: number | null = null) {
    return new MergeSemantics(child, headingLevel);
}

