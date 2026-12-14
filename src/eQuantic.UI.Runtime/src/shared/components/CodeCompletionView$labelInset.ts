import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$border } from "./CodeCompletionView$border";

export function CodeCompletionView$labelInset(metrics: CodeBlock$CodeMetrics) {
    return Math.fround(Math.fround(Math.fround(CodeCompletionView$border + 8) + metrics.lineHeight) + 4);
}

