import { $eq, CodeCompletionMatch, CodeCompletionView$entryColumns, CodeCompletionView$maxColumns, CodeCompletionView$minColumns } from "../runtime-exports";

export function CodeCompletionView$columnsOf(items: CodeCompletionMatch[]) {
    let widest = CodeCompletionView$minColumns;
    for (const match of $eq.collections.sequenceWalk(items)) {
        let columns = CodeCompletionView$entryColumns(match.item);
        if (columns > widest) widest = columns;
    }
    return Math.min(widest, CodeCompletionView$maxColumns);
}

