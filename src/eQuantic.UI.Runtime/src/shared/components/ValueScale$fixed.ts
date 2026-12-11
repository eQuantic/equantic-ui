import { ValueTicks } from "../runtime-exports";

export function ValueScale$fixed(min: number, max: number, ticks: number) {
    if (ticks < 2) ticks = 2;
    if (max <= min) max = min + 1;
    return new ValueTicks(min, max, (max - min) / (ticks - 1 | 0));
}

