import { BuildContext } from "../runtime-exports";
import { saturate as $eq$num$saturate } from "../../utils/overflow";
import { split as $eq$text$split } from "../../utils/string-split";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletionView$border } from "./CodeCompletionView$border";
import { CodeCompletionView$documentationLines } from "./CodeCompletionView$documentationLines";
import { CodeCompletionView$documentationStyle } from "./CodeCompletionView$documentationStyle";
import { CodeCompletionView$shown } from "./CodeCompletionView$shown";

export function CodeCompletionView$documentationLinesOf(context: BuildContext, metrics: CodeBlock$CodeMetrics, documentation: string, width: number) {
    let room = Math.max(1, Math.fround(width - Math.fround(2 * Math.fround(CodeCompletionView$border + 8))));
    let style = CodeCompletionView$documentationStyle(metrics);
    let lines = 0;
    for (const paragraph of $eq$text$split(CodeCompletionView$shown(documentation), '\n')) {
        lines = lines + Math.max(1, $eq$num$saturate(Math.ceil(Math.fround(context.measureText(paragraph, style) / room)))) | 0;
        if (lines >= CodeCompletionView$documentationLines) return CodeCompletionView$documentationLines;
    }
    return lines;
}

