import { Point, Size } from "../runtime-exports";
import { ZonePlacement$nearest } from "./ZonePlacement$nearest";
import { ZonePlacement$snap } from "./ZonePlacement$snap";

export function ZonePlacement$carried(x: number, y: number, item: Size, zone: Size, step: Size) {
    let free = step.width <= 0 && step.height <= 0;
    return new Point(free || step.width > 0 ? ZonePlacement$nearest(x, step.width) : ZonePlacement$snap(x, zone.width, item.width, step.width), free || step.height > 0 ? ZonePlacement$nearest(y, step.height) : ZonePlacement$snap(y, zone.height, item.height, step.height));
}

