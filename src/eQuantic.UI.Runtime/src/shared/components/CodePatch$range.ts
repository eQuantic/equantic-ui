import { intTryParse as $eq$num$intTryParse } from "../../utils/number-parse";

export function CodePatch$range(text: string): [number, number] | null {
    let comma = text.indexOf(',');
    let lineText = comma < 0 ? text : text.slice(0, comma);
    let countText = comma < 0 ? '1' : text.slice(comma + 1 | 0);
    let line: any; let count: any; 
    if (!((line = $eq$num$intTryParse(lineText, 'int')) !== undefined || ((line = 0), false)) || !((count = $eq$num$intTryParse(countText, 'int')) !== undefined || ((count = 0), false))) return null;
    return [line, count];
}

