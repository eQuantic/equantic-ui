import { CodeBlock$CodeMetrics, CodeCompletionView$border, CodeCompletionView$labelInset, CodeCompletionView$pageMarkWidth } from "../runtime-exports";

export function CodeCompletionView$widthOf(metrics: CodeBlock$CodeMetrics, columns: number) {
    return Math.fround(Math.fround(Math.fround(Math.fround(Math.fround(CodeCompletionView$labelInset(metrics) + Math.fround(Math.fround(columns) * metrics.columnWidth)) + 8) + 4) + CodeCompletionView$pageMarkWidth) + CodeCompletionView$border);
}

