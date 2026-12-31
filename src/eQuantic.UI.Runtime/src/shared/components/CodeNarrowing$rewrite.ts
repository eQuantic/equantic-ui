import { CodeDiffer$innerChanges } from "./CodeDiffer$innerChanges";
import { CodeDocument } from "./CodeDocument";
import { CodeLineChange } from "./CodeLineChange";
import { CodeNarrowing$at } from "./CodeNarrowing$at";
import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";
import { CodeTextEdit } from "./CodeTextEdit";
import { count as $eq$collections$count } from "../../utils/collections";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { join as $eq$text$join } from "../../utils/string-statics";

export function CodeNarrowing$rewrite(origin: CodePosition, region: CodeLineChange, from: CodeDocument, to: CodeDocument, edits: CodeTextEdit[]) {
    const add = (range: CodeRange, text: string) => {
        return $eq$collections$listAdd(edits, new CodeTextEdit(new CodeRange(CodeNarrowing$at(origin, range.start), CodeNarrowing$at(origin, range.end)), text));
    };
    let first = region.originalStart;
    let past = first + region.originalCount | 0;
    let words = CodeDiffer$innerChanges(from.lines, first, region.originalCount, to.lines, region.modifiedStart, region.modifiedCount);
    if ($eq$collections$count(words) > 0) {
        for (const word of $eq$collections$sequenceWalk(words)) add(word.original, to.textIn(word.modified));
        return;
    }
    let written: string[] = [];
    for (let i = 0; i < region.modifiedCount; i = i + 1 | 0) $eq$collections$listAdd(written, to.line(region.modifiedStart + i | 0));
    let text = $eq$text$join('\n', written);
    if (past < from.lineCount) add(new CodeRange(new CodePosition(first, 0), new CodePosition(past, 0)), written.length === 0 ? '' : text + '\n'); else if (first > 0) add(new CodeRange(new CodePosition(first - 1 | 0, from.line(first - 1 | 0).length), from.end), written.length === 0 ? '' : '\n' + text); else add(new CodeRange(CodePosition.start, from.end), text);
}

