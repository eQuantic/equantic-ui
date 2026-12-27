import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export function CodeCompletionView$documentationStyle(metrics: CodeBlock$CodeMetrics) {
    return $eq$withPatch(metrics.style, { mono: false });
}

