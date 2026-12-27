import { $eq } from "../runtime-exports";

export function CodeLineScan$pastSpace(line: string, index: number) {
    while (index < line.length && $eq.text.isWhiteSpace(line[index])) index = index + 1 | 0;
    return index;
}

