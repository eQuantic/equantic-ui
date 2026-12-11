import { $eq, Box, BoxStyle, CodeBlock$CodeMetrics, CodeGoToView$panel, EdgeInsets, LiveRegion, SizeValue, Text } from "../runtime-exports";

export function CodeGoToView$said(theme: any, metrics: CodeBlock$CodeMetrics, saying: string) {
    return new LiveRegion(CodeGoToView$panel(theme, new Box(new BoxStyle({ width: SizeValue.fill, padding: EdgeInsets.symmetric(8, 4) }), new Text(saying, 'labelSmall', theme.textMuted, null, null, false, false, null, 0, { styleOverride: $eq.withPatch(metrics.style, { mono: false }) }))));
}

