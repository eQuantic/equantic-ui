import { ValueTicks } from "./ValueTicks";

export function BarChartLayout$tickOffset(ticks: ValueTicks, index: number, across: number) {
    return ticks.span <= 0 ? 0 : Math.fround(Math.fround(((ticks.at(index) - ticks.min) / ticks.span)) * across);
}

