import { Point, Size } from "../runtime-exports";
import { ZonePlacement$snap } from "./ZonePlacement$snap";

export function ZonePlacement$place(x: number, y: number, item: Size, zone: Size, step: Size) {
    return new Point(ZonePlacement$snap(x, zone.width, item.width, step.width), ZonePlacement$snap(y, zone.height, item.height, step.height));
}

