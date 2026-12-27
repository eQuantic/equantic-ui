import { MarkdownRun } from "./MarkdownRun";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";

export function MarkdownParser$flushText(runs: MarkdownRun[], buffer: string) {
    if (buffer.length > 0) {
        let $n0: MarkdownRun; 
        $eq$collections$listAdd(runs, ($n0 = new MarkdownRun(), $n0.text = buffer, $n0));
    }
    return '';
}

