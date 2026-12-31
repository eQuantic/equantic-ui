import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { substring as $eq$text$substring } from "../../utils/overflow";

export function CodeCompletionRank$typedOver(line: string, start: CodePosition, caret: CodePosition, replacing: CodeRange | null) {
    let own: any; 
    let from = (own = replacing) != null && own.start.line === caret.line && own.start.column <= caret.column ? own.start.column : start.column;
    return caret.line === start.line && from <= caret.column ? $eq$text$substring(line, from, caret.column - from | 0) : '';
}

