import { BuildContext } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$documentationStyle } from "./CodeCompletionView$documentationStyle";

export function CodeCompletionView$documentationLineOf(context: BuildContext, metrics: CodeBlock$CodeMetrics) {
    return CodeCompletionView$documentationStyle(metrics).scaledLineHeight(context.typeScale);
}

