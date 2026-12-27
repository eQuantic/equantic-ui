import { CodeCompletionView$cellsOf } from "./CodeCompletionView$cellsOf";
import { CodeCompletionView$labelTabSize } from "./CodeCompletionView$labelTabSize";
import { CodeLineCells } from "./CodeLineCells";
import { substring as $eq$text$substring } from "../../utils/overflow";

export function CodeCompletionView$fit(text: string, columns: number) {
    if (CodeCompletionView$cellsOf(text) <= columns) return text;
    if (columns <= 1) return '…';
    let cells = new CodeLineCells(text, CodeCompletionView$labelTabSize);
    let end = 0;
    for (let i = 0; i < cells.count; i = i + 1 | 0) {
        let element = cells.elementAt(i);
        if ((element.cell + element.width | 0) > (columns - 1 | 0)) break;
        end = element.end;
    }
    return $eq$text$substring(text, 0, end) + '…';
}

