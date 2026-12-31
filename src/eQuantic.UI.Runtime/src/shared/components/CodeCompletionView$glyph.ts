import { $CodeCompletionKindValue, Row, SizeValue, Text } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$glyphOf } from "./CodeCompletionView$glyphOf";
import { CodeCompletionView$inkOf } from "./CodeCompletionView$inkOf";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export function CodeCompletionView$glyph(theme: any, metrics: CodeBlock$CodeMetrics, kind: $CodeCompletionKindValue) {
    let cell = new Row(undefined, 'center', 'center', false, null, null, { width: SizeValue.fixed(metrics.lineHeight), height: SizeValue.fixed(metrics.lineHeight) });
    cell.add(new Text(CodeCompletionView$glyphOf(kind), 'labelSmall', theme.code(CodeCompletionView$inkOf(kind)), 1, null, false, false, null, 0, false, false, null, null, null, { mono: true, styleOverride: $eq$withPatch(metrics.style, { weight: 'bold' }) }));
    return cell;
}

