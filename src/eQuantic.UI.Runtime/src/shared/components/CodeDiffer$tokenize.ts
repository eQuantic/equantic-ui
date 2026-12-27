import { item as $eq$collections$item } from "../../utils/collections";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { substring as $eq$text$substring } from "../../utils/overflow";
import { isWhiteSpace as $eq$text$isWhiteSpace } from "../../utils/white-space";
import { CodeDiffer$innerTokenLimit } from "./CodeDiffer$innerTokenLimit";
import { CodeDocument } from "./CodeDocument";

export function CodeDiffer$tokenize(lines: string[], start: number, count: number, texts: string[], tokenLines: number[], tokenColumns: number[]) {
    for (let line = start; line < (start + count | 0); line = line + 1 | 0) {
        if (line > start) {
            $eq$collections$listAdd(texts, '\n');
            $eq$collections$listAdd(tokenLines, line - 1 | 0);
            $eq$collections$listAdd(tokenColumns, $eq$collections$item(lines, line - 1 | 0).length);
            if (texts.length > CodeDiffer$innerTokenLimit) return false;
        }
        let text = $eq$collections$item(lines, line);
        let column = 0;
        while (column < text.length) {
            let begin = column;
            if (CodeDocument.isWordChar(text[column])) {
                while (column < text.length && CodeDocument.isWordChar(text[column])) column = column + 1 | 0;
            } else if ($eq$text$isWhiteSpace(text[column])) {
                while (column < text.length && $eq$text$isWhiteSpace(text[column])) column = column + 1 | 0;
            } else {
                column = column + ((column + 1 | 0) < text.length && (/^[\uD800-\uDBFF]$/.test(text[column]) && /^[\uDC00-\uDFFF]$/.test(text[column + 1 | 0])) ? 2 : 1) | 0;
            }
            $eq$collections$listAdd(texts, $eq$text$substring(text, begin, column - begin | 0));
            $eq$collections$listAdd(tokenLines, line);
            $eq$collections$listAdd(tokenColumns, begin);
            if (texts.length > CodeDiffer$innerTokenLimit) return false;
        }
    }
    return true;
}

