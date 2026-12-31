import { $eq } from "../runtime-exports";
import { CodeToken } from "./CodeToken";

export function CodeTokenLayer$between(colours: CodeToken[], next: number, from: number, to: number, laid: CodeToken[]) {
    while (next < $eq.collections.count(colours) && $eq.collections.item(colours, next).end <= from) next = next + 1 | 0;
    for (let i = next; i < $eq.collections.count(colours) && $eq.collections.item(colours, i).start < to; i = i + 1 | 0) {
        let start = Math.max($eq.collections.item(colours, i).start, from);
        let end = Math.min($eq.collections.item(colours, i).end, to);
        if (end > start) $eq.collections.listAdd(laid, new CodeToken(start, end - start | 0, $eq.collections.item(colours, i).kind));
    }
    return next;
}

