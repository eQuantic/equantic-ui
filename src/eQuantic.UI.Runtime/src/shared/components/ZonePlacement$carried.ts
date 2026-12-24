import { Point, Size } from "../runtime-exports";
import { ZonePlacement$furthest } from "./ZonePlacement$furthest";
import { ZonePlacement$nearest } from "./ZonePlacement$nearest";
import { ZonePlacement$snap } from "./ZonePlacement$snap";

export function ZonePlacement$carried(x: number, y: number, item: Size, zone: Size, step: Size) {
    let still = step.height > 0 && step.width <= 0 && ZonePlacement$furthest(zone.width, item.width, 0) < item.width;
    let level = step.width > 0 && step.height <= 0 && ZonePlacement$furthest(zone.height, item.height, 0) < item.height;
    return new Point(still ? ZonePlacement$snap(x, zone.width, item.width, 0) : ZonePlacement$nearest(x, step.width), level ? ZonePlacement$snap(y, zone.height, item.height, 0) : ZonePlacement$nearest(y, step.height));
}

