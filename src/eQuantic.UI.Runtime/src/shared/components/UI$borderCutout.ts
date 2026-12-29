import { BorderCutout, VisualNode } from "../runtime-exports";

export function UI$borderCutout(child: VisualNode, padding: number = 0, key: string | null = null) {
    return new BorderCutout(child, padding, { key: key });
}

