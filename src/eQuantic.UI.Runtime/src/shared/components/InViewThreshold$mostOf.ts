import { InViewThreshold$rounding } from "./InViewThreshold$rounding";

export function InViewThreshold$mostOf(length: number, room: number): number {
    return room > InViewThreshold$rounding && room < length ? Math.fround(Math.fround(room - InViewThreshold$rounding) / length) : 1;
}

