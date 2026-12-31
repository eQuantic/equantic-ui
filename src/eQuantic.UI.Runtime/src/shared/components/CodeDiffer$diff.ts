import { $eq } from "../runtime-exports";
import { CodeDiffer$bisect } from "./CodeDiffer$bisect";

export function CodeDiffer$diff(a: number[], aLo: number, aHi: number, b: number[], bLo: number, bHi: number, removed: boolean[], added: boolean[]) {
    while (aLo < aHi && bLo < bHi && a[aLo] === b[bLo]) {
        aLo = aLo + 1 | 0;
        bLo = bLo + 1 | 0;
    }
    while (aLo < aHi && bLo < bHi && a[aHi - 1 | 0] === b[bHi - 1 | 0]) {
        aHi = aHi - 1 | 0;
        bHi = bHi - 1 | 0;
    }
    if (aLo === aHi) {
        for (let j = bLo; j < bHi; j = j + 1 | 0) (added[j >= 0 && j < added?.length ? j : $eq.collections.arrayIndex(added, j)] = true);
        return;
    }
    if (bLo === bHi) {
        for (let i = aLo; i < aHi; i = i + 1 | 0) (removed[i >= 0 && i < removed?.length ? i : $eq.collections.arrayIndex(removed, i)] = true);
        return;
    }
    CodeDiffer$bisect(a, aLo, aHi, b, bLo, bHi, removed, added);
}

