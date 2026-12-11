import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$border } from "./CodeCompletionView$border";
import { CodeCompletionView$labelInset } from "./CodeCompletionView$labelInset";
import { CodeCompletionView$pageMarkWidth } from "./CodeCompletionView$pageMarkWidth";

export function CodeCompletionView$widthOf(metrics: CodeBlock$CodeMetrics, columns: number) {
    return Math.fround(Math.fround(Math.fround(Math.fround(Math.fround(CodeCompletionView$labelInset(metrics) + Math.fround(Math.fround(columns) * metrics.columnWidth)) + 8) + 4) + CodeCompletionView$pageMarkWidth) + CodeCompletionView$border);
}

