import { ValueTicks } from "../runtime-exports";

export function BarChartLayout$tickOffset(ticks: ValueTicks, index: number, across: number) {
    return ticks.span <= 0 ? 0 : Math.fround(Math.fround(((ticks.at(index) - ticks.min) / ticks.span)) * across);
}

