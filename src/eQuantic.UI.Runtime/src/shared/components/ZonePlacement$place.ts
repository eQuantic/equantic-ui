import { Point, Size, ZonePlacement$snap } from "../runtime-exports";

export function ZonePlacement$place(x: number, y: number, item: Size, zone: Size, step: Size) {
    return new Point(ZonePlacement$snap(x, zone.width, item.width, step.width), ZonePlacement$snap(y, zone.height, item.height, step.height));
}

