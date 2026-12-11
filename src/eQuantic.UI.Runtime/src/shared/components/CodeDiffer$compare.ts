import { CodeDiffer$compareLines } from "./CodeDiffer$compareLines";
import { CodeDocument } from "./CodeDocument";

export function CodeDiffer$compare(original: CodeDocument, modified: CodeDocument) {
    return CodeDiffer$compareLines(original.lines, modified.lines);
}

