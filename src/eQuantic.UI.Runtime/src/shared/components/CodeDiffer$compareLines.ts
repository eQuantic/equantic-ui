import { CodeDiffer$diff } from "./CodeDiffer$diff";
import { CodeDiffer$idsOf } from "./CodeDiffer$idsOf";
import { CodeDiffer$innerChanges } from "./CodeDiffer$innerChanges";
import { CodeLineChange } from "./CodeLineChange";
import { dictionary as $eq$collections$dictionary } from "../../utils/dictionary";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";

export function CodeDiffer$compareLines(original: string[], modified: string[]) {
    let ids: any = $eq$collections$dictionary<string, number>();
    let a = CodeDiffer$idsOf(original, ids);
    let b = CodeDiffer$idsOf(modified, ids);
    let removed = new Array(a.length).fill(false);
    let added = new Array(b.length).fill(false);
    CodeDiffer$diff(a, 0, a.length, b, 0, b.length, removed, added);
    let changes: CodeLineChange[] = [];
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
        $eq$collections$listAdd(changes, new CodeLineChange(fromI, i - fromI | 0, fromJ, j - fromJ | 0, CodeDiffer$innerChanges(original, fromI, i - fromI | 0, modified, fromJ, j - fromJ | 0)));
    }
    return changes;
}

