import { ChartSeries } from "./ChartSeries";

export function ChartsUI$chartSeries(Name$: string, Values$: number[], Slot$: number = -1) {
    return new ChartSeries(Name$, Values$, Slot$);
}

