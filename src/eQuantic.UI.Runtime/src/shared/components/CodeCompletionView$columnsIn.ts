import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$widthOf } from "./CodeCompletionView$widthOf";
import { saturate as $eq$num$saturate } from "../../utils/overflow";

export function CodeCompletionView$columnsIn(metrics: CodeBlock$CodeMetrics, width: number) {
    return $eq$num$saturate(Math.floor(Math.fround(Math.fround(width - CodeCompletionView$widthOf(metrics, 0)) / metrics.columnWidth)));
}

