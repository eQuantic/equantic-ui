import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeTextEdit } from "./CodeTextEdit";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { substring as $eq$text$substring } from "../../utils/overflow";
import { isWhiteSpace as $eq$text$isWhiteSpace } from "../../utils/white-space";

export function CodeNarrowing$blanks(at: CodePosition, from: string, to: string, edits: CodeTextEdit[]) {
    let line = at.line;
    let began = -at.column | 0;
    let i = 0;
    let j = 0;
    while (i < from.length || j < to.length) {
        let past = i;
        while (past < from.length && $eq$text$isWhiteSpace(from[past])) past = past + 1 | 0;
        let toPast = j;
        while (toPast < to.length && $eq$text$isWhiteSpace(to[toPast])) toPast = toPast + 1 | 0;
        while (i < past && j < toPast && from[i] === to[j]) {
            if (from[i] === '\n') {
                line = line + 1 | 0;
                began = i + 1 | 0;
            }
            i = i + 1 | 0;
            j = j + 1 | 0;
        }
        let end = past;
        let toEnd = toPast;
        while (end > i && toEnd > j && from[end - 1 | 0] === to[toEnd - 1 | 0]) {
            end = end - 1 | 0;
            toEnd = toEnd - 1 | 0;
        }
        let start = new CodePosition(line, i - began | 0);
        let differs = end > i || toEnd > j;
        let text = differs ? $eq$text$substring(to, j, toEnd - j | 0) : '';
        for (; i < past; i = i + 1 | 0) {
            if (i === end && differs) $eq$collections$listAdd(edits, new CodeTextEdit(new CodeRange(start, new CodePosition(line, i - began | 0)), text));
            if (from[i] !== '\n') continue;
            line = line + 1 | 0;
            began = i + 1 | 0;
        }
        if (end === past && differs) $eq$collections$listAdd(edits, new CodeTextEdit(new CodeRange(start, new CodePosition(line, i - began | 0)), text));
        j = toPast;
        while (i < from.length && j < to.length && !$eq$text$isWhiteSpace(from[i]) && !$eq$text$isWhiteSpace(to[j])) {
            i = i + 1 | 0;
            j = j + 1 | 0;
        }
    }
}

