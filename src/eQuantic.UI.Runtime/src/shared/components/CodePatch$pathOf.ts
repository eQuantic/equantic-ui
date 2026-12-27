import { startsWith as $eq$text$startsWith } from "../../utils/string-search";

export function CodePatch$pathOf(text: string) {
    let tab = text.indexOf('\t');
    let path = tab < 0 ? text : text.slice(0, tab);
    if (path === '/dev/null') return null;
    if ($eq$text$startsWith(path, 'a/', 'ordinal') || $eq$text$startsWith(path, 'b/', 'ordinal')) return path.slice(2);
    return path;
}

