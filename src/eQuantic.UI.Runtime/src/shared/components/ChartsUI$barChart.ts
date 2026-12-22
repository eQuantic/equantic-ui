import { BarChart } from "./BarChart";
import { CategoryAxis } from "./CategoryAxis";
import { ChartSeries } from "./ChartSeries";
import { ValueAxis } from "./ValueAxis";

export function ChartsUI$barChart(series: ChartSeries[], categories: CategoryAxis, values: ValueAxis | null = null, layout: string = 'grouped', orientation: string = 'vertical', title: string | null = null, subtitle: string | null = null, plotHeight: number = 240, key: string | null = null) {
    return new BarChart(series, categories, values, layout, orientation, title, subtitle, plotHeight, { key: key });
}

