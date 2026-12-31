import { substring as $eq$text$substring } from "../../utils/overflow";
import { stringBuilder as $eq$text$stringBuilder } from "../../utils/string-builder";
import { isWhiteSpace as $eq$text$isWhiteSpace } from "../../utils/white-space";

export function CodeNarrowing$said(text: string) {
    let said = $eq$text$stringBuilder();
    let from = 0;
    for (let i = 0; i <= text.length; i = i + 1 | 0) {
        if (i < text.length && !$eq$text$isWhiteSpace(text[i])) continue;
        if (i > from) said.append($eq$text$substring(text, from, i - from | 0));
        from = i + 1 | 0;
    }
    return said.toString();
}

