import { ZonePlacement$furthest } from "./ZonePlacement$furthest";
import { roundSingle as $eq$math$roundSingle } from "../../utils/rounding";

export function ZonePlacement$snap(at: number, extent: number, size: number, step: number) {
    let snapped = step > 0 ? Math.fround($eq$math$roundSingle(Math.fround(at / step)) * step) : $eq$math$roundSingle(at);
    return Math.max(0, Math.min(snapped, ZonePlacement$furthest(extent, size, step)));
}

