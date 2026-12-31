import { CodePatchHunk } from "./CodePatchHunk";
import { CodePatchLine } from "./CodePatchLine";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";

export function CodePatch$readHunk(lines: string[], at: number, header: [number, number, number, number, string], headerLine: string, hunks: CodePatchHunk[]) {
    let body: CodePatchLine[] = [];
    let original = 0;
    let modified = 0;
    let i = at;
    while (i < lines.length && (original < header[1] || modified < header[3])) {
        let line = lines[i];
        if (line.startsWith('\\')) {
            i = i + 1 | 0;
            continue;
        }
        let mark = line.length > 0 ? line[0] : ' ';
        let content = line.length > 0 ? line.slice(1) : '';
        if (mark === '-') {
            $eq$collections$listAdd(body, new CodePatchLine('removed', content));
            original = original + 1 | 0;
        } else if (mark === '+') {
            $eq$collections$listAdd(body, new CodePatchLine('added', content));
            modified = modified + 1 | 0;
        } else if (mark === ' ') {
            $eq$collections$listAdd(body, new CodePatchLine('context', content));
            original = original + 1 | 0;
            modified = modified + 1 | 0;
        } else break;
        i = i + 1 | 0;
    }
    while (i < lines.length && lines[i].startsWith('\\')) i = i + 1 | 0;
    let $n0: CodePatchHunk; 
    $eq$collections$listAdd(hunks, ($n0 = new CodePatchHunk(header[1] === 0 ? header[0] : header[0] - 1 | 0, header[1], header[3] === 0 ? header[2] : header[2] - 1 | 0, header[3], header[4], $eq$held(body, 'System.Collections.Generic.List`1[eQuantic.UI.Code.CodePatchLine]')), $n0.header = headerLine, $n0));
    return i;
}

