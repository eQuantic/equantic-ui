import { MergeSemantics, VisualNode } from "../runtime-exports";

export function UI$mergeSemantics(child: VisualNode, headingLevel: number | null = null, key: string | null = null) {
    return new MergeSemantics(child, headingLevel, { key: key });
}

