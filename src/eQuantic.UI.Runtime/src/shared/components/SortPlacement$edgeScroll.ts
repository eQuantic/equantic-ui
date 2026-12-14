import { SortPlacement$edgeStep } from "./SortPlacement$edgeStep";
import { SortPlacement$edgeZone } from "./SortPlacement$edgeZone";

export function SortPlacement$edgeScroll(at: number, start: number, end: number) {
    if (at < Math.fround(start + SortPlacement$edgeZone)) return -Math.ceil(Math.fround(Math.fround(Math.fround(Math.fround(start + SortPlacement$edgeZone) - at) / SortPlacement$edgeZone) * SortPlacement$edgeStep));
    if (at > Math.fround(end - SortPlacement$edgeZone)) return Math.ceil(Math.fround(Math.fround(Math.fround(at - Math.fround(end - SortPlacement$edgeZone)) / SortPlacement$edgeZone) * SortPlacement$edgeStep));
    return 0;
}

