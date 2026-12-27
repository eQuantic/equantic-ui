import { ColorToken, TextRun } from "../runtime-exports";
import { arraySet as $eq$collections$arraySet } from "../../utils/array-element";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { substring as $eq$text$substring } from "../../utils/overflow";

export function CodeCompletionView$marked(label: string, marks: number[], ink: ColorToken, accent: ColorToken) {
    let marked = new Array(label.length).fill(false);
    for (const at of $eq$collections$sequenceWalk(marks)) {
        if (at >= 0 && at < label.length) $eq$collections$arraySet(marked, at, true);
    }
    let runs: TextRun[] = [];
    let from = 0;
    for (let i = 1; i <= label.length; i = i + 1 | 0) {
        if (i < label.length && marked[i] === marked[from]) continue;
        $eq$collections$listAdd(runs, new TextRun($eq$text$substring(label, from, i - from | 0), marked[from] ? accent : ink, true));
        from = i;
    }
    return runs;
}

