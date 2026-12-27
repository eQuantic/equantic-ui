import { $eq$text$isWhiteSpace, $eq$text$substring } from "../../semantics/core";
import { $eq$text$stringBuilder } from "../../semantics/text";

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

