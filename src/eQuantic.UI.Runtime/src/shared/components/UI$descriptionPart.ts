import { DescriptionPart, VisualNode } from "../runtime-exports";

export function UI$descriptionPart(child: VisualNode, key: string | null = null) {
    return new DescriptionPart(child, { key: key });
}

