import { CodePatch$range } from "./CodePatch$range";
import { indexOf as $eq$text$indexOf } from "../../utils/string-search";
import { split as $eq$text$split } from "../../utils/string-split";
import { trimStart as $eq$text$trimStart } from "../../utils/white-space";

export function CodePatch$header(line: string): [number, number, number, number, string] | null {
    let close = $eq$text$indexOf(line, ' @@', 3, 'ordinal');
    if (close < 0) return null;
    let parts = $eq$text$split(line.slice(3, close), ' ');
    if (parts.length !== 2 || !parts[0].startsWith('-') || !parts[1].startsWith('+')) return null;
    let original: any; let modified: any; 
    if (!((original = CodePatch$range(parts[0].slice(1))) != null) || !((modified = CodePatch$range(parts[1].slice(1))) != null)) return null;
    let section = (close + 3 | 0) < line.length ? $eq$text$trimStart(line.slice(close + 3 | 0)) : '';
    return [original[0], original[1], modified[0], modified[1], section];
}

