import { Border, Box, BoxStyle, Column, CornerRadii, EdgeInsets, Flexible, Row, SizeValue, Space, VisualNode } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$border } from "./CodeCompletionView$border";
import { CodeCompletionView$pageMark } from "./CodeCompletionView$pageMark";

export function CodeCompletionView$page(theme: any, metrics: CodeBlock$CodeMetrics, top: number, rows: number, count: number, width: number, above: boolean, documented: VisualNode | null, rowOf: (value: number) => VisualNode) {
    let page = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
    for (let i = top; i < (top + rows | 0) && i < count; i = i + 1 | 0) page.add(rowOf(i));
    let paged = new Row(4, 'start', 'start', false, null, null, { width: SizeValue.fill });
    paged.add(new Flexible(page));
    paged.add(CodeCompletionView$pageMark(theme, metrics, top, rows, count));
    let list = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
    if (above && !(documented == null)) list.add(documented);
    list.add(paged);
    if (!above && !(documented == null)) list.add(documented);
    return new Box(new BoxStyle({ width: width, background: theme.surface, cornerRadius: new CornerRadii(theme.shape('medium')), border: new Border(CodeCompletionView$border, theme.border), elevation: 2, padding: EdgeInsets.symmetric(Space.fromFloat(0), Space.fromFloat(4)), clip: true }), list);
}

