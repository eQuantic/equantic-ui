import { $eq } from "../runtime-exports";
import { CodeDiffer$diff } from "./CodeDiffer$diff";
import { CodeDiffer$maxRounds } from "./CodeDiffer$maxRounds";

export function CodeDiffer$bisect(a: number[], aLo: number, aHi: number, b: number[], bLo: number, bHi: number, removed: boolean[], added: boolean[]) {
    let n = aHi - aLo | 0;
    let m = bHi - bLo | 0;
    let maxD = Math.trunc(((n + m | 0) + 1 | 0) / 2);
    let reach = Math.min(maxD, CodeDiffer$maxRounds);
    let offset = reach;
    let length = Math.imul(2, reach) + 2 | 0;
    let forward = new Array(length).fill(0);
    let reverse = new Array(length).fill(0);
    for (let k = 0; k < length; k = k + 1 | 0) {
        { const $0 = forward, $1 = k, $2 = -1; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
        { const $0 = reverse, $1 = k, $2 = -1; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = $2); }
    }
    { const $0 = forward, $1 = offset + 1 | 0; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = 0); }
    { const $0 = reverse, $1 = offset + 1 | 0; ($0[$1 >= 0 && $1 < $0?.length ? $1 : $eq.collections.arrayIndex($0, $1)] = 0); }
    let delta = n - m | 0;
    let front = delta % 2 !== 0;
    let k1Start = 0;
    let k1End = 0;
    let k2Start = 0;
    let k2End = 0;
    for (let d = 0; d < maxD && d < CodeDiffer$maxRounds; d = d + 1 | 0) {
        for (let k1 = (-d | 0) + k1Start | 0; k1 <= (d - k1End | 0); k1 = k1 + 2 | 0) {
            let k1Offset = offset + k1 | 0;
            let x1 = k1 === (-d | 0) || k1 !== d && forward[k1Offset - 1 | 0] < forward[k1Offset + 1 | 0] ? forward[k1Offset + 1 | 0] : forward[k1Offset - 1 | 0] + 1 | 0;
            let y1 = x1 - k1 | 0;
            while (x1 < n && y1 < m && a[aLo + x1 | 0] === b[bLo + y1 | 0]) {
                x1 = x1 + 1 | 0;
                y1 = y1 + 1 | 0;
            }
            (forward[k1Offset >= 0 && k1Offset < forward?.length ? k1Offset : $eq.collections.arrayIndex(forward, k1Offset)] = x1);
            if (x1 > n) {
                k1End = k1End + 2 | 0;
            } else if (y1 > m) {
                k1Start = k1Start + 2 | 0;
            } else if (front) {
                let k2Offset = (offset + delta | 0) - k1 | 0;
                if (k2Offset >= 0 && k2Offset < length && reverse[k2Offset] !== -1 && x1 >= (n - reverse[k2Offset] | 0)) {
                    CodeDiffer$diff(a, aLo, aLo + x1 | 0, b, bLo, bLo + y1 | 0, removed, added);
                    CodeDiffer$diff(a, aLo + x1 | 0, aHi, b, bLo + y1 | 0, bHi, removed, added);
                    return;
                }
            }
        }
        for (let k2 = (-d | 0) + k2Start | 0; k2 <= (d - k2End | 0); k2 = k2 + 2 | 0) {
            let k2Offset = offset + k2 | 0;
            let x2 = k2 === (-d | 0) || k2 !== d && reverse[k2Offset - 1 | 0] < reverse[k2Offset + 1 | 0] ? reverse[k2Offset + 1 | 0] : reverse[k2Offset - 1 | 0] + 1 | 0;
            let y2 = x2 - k2 | 0;
            while (x2 < n && y2 < m && a[(aHi - x2 | 0) - 1 | 0] === b[(bHi - y2 | 0) - 1 | 0]) {
                x2 = x2 + 1 | 0;
                y2 = y2 + 1 | 0;
            }
            (reverse[k2Offset >= 0 && k2Offset < reverse?.length ? k2Offset : $eq.collections.arrayIndex(reverse, k2Offset)] = x2);
            if (x2 > n) {
                k2End = k2End + 2 | 0;
            } else if (y2 > m) {
                k2Start = k2Start + 2 | 0;
            } else if (!front) {
                let k1Offset = (offset + delta | 0) - k2 | 0;
                if (k1Offset >= 0 && k1Offset < length && forward[k1Offset] !== -1) {
                    let x1 = forward[k1Offset];
                    let y1 = x1 - (k1Offset - offset | 0) | 0;
                    if (x1 >= (n - x2 | 0)) {
                        CodeDiffer$diff(a, aLo, aLo + x1 | 0, b, bLo, bLo + y1 | 0, removed, added);
                        CodeDiffer$diff(a, aLo + x1 | 0, aHi, b, bLo + y1 | 0, bHi, removed, added);
                        return;
                    }
                }
            }
        }
    }
    for (let i = aLo; i < aHi; i = i + 1 | 0) (removed[i >= 0 && i < removed?.length ? i : $eq.collections.arrayIndex(removed, i)] = true);
    for (let j = bLo; j < bHi; j = j + 1 | 0) (added[j >= 0 && j < added?.length ? j : $eq.collections.arrayIndex(added, j)] = true);
}

