import { ExcludeSemantics, VisualNode } from "../runtime-exports";

export function UI$excludeSemantics(child: VisualNode, excluding: boolean = true, key: string | null = null) {
    return new ExcludeSemantics(child, { excluding: excluding, key: key });
}

