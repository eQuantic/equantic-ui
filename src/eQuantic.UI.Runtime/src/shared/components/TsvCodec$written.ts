import { CellRef } from "./CellRef";
import { SheetDocument } from "./SheetDocument";
import { SheetRange } from "./SheetRange";
import { TsvCodec$escape } from "./TsvCodec$escape";
import { TsvCodec$maxLength } from "./TsvCodec$maxLength";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { join as $eq$text$join } from "../../utils/string-statics";

export function TsvCodec$written(document: SheetDocument, range: SheetRange, held: CellRef[]) {
    let bottom = range.topRow;
    let right = range.leftCol;
    for (const cell of $eq$collections$listWalk(held)) {
        bottom = Math.max(bottom, cell.row);
        right = Math.max(right, cell.col);
    }
    if (range.bottomRow < (document.rows - 1 | 0)) bottom = range.bottomRow;
    if (range.rightCol < (document.cols - 1 | 0)) right = range.rightCol;
    let texts: string[] = [];
    let length = ((bottom - range.topRow | 0) + 1 | 0) * ((right - range.leftCol | 0) + 1 | 0);
    for (const cell of $eq$collections$listWalk(held)) {
        let text = TsvCodec$escape(document.shown(cell));
        $eq$collections$listAdd(texts, text);
        length += text.length;
    }
    if (length > TsvCodec$maxLength) return '';
    let empty = '\t'.repeat(right - range.leftCol | 0);
    let lines: string[] = [];
    let at = 0;
    for (let row = range.topRow; row <= bottom; row = row + 1 | 0) {
        if (at === held.length || held[at].row > row) {
            $eq$collections$listAdd(lines, empty);
            continue;
        }
        let parts: string[] = [];
        let col = range.leftCol;
        for (; at < held.length && held[at].row === row; at = at + 1 | 0) {
            $eq$collections$listAdd(parts, '\t'.repeat(held[at].col - col | 0));
            $eq$collections$listAdd(parts, texts[at]);
            col = held[at].col;
        }
        $eq$collections$listAdd(parts, '\t'.repeat(right - col | 0));
        $eq$collections$listAdd(lines, $eq$text$join('', parts));
    }
    let written = $eq$text$join('\n', lines);
    let shorter = bottom < range.bottomRow || right < range.rightCol;
    return shorter || lines[lines.length - 1 | 0].length === 0 ? written + '\n' : written;
}

