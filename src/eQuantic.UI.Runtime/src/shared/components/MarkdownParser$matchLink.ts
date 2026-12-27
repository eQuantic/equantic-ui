import { indexOfChar as $eq$text$indexOfChar } from "../../utils/string-search";
import { MarkdownLinkMatch } from "./MarkdownLinkMatch";

export function MarkdownParser$matchLink(text: string, open: number) {
    let close = $eq$text$indexOfChar(text, ']', open + 1 | 0);
    if (close <= open || (close + 1 | 0) >= text.length || text[close + 1 | 0] !== '(') return null;
    let hrefEnd = $eq$text$indexOfChar(text, ')', close + 2 | 0);
    if (hrefEnd <= close) return null;
    let $n0: MarkdownLinkMatch; 
    return ($n0 = new MarkdownLinkMatch(), $n0.label = text.slice(open + 1 | 0, close), $n0.href = text.slice(close + 2 | 0, hrefEnd), $n0.end = hrefEnd + 1 | 0, $n0);
}

