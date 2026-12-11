import { $CodeCompletionKindValue, $eq, CodeBlock$CodeMetrics, CodeCompletionView$glyphOf, CodeCompletionView$inkOf, Row, SizeValue, Text } from "../runtime-exports";

export function CodeCompletionView$glyph(theme: any, metrics: CodeBlock$CodeMetrics, kind: $CodeCompletionKindValue) {
    let cell = new Row(0, 'center', 'center', false, null, null, { width: SizeValue.fixed(metrics.lineHeight), height: SizeValue.fixed(metrics.lineHeight) });
    cell.add(new Text(CodeCompletionView$glyphOf(kind), 'labelSmall', theme.code(CodeCompletionView$inkOf(kind)), 1, null, false, false, null, 0, { mono: true, styleOverride: $eq.withPatch(metrics.style, { weight: 'bold' }) }));
    return cell;
}

