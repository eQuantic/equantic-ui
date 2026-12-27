import { Box, BoxStyle, EdgeInsets, LiveRegion, SizeValue, Text } from "../runtime-exports";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeGoToView$panel } from "./CodeGoToView$panel";

export function CodeGoToView$said(theme: any, metrics: CodeBlock$CodeMetrics, saying: string) {
    return new LiveRegion(CodeGoToView$panel(theme, new Box(new BoxStyle({ width: SizeValue.fill, padding: EdgeInsets.symmetric(8, 4) }), new Text(saying, 'labelSmall', theme.textMuted, null, null, false, false, null, 0, false, false, null, null, null, { styleOverride: $eq$withPatch(metrics.style, { mono: false }) }))));
}

