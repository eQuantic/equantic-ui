import { $eq$withPatch } from "../../semantics/core";
import { $eq$linq$toArray, $eq$query } from "../../semantics/linq";
import { CodeDiffer$innerChanges } from "./CodeDiffer$innerChanges";
import { CodeDiffer$regions } from "./CodeDiffer$regions";

export function CodeDiffer$compareLines(original: string[], modified: string[]) {
    return $eq$linq$toArray($eq$query.select(CodeDiffer$regions(original, modified), (region) => $eq$withPatch(region, { inner: CodeDiffer$innerChanges(original, region.originalStart, region.originalCount, modified, region.modifiedStart, region.modifiedCount) })));
}

