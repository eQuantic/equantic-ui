import { CodeDiffer$regions } from "./CodeDiffer$regions";
import { CodeDocument } from "./CodeDocument";
import { CodeNarrowing$at } from "./CodeNarrowing$at";
import { CodeNarrowing$blanks } from "./CodeNarrowing$blanks";
import { CodeNarrowing$eachSaid } from "./CodeNarrowing$eachSaid";
import { CodeNarrowing$rewrite } from "./CodeNarrowing$rewrite";
import { CodePosition } from "./CodePosition";
import { CodeTextEdit } from "./CodeTextEdit";
import { sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";

export function CodeNarrowing$lines(origin: CodePosition, from: CodeDocument, to: CodeDocument, edits: CodeTextEdit[]) {
    let line = 0;
    let became = 0;
    for (const region of $eq$collections$sequenceWalk(CodeDiffer$regions(CodeNarrowing$eachSaid(from.lines), CodeNarrowing$eachSaid(to.lines)))) {
        for (; line < region.originalStart; line = line + 1 | 0, became = became + 1 | 0) CodeNarrowing$blanks(CodeNarrowing$at(origin, new CodePosition(line, 0)), from.line(line), to.line(became), edits);
        CodeNarrowing$rewrite(origin, region, from, to, edits);
        line = region.originalStart + region.originalCount | 0;
        became = region.modifiedStart + region.modifiedCount | 0;
    }
    for (; line < from.lineCount; line = line + 1 | 0, became = became + 1 | 0) CodeNarrowing$blanks(CodeNarrowing$at(origin, new CodePosition(line, 0)), from.line(line), to.line(became), edits);
}

