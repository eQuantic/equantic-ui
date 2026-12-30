import { $eq } from "../runtime-exports";
import { CodeDiffer$innerChanges } from "./CodeDiffer$innerChanges";
import { CodeDiffer$regions } from "./CodeDiffer$regions";
import { CodeLineChange } from "./CodeLineChange";

export function CodeDiffer$compareLines(original: string[], modified: string[]) {
    return $eq.linq.toArray($eq.query.select(CodeDiffer$regions(original, modified), (region: CodeLineChange) => $eq.withPatch(region, { inner: CodeDiffer$innerChanges(original, region.originalStart, region.originalCount, modified, region.modifiedStart, region.modifiedCount) })));
}

