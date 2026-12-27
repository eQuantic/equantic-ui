import { SortPlacement$depthRange } from "./SortPlacement$depthRange";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";

export function SortPlacement$depths(wants: number, above: number | null, below: number | null) {
    let [shallowest, deepest] = SortPlacement$depthRange(above, below);
    let first = Math.max(shallowest, Math.min(wants, deepest));
    let depths = [first];
    for (let depth = first - 1 | 0; depth >= shallowest; depth = depth - 1 | 0) $eq$collections$listAdd(depths, depth);
    for (let depth = first + 1 | 0; depth <= deepest; depth = depth + 1 | 0) $eq$collections$listAdd(depths, depth);
    return depths;
}

