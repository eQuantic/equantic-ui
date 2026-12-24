import { $eq } from "../runtime-exports";

export function ZonePlacement$nearest(at: number, step: number) {
    return step > 0 ? Math.fround($eq.math.roundSingle(Math.fround(at / step)) * step) : $eq.math.roundSingle(at);
}

