import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";

export function TsvCodec$parse(text: string) {
    let rows: string[][] = [];
    let row: string[] = [];
    let cell = '';
    let quoted = false;
    let i = 0;
    while (i < text.length) {
        let ch = text[i];
        if (quoted) {
            if (ch === '"') {
                if ((i + 1 | 0) < text.length && text[i + 1 | 0] === '"') {
                    cell += '"';
                    i = i + 2 | 0;
                    continue;
                }
                quoted = false;
                i = i + 1 | 0;
                continue;
            }
            cell += ch;
            i = i + 1 | 0;
            continue;
        }
        if (ch === '"' && cell.length === 0) {
            quoted = true;
            i = i + 1 | 0;
            continue;
        }
        if (ch === '\t') {
            $eq$collections$listAdd(row, cell);
            cell = '';
            i = i + 1 | 0;
            continue;
        }
        if (ch === '\r') {
            i = i + 1 | 0;
            continue;
        }
        if (ch === '\n') {
            $eq$collections$listAdd(row, cell);
            $eq$collections$listAdd(rows, row);
            row = [];
            cell = '';
            i = i + 1 | 0;
            continue;
        }
        cell += ch;
        i = i + 1 | 0;
    }
    if (cell.length > 0 || row.length > 0) {
        $eq$collections$listAdd(row, cell);
        $eq$collections$listAdd(rows, row);
    }
    return rows;
}

