import { ExcludeSemantics, VisualNode } from "../runtime-exports";

export function UI$excludeSemantics(child: VisualNode, excluding: boolean = true) {
    return new ExcludeSemantics(child, { excluding: excluding });
}

