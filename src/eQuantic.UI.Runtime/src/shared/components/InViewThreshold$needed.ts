import { InViewThreshold$mostOf } from "./InViewThreshold$mostOf";

export function InViewThreshold$needed(threshold: number, width: number, height: number, across: number, down: number): number {
    return Math.fround(Math.fround(threshold * InViewThreshold$mostOf(width, across)) * InViewThreshold$mostOf(height, down));
}

