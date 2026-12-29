import { ZonePlacement$furthest } from "./ZonePlacement$furthest";
import { ZonePlacement$nearest } from "./ZonePlacement$nearest";

export function ZonePlacement$snap(at: number, extent: number, size: number, step: number) {
    return Math.max(0, Math.min(ZonePlacement$nearest(at, step), ZonePlacement$furthest(extent, size, step)));
}

