import { CodeBlock$CodeMetrics, CodeCompletionView$border } from "../runtime-exports";

export function CodeCompletionView$heightOf(metrics: CodeBlock$CodeMetrics, rows: number) {
    return Math.fround(Math.fround(Math.fround(rows) * metrics.lineHeight) + Math.fround(2 * Math.fround(4 + CodeCompletionView$border)));
}

