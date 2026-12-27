import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { indexOf as $eq$text$indexOf, indexOfChar as $eq$text$indexOfChar } from "../../utils/string-search";
import { MarkdownParser$addLinkRuns } from "./MarkdownParser$addLinkRuns";
import { MarkdownParser$flushText } from "./MarkdownParser$flushText";
import { MarkdownParser$matchLink } from "./MarkdownParser$matchLink";
import { MarkdownRun } from "./MarkdownRun";

export function MarkdownParser$inline(text: string): MarkdownRun[] {
    let runs: MarkdownRun[] = [];
    if (!text) return runs;
    let buffer = '';
    let i = 0;
    while (i < text.length) {
        let c = text[i];
        if (c === '`') {
            let end = $eq$text$indexOfChar(text, '`', i + 1 | 0);
            if (end > i) {
                buffer = MarkdownParser$flushText(runs, buffer);
                let $n0: MarkdownRun; 
                $eq$collections$listAdd(runs, ($n0 = new MarkdownRun(), $n0.text = text.slice(i + 1 | 0, end), $n0.code = true, $n0));
                i = end + 1 | 0;
                continue;
            }
        } else if (c === '!' && (i + 1 | 0) < text.length && text[i + 1 | 0] === '[') {
            let image = MarkdownParser$matchLink(text, i + 1 | 0);
            if (image != null) {
                buffer = MarkdownParser$flushText(runs, buffer);
                MarkdownParser$addLinkRuns(runs, image.label.length === 0 ? image.href : image.label, image.href);
                i = image.end;
                continue;
            }
        } else if (c === '[') {
            let link = MarkdownParser$matchLink(text, i);
            if (link != null) {
                buffer = MarkdownParser$flushText(runs, buffer);
                MarkdownParser$addLinkRuns(runs, link.label, link.href);
                i = link.end;
                continue;
            }
        } else if (c === '*' && (i + 1 | 0) < text.length && text[i + 1 | 0] === '*') {
            let end = $eq$text$indexOf(text, '**', i + 2 | 0, 'ordinal');
            if (end > i) {
                buffer = MarkdownParser$flushText(runs, buffer);
                for (const run of $eq$collections$listWalk(MarkdownParser$inline(text.slice(i + 2 | 0, end)))) {
                    run.bold = true;
                    $eq$collections$listAdd(runs, run);
                }
                i = end + 2 | 0;
                continue;
            }
        } else if (c === '*') {
            let end = -1;
            for (let scan = i + 1 | 0; scan < text.length; scan = scan + 1 | 0) {
                if (text[scan] !== '*') continue;
                if ((scan + 1 | 0) < text.length && text[scan + 1 | 0] === '*') {
                    scan = scan + 1 | 0;
                    continue;
                }
                end = scan;
                break;
            }
            if (end > (i + 1 | 0)) {
                buffer = MarkdownParser$flushText(runs, buffer);
                for (const run of $eq$collections$listWalk(MarkdownParser$inline(text.slice(i + 1 | 0, end)))) {
                    run.italic = true;
                    $eq$collections$listAdd(runs, run);
                }
                i = end + 1 | 0;
                continue;
            }
        }
        buffer += c;
        i = i + 1 | 0;
    }
    MarkdownParser$flushText(runs, buffer);
    return runs;
}

