import { listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { MarkdownParser$inline } from "./MarkdownParser$inline";

export function MarkdownParser$strip(text: string) {
    let flat = '';
    for (const run of $eq$collections$listWalk(MarkdownParser$inline(text))) flat += run.text;
    return flat;
}

