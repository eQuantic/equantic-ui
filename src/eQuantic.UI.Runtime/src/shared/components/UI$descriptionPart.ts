import { DescriptionPart, VisualNode } from "../runtime-exports";

export function UI$descriptionPart(child: VisualNode) {
    return new DescriptionPart(child);
}

