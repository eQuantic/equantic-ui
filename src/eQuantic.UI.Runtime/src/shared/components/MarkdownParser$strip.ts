import { $eq } from "../runtime-exports";
import { MarkdownParser$inline } from "./MarkdownParser$inline";

export function MarkdownParser$strip(text: string) {
    let flat = '';
    for (const run of $eq.collections.listWalk(MarkdownParser$inline(text))) flat += run.text ?? '';
    return flat;
}

