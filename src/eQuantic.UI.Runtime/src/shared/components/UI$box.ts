import { Box, BoxStyle, VisualNode } from "../runtime-exports";

export function UI$box(style?: BoxStyle, child: VisualNode | null = null) {
    return new Box(style, child);
}

