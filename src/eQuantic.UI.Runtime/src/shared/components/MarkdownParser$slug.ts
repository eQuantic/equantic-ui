import { toLower as $eq$text$toLower } from "../../utils/casing";
import { MarkdownParser$strip } from "./MarkdownParser$strip";

export function MarkdownParser$slug(text: string) {
    let plain = $eq$text$toLower(MarkdownParser$strip(text), true);
    let slug = '';
    for (let i = 0; i < plain.length; i = i + 1 | 0) {
        let ch = plain[i];
        if ((/^\p{L}$/u.test(ch)) || (/^\p{Nd}$/u.test(ch))) slug += ch; else if (slug.length > 0 && slug[slug.length - 1] !== '-') slug += '-';
    }
    while (slug.length > 0 && slug[slug.length - 1] === '-') slug = slug.slice(0, slug.length - 1 | 0);
    return slug;
}

