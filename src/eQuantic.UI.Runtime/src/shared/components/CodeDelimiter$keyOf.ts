import { CodeDelimiter$most } from "./CodeDelimiter$most";

export function CodeDelimiter$keyOf(word: string) {
    let key = 0;
    for (const c of word.split('')) key = (Math.imul(key, 31) + c.charCodeAt(0) | 0) & CodeDelimiter$most;
    return key;
}

