import { CodePosition } from "./CodePosition";
import { CodeRange } from "./CodeRange";

export function CodeDiffer$span(texts: string[], lines: number[], columns: number[], from: number, to: number, end: CodePosition) {
    let start = from < texts.length ? new CodePosition(lines[from], columns[from]) : end;
    if (to === from) return new CodeRange(start);
    let last = to - 1 | 0;
    let finish = texts[last] === '\n' ? new CodePosition(lines[last] + 1 | 0, 0) : new CodePosition(lines[last], columns[last] + texts[last].length | 0);
    return new CodeRange(start, finish);
}

