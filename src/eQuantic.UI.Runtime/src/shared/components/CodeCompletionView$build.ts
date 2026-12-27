import { $eq$collections$count, $eq$collections$item } from "../../semantics/core";
import { BuildContext } from "../runtime-exports";
import { CodeBlock$CodeMetrics } from "./CodeBlock$CodeMetrics";
import { CodeCompletion } from "./CodeCompletion";
import { CodeCompletionView$columnsIn } from "./CodeCompletionView$columnsIn";
import { CodeCompletionView$documentation } from "./CodeCompletionView$documentation";
import { CodeCompletionView$option } from "./CodeCompletionView$option";
import { CodeCompletionView$page } from "./CodeCompletionView$page";

export function CodeCompletionView$build(context: BuildContext, completion: CodeCompletion, metrics: CodeBlock$CodeMetrics, top: number, rows: number, width: number, above: boolean, documentation: string | null, documentationLines: number, pick: (int: number) => void) {
    let theme = context.theme;
    let items = completion.items;
    let columns = CodeCompletionView$columnsIn(metrics, width);
    return CodeCompletionView$page(theme, metrics, top, rows, $eq$collections$count(items), width, above, CodeCompletionView$documentation(context, metrics, documentation, documentationLines, above), (index: number) => CodeCompletionView$option(theme, metrics, $eq$collections$item(items, index), index === completion.selected, columns, () => pick(index)));
}

