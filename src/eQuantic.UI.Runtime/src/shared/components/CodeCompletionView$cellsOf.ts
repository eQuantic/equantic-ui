import { CodeCompletionView$labelTabSize } from "./CodeCompletionView$labelTabSize";
import { CodeLineCells } from "./CodeLineCells";

export function CodeCompletionView$cellsOf(text: string) {
    return CodeLineCells.widthOf(text, CodeCompletionView$labelTabSize);
}

