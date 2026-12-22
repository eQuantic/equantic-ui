import { Box, BoxStyle, CornerRadii, EdgeInsets, SizeValue, Space, VisualNode } from "../runtime-exports";

export function CodeGoToView$panel(theme: any, content: VisualNode) {
    return new Box(new BoxStyle({ width: SizeValue.fill, background: theme.surface, cornerRadius: new CornerRadii(theme.shape('medium')), borderWidth: 1, borderColor: theme.border, elevation: 2, padding: EdgeInsets.symmetric(Space.fromFloat(0), Space.fromFloat(4)), clip: true }), content);
}

