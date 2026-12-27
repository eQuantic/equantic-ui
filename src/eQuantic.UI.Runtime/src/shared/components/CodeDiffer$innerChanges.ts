import { CodeDiffer$diff } from "./CodeDiffer$diff";
import { CodeDiffer$idsOf } from "./CodeDiffer$idsOf";
import { CodeDiffer$span } from "./CodeDiffer$span";
import { CodeDiffer$tokenize } from "./CodeDiffer$tokenize";
import { CodeInnerChange } from "./CodeInnerChange";
import { CodePosition } from "./CodePosition";
import { item as $eq$collections$item } from "../../utils/collections";
import { dictionary as $eq$collections$dictionary } from "../../utils/dictionary";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";

export function CodeDiffer$innerChanges(original: string[], originalStart: number, originalCount: number, modified: string[], modifiedStart: number, modifiedCount: number) {
    if (originalCount === 0 || modifiedCount === 0) return [];
    let aTexts: string[] = [];
    let aLines: number[] = [];
    let aColumns: number[] = [];
    let bTexts: string[] = [];
    let bLines: number[] = [];
    let bColumns: number[] = [];
    if (!CodeDiffer$tokenize(original, originalStart, originalCount, aTexts, aLines, aColumns) || !CodeDiffer$tokenize(modified, modifiedStart, modifiedCount, bTexts, bLines, bColumns)) return [];
    let ids: any = $eq$collections$dictionary<string, number>();
    let a = CodeDiffer$idsOf(aTexts, ids);
    let b = CodeDiffer$idsOf(bTexts, ids);
    let removed = new Array(a.length).fill(false);
    let added = new Array(b.length).fill(false);
    CodeDiffer$diff(a, 0, a.length, b, 0, b.length, removed, added);
    let originalEnd = new CodePosition((originalStart + originalCount | 0) - 1 | 0, $eq$collections$item(original, (originalStart + originalCount | 0) - 1 | 0).length);
    let modifiedEnd = new CodePosition((modifiedStart + modifiedCount | 0) - 1 | 0, $eq$collections$item(modified, (modifiedStart + modifiedCount | 0) - 1 | 0).length);
    let inner: CodeInnerChange[] = [];
    let i = 0;
    let j = 0;
    while (i < a.length || j < b.length) {
        if (i < a.length && j < b.length && !removed[i] && !added[j]) {
            i = i + 1 | 0;
            j = j + 1 | 0;
            continue;
        }
        let fromI = i;
        let fromJ = j;
        while (i < a.length && removed[i]) i = i + 1 | 0;
        while (j < b.length && added[j]) j = j + 1 | 0;
        if (i === fromI && j === fromJ) throw $eq$exceptions$create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'The two sides of the diff lost their alignment.');
        $eq$collections$listAdd(inner, new CodeInnerChange(CodeDiffer$span(aTexts, aLines, aColumns, fromI, i, originalEnd), CodeDiffer$span(bTexts, bLines, bColumns, fromJ, j, modifiedEnd)));
    }
    return inner;
}

