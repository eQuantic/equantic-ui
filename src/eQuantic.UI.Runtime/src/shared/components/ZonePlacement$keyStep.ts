import { ZonePlacement$furthest } from "./ZonePlacement$furthest";
import { roundSingle as $eq$math$roundSingle } from "../../utils/rounding";

export function ZonePlacement$keyStep(at: number, direction: number, extent: number, size: number, step: number) {
    if (step <= 0) return null;
    let next = Math.fround(Math.fround($eq$math$roundSingle(Math.fround(at / step)) * step) + Math.fround(Math.fround(direction) * step));
    if (next < Math.fround(-step / 2) || next > Math.fround(ZonePlacement$furthest(extent, size, step) + Math.fround(step / 2))) return null;
    return Math.max(0, Math.min(next, ZonePlacement$furthest(extent, size, step)));
}

