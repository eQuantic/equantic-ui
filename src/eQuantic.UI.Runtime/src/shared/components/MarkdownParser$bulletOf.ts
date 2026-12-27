import { startsWith as $eq$text$startsWith } from "../../utils/string-search";
import { trim as $eq$text$trim, trimStart as $eq$text$trimStart } from "../../utils/white-space";
import { MarkdownBulletMatch } from "./MarkdownBulletMatch";

export function MarkdownParser$bulletOf(line: string) {
    let t = $eq$text$trimStart(line);
    if ($eq$text$startsWith(t, '- ', 'ordinal') || $eq$text$startsWith(t, '* ', 'ordinal')) {
        let $n0: MarkdownBulletMatch; 
        return ($n0 = new MarkdownBulletMatch(), $n0.marker = '•', $n0.content = $eq$text$trim(t.slice(2)), $n0);
    }
    let digits = 0;
    while (digits < t.length && (/^\p{Nd}$/u.test(t[digits]))) digits = digits + 1 | 0;
    if (digits > 0 && (digits + 1 | 0) < t.length && t[digits] === '.' && t[digits + 1 | 0] === ' ') {
        let $n1: MarkdownBulletMatch; 
        return ($n1 = new MarkdownBulletMatch(), $n1.marker = t.slice(0, digits) + '.', $n1.content = $eq$text$trim(t.slice(digits + 2 | 0)), $n1);
    }
    return null;
}

