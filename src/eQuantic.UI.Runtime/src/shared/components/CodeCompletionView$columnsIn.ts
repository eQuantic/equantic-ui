import { $eq$num$saturate } from "../../semantics/core";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$widthOf } from "./CodeCompletionView$widthOf";

export function CodeCompletionView$columnsIn(metrics: CodeBlock$CodeMetrics, width: number) {
    return $eq$num$saturate(Math.floor(Math.fround(Math.fround(width - CodeCompletionView$widthOf(metrics, 0)) / metrics.columnWidth)));
}

