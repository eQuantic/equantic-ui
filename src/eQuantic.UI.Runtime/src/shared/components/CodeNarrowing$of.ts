import { CodeDocument } from "./CodeDocument";
import { CodeNarrowing$blanks } from "./CodeNarrowing$blanks";
import { CodeNarrowing$lines } from "./CodeNarrowing$lines";
import { CodeNarrowing$said } from "./CodeNarrowing$said";
import { CodeTextEdit } from "./CodeTextEdit";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";

export function CodeNarrowing$of(edits: CodeTextEdit[], document: CodeDocument) {
    let narrowed: CodeTextEdit[] = [];
    for (const edit of $eq$collections$sequenceWalk(edits)) {
        let from = document.textIn(edit.range);
        let written = CodeDocument.fromText(edit.text);
        let to = written.text;
        if (from === to) continue;
        if (from.length === 0 || to.length === 0) $eq$collections$listAdd(narrowed, edit); else if (CodeNarrowing$said(from) === CodeNarrowing$said(to)) CodeNarrowing$blanks(edit.range.start, from, to, narrowed); else CodeNarrowing$lines(edit.range.start, CodeDocument.fromText(from), written, narrowed);
    }
    return narrowed;
}

