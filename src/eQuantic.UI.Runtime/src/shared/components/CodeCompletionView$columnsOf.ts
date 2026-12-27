import { sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { CodeCompletionMatch } from "./CodeCompletionMatch";
import { CodeCompletionView$entryColumns } from "./CodeCompletionView$entryColumns";
import { CodeCompletionView$maxColumns } from "./CodeCompletionView$maxColumns";
import { CodeCompletionView$minColumns } from "./CodeCompletionView$minColumns";

export function CodeCompletionView$columnsOf(items: CodeCompletionMatch[]) {
    let widest = CodeCompletionView$minColumns;
    for (const match of $eq$collections$sequenceWalk(items)) {
        let columns = CodeCompletionView$entryColumns(match.item);
        if (columns > widest) widest = columns;
    }
    return Math.min(widest, CodeCompletionView$maxColumns);
}

