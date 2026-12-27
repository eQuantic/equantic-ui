import { $eq$collections$count, $eq$collections$listAdd, $eq$collections$listCapacity, $eq$collections$sequenceWalk } from "../../semantics/core";
import { CodeNarrowing$said } from "./CodeNarrowing$said";

export function CodeNarrowing$eachSaid(lines: string[]) {
    let said: string[] = ($eq$collections$listCapacity($eq$collections$count(lines)), []);
    for (const line of $eq$collections$sequenceWalk(lines)) $eq$collections$listAdd(said, CodeNarrowing$said(line));
    return said;
}

