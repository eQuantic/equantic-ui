import { ValueTicks } from "../runtime-exports";

export function BarChartLayout$offset(ticks: ValueTicks, value: number, across: number) {
    return ticks.span <= 0 ? 0 : Math.fround(Math.fround(((value - ticks.min) / ticks.span)) * across);
}

