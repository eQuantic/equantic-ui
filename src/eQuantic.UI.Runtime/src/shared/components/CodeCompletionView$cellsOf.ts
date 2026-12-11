import { CodeCompletionView$labelTabSize, CodeLineCells } from "../runtime-exports";

export function CodeCompletionView$cellsOf(text: string) {
    return CodeLineCells.widthOf(text, CodeCompletionView$labelTabSize);
}

