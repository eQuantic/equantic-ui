import { Box, BoxStyle, EdgeInsets, LiveRegion, SizeValue, Space, Text } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeGoToView$panel } from "./CodeGoToView$panel";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export function CodeGoToView$said(theme: any, metrics: CodeBlock$CodeMetrics, saying: string) {
    return new LiveRegion(CodeGoToView$panel(theme, new Box(new BoxStyle({ width: SizeValue.fill, padding: EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(4)) }), new Text(saying, 'labelSmall', theme.textMuted, null, null, false, false, null, 0, false, false, null, null, null, { styleOverride: $eq$withPatch(metrics.style, { mono: false }) }))));
}

