import { startsWith as $eq$text$startsWith } from "../../utils/string-search";
import { trim as $eq$text$trim } from "../../utils/white-space";

export function MarkdownParser$isAlignmentRow(line: string) {
    let t = $eq$text$trim(line);
    if (!$eq$text$startsWith(t, '|', 'ordinal')) return false;
    let hasDash = false;
    for (let i = 0; i < t.length; i = i + 1 | 0) {
        let ch = t[i];
        if (ch === '-') hasDash = true; else if (ch !== '|' && ch !== ':' && ch !== ' ') return false;
    }
    return hasDash;
}

