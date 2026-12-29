import { Border, Box, BoxStyle, CornerRadii, EdgeInsets, SizeValue, Space, VisualNode } from "../runtime-exports";

export function CodeGoToView$panel(theme: any, content: VisualNode) {
    return new Box(new BoxStyle({ width: SizeValue.fill, background: theme.surface, cornerRadius: new CornerRadii(theme.shape('medium')), border: new Border(1, theme.border), elevation: 2, padding: EdgeInsets.symmetric(Space.fromFloat(0), Space.fromFloat(4)), clip: true }), content);
}

