import { stringBuilder as $eq$text$stringBuilder } from "../../utils/string-builder";
import { indexOfChar as $eq$text$indexOfChar } from "../../utils/string-search";
import { SortWords$holeBetween } from "./SortWords$holeBetween";

export function SortWords$fill(text: string, holes: string[]) {
    let filled = $eq$text$stringBuilder(text.length);
    let at = 0;
    while (at < text.length) {
        let close = text[at] === '{' ? $eq$text$indexOfChar(text, '}', at + 1 | 0) : -1;
        let hole = close > (at + 1 | 0) ? SortWords$holeBetween(text, at + 1 | 0, close) : -1;
        if (hole >= 0 && hole < holes.length) {
            filled.append(holes[hole]);
            at = close + 1 | 0;
            continue;
        }
        filled.append(text[at]);
        at = at + 1 | 0;
    }
    return filled.toString();
}

