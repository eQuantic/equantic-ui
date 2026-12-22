import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$border } from "./CodeCompletionView$border";

export function CodeCompletionView$heightOf(metrics: CodeBlock$CodeMetrics, rows: number) {
    return Math.fround(Math.fround(Math.fround(rows) * metrics.lineHeight) + Math.fround(2 * Math.fround(4 + CodeCompletionView$border)));
}

