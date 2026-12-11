import { $eq, CodeBlock$CodeMetrics } from "../runtime-exports";

export function CodeCompletionView$documentationStyle(metrics: CodeBlock$CodeMetrics) {
    return $eq.withPatch(metrics.style, { mono: false });
}

