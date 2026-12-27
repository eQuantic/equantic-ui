import { Rect } from "../runtime-exports";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";

export function ZonePlacement$neighbour(zones: Rect[], from: number, across: number, down: number) {
    if (from < 0 || from >= $eq$collections$count(zones)) return -1;
    let leaving = $eq$collections$item(zones, from);
    let fromX = Math.fround(leaving.x + Math.fround(leaving.width / 2));
    let fromY = Math.fround(leaving.y + Math.fround(leaving.height / 2));
    let best = -1;
    let bestScore = 0;
    for (let i = 0; i < $eq$collections$count(zones); i = i + 1 | 0) {
        if (i === from) continue;
        let zone = $eq$collections$item(zones, i);
        let x = Math.fround(zone.x + Math.fround(zone.width / 2));
        let y = Math.fround(zone.y + Math.fround(zone.height / 2));
        let along = across !== 0 ? Math.fround(Math.fround(x - fromX) * Math.fround(across)) : Math.fround(Math.fround(y - fromY) * Math.fround(down));
        if (along <= 0.5) continue;
        let aside = across !== 0 ? Math.abs(Math.fround(y - fromY)) : Math.abs(Math.fround(x - fromX));
        let score = Math.fround(along + Math.fround(aside * 2));
        if (best < 0 || score < bestScore) {
            best = i;
            bestScore = score;
        }
    }
    return best;
}

