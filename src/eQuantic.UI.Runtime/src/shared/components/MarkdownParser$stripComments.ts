import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { indexOf as $eq$text$indexOf, startsWith as $eq$text$startsWith } from "../../utils/string-search";
import { trimEnd as $eq$text$trimEnd, trimStart as $eq$text$trimStart } from "../../utils/white-space";

export function MarkdownParser$stripComments(lines: string[]) {
    let clean: string[] = [];
    let fenced = false;
    let open = false;
    for (let i = 0; i < lines.length; i = i + 1 | 0) {
        let line = lines[i];
        if ($eq$text$startsWith($eq$text$trimStart(line), '```', 'ordinal')) {
            fenced = !fenced;
            $eq$collections$listAdd(clean, line);
            continue;
        }
        if (fenced) {
            $eq$collections$listAdd(clean, line);
            continue;
        }
        let text = line;
        if (open) {
            let close = $eq$text$indexOf(text, '-->', 'ordinal');
            if (close < 0) {
                $eq$collections$listAdd(clean, '');
                continue;
            }
            text = text.slice(close + 3 | 0);
            open = false;
        }
        while (true) {
            let start = $eq$text$indexOf(text, '<!--', 'ordinal');
            if (start < 0) break;
            let end = $eq$text$indexOf(text, '-->', start, 'ordinal');
            if (end < 0) {
                text = text.slice(0, start);
                open = true;
                break;
            }
            text = text.slice(0, start) + text.slice(end + 3 | 0);
        }
        $eq$collections$listAdd(clean, $eq$text$trimEnd(text));
    }
    return clean;
}

