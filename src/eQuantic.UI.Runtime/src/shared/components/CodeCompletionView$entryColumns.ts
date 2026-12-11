import { CodeCompletionItem, CodeCompletionView$cellsOf, CodeCompletionView$maxColumns } from "../runtime-exports";

export function CodeCompletionView$entryColumns(item: CodeCompletionItem) {
    let detail: any; 
    return Math.min(CodeCompletionView$cellsOf(item.label) + ((($0) => (($0 != null && $0.length > 0) && (detail = $0, true)))(item.detail) ? 2 + CodeCompletionView$cellsOf(detail) | 0 : 0) | 0, CodeCompletionView$maxColumns);
}

