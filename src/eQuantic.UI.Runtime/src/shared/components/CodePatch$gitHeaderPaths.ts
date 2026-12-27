import { lastIndexOf as $eq$text$lastIndexOf } from "../../utils/string-search";
import { CodePatch$pathOf } from "./CodePatch$pathOf";

export function CodePatch$gitHeaderPaths(text: string): [string | null, string | null] {
    let split = $eq$text$lastIndexOf(text, ' b/', 'ordinal');
    if (split < 0) return [null, null];
    return [CodePatch$pathOf(text.slice(0, split)), CodePatch$pathOf(text.slice(split + 1 | 0))];
}

