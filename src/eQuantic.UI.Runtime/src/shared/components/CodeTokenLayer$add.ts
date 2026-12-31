import { $CodeTokenKindValue, $eq } from "../runtime-exports";
import { CodeToken } from "./CodeToken";

export function CodeTokenLayer$add(into: CodeToken[], start: number, length: number, kind: $CodeTokenKindValue) {
    if (length <= 0) return;
    if (into.length > 0 && into[into.length - 1].kind === kind && into[into.length - 1].end === start) {
        $eq.collections.listSet(into, into.length - 1, $eq.withPatch(into[into.length - 1], { length: into[into.length - 1].length + length | 0 }));
        return;
    }
    $eq.collections.listAdd(into, new CodeToken(start, length, kind));
}

