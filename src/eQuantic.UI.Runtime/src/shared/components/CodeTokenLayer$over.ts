import { $eq } from "../runtime-exports";
import { CodeToken } from "./CodeToken";
import { CodeTokenLayer$between } from "./CodeTokenLayer$between";

export function CodeTokenLayer$over(colours: CodeToken[], known: CodeToken[]) {
    if ($eq.collections.count(known) === 0) return colours;
    let laid: CodeToken[] = [];
    let at = 0;
    let next = 0;
    for (const token of $eq.collections.sequenceWalk(known)) {
        next = CodeTokenLayer$between(colours, next, at, token.start, laid);
        if (token.kind !== 'plain') $eq.collections.listAdd(laid, token);
        at = token.end;
    }
    CodeTokenLayer$between(colours, next, at, 2147483647, laid);
    return laid;
}

