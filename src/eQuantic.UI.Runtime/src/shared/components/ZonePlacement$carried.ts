import { Point, Size } from "../runtime-exports";
import { ZonePlacement$furthest } from "./ZonePlacement$furthest";
import { ZonePlacement$nearest } from "./ZonePlacement$nearest";

export function ZonePlacement$carried(x: number, y: number, item: Size, zone: Size, step: Size) {
    let still = step.height > 0 && step.width <= 0 && ZonePlacement$furthest(zone.width, item.width, 0) <= 0;
    let level = step.width > 0 && step.height <= 0 && ZonePlacement$furthest(zone.height, item.height, 0) <= 0;
    return new Point(still ? 0 : ZonePlacement$nearest(x, step.width), level ? 0 : ZonePlacement$nearest(y, step.height));
}

