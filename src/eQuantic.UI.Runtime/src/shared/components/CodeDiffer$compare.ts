import { CodeDiffer$compareLines, CodeDocument } from "../runtime-exports";

export function CodeDiffer$compare(original: CodeDocument, modified: CodeDocument) {
    return CodeDiffer$compareLines(original.lines, modified.lines);
}

