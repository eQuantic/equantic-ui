import { BarChart, CategoryAxis, ChartSeries, ValueAxis } from "../runtime-exports";

export function ChartsUI$barChart(series: ChartSeries[], categories: CategoryAxis, values: ValueAxis | null = null, layout: string = 'grouped', orientation: string = 'vertical', title: string | null = null, subtitle: string | null = null, plotHeight: number = 240) {
    return new BarChart(series, categories, values, layout, orientation, title, subtitle, plotHeight);
}

