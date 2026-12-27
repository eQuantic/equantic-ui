import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { trim as $eq$text$trim } from "../../utils/white-space";

export function MarkdownParser$splitRow(line: string) {
    let cells: string[] = [];
    let t = $eq$text$trim(line);
    if (t.length > 0 && t[0] === '|') t = t.slice(1);
    if (t.length > 0 && t[t.length - 1] === '|') t = t.slice(0, t.length - 1 | 0);
    let cell = '';
    let inCode = false;
    for (let i = 0; i < t.length; i = i + 1 | 0) {
        let ch = t[i];
        if (ch === '`') inCode = !inCode;
        if (ch === '|' && !inCode) {
            $eq$collections$listAdd(cells, $eq$text$trim(cell));
            cell = '';
            continue;
        }
        cell += ch;
    }
    $eq$collections$listAdd(cells, $eq$text$trim(cell));
    return cells;
}

