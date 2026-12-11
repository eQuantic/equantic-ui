import { $eq, MarkdownParser$inline, MarkdownRun } from "../runtime-exports";

export function MarkdownParser$addLinkRuns(runs: MarkdownRun[], label: string, href: string) {
    let inner = MarkdownParser$inline(label);
    if (inner.length === 0) {
        let $n0: MarkdownRun; 
        $eq.collections.listAdd(runs, ($n0 = new MarkdownRun(), $n0.text = label, $n0.href = href, $n0));
        return;
    }
    for (const run of $eq.collections.listWalk(inner)) {
        run.href = href;
        $eq.collections.listAdd(runs, run);
    }
}

