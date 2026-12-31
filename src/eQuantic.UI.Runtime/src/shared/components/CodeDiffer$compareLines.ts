import { CodeDiffer$innerChanges } from "./CodeDiffer$innerChanges";
import { CodeDiffer$regions } from "./CodeDiffer$regions";
import { toArray as $eq$linq$toArray } from "../../utils/linq";
import * as $eq$query from "../../utils/query";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export function CodeDiffer$compareLines(original: string[], modified: string[]) {
    return $eq$linq$toArray($eq$query.select(CodeDiffer$regions(original, modified), (region) => $eq$withPatch(region, { inner: CodeDiffer$innerChanges(original, region.originalStart, region.originalCount, modified, region.modifiedStart, region.modifiedCount) })));
}

