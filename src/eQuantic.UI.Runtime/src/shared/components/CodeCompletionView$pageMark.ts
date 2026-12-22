import { Box, BoxStyle, Column, CornerRadii, SizeValue, Space, Spacer } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$pageMarkWidth } from "./CodeCompletionView$pageMarkWidth";

export function CodeCompletionView$pageMark(theme: any, metrics: CodeBlock$CodeMetrics, top: number, rows: number, count: number) {
    let track = Math.fround(Math.fround(rows) * metrics.lineHeight);
    let mark = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fixed(CodeCompletionView$pageMarkWidth), height: SizeValue.fixed(track) });
    if (count <= rows) return mark;
    let thumb = Math.max(8, Math.fround(Math.fround(track * Math.fround(rows)) / Math.fround(count)));
    mark.add(Spacer.fixed(Space.fromFloat(Math.fround(Math.fround(Math.fround(track - thumb) * Math.fround(top)) / Math.fround(count - rows | 0)))));
    mark.add(new Box(new BoxStyle({ width: SizeValue.fill, height: thumb, background: theme.borderStrong, cornerRadius: new CornerRadii(Math.fround(CodeCompletionView$pageMarkWidth / 2)) })));
    return mark;
}

