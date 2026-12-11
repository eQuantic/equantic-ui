import { BuildContext, CodeBlock$CodeMetrics, CodeCompletionView$documentationStyle } from "../runtime-exports";

export function CodeCompletionView$documentationLineOf(context: BuildContext, metrics: CodeBlock$CodeMetrics) {
    return CodeCompletionView$documentationStyle(metrics).scaledLineHeight(context.typeScale);
}

