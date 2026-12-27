import { MarkdownParser$inline } from "./MarkdownParser$inline";
import { MarkdownRun } from "./MarkdownRun";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";

export function MarkdownParser$addLinkRuns(runs: MarkdownRun[], label: string, href: string) {
    let inner = MarkdownParser$inline(label);
    if (inner.length === 0) {
        let $n0: MarkdownRun; 
        $eq$collections$listAdd(runs, ($n0 = new MarkdownRun(), $n0.text = label, $n0.href = href, $n0));
        return;
    }
    for (const run of $eq$collections$listWalk(inner)) {
        run.href = href;
        $eq$collections$listAdd(runs, run);
    }
}

