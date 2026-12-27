import { Box, BoxStyle, VisualNode } from "../runtime-exports";

export function UI$box(style: BoxStyle = BoxStyle.$zero(), child: VisualNode | null = null, key: string | null = null) {
    return new Box(style, child, { key: key });
}

