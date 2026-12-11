import { CodeBlock$CodeMetrics, CodeCompletionView$border } from "../runtime-exports";

export function CodeCompletionView$labelInset(metrics: CodeBlock$CodeMetrics) {
    return Math.fround(Math.fround(Math.fround(CodeCompletionView$border + 8) + metrics.lineHeight) + 4);
}

