import { CodeNarrowing$said } from "./CodeNarrowing$said";
import { count as $eq$collections$count } from "../../utils/collections";
import { listCapacity as $eq$collections$listCapacity } from "../../utils/list";
import { listAdd as $eq$collections$listAdd, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";

export function CodeNarrowing$eachSaid(lines: string[]) {
    let said: string[] = ($eq$collections$listCapacity($eq$collections$count(lines)), []);
    for (const line of $eq$collections$sequenceWalk(lines)) $eq$collections$listAdd(said, CodeNarrowing$said(line));
    return said;
}

