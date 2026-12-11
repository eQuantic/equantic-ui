import { $eq } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";

export function CodeCompletionView$documentationStyle(metrics: CodeBlock$CodeMetrics) {
    return $eq.withPatch(metrics.style, { mono: false });
}

