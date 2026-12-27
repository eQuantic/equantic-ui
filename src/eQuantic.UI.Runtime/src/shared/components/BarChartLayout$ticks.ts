import { ChartSeries } from "./ChartSeries";
import { ValueAxis } from "./ValueAxis";
import { ValueScale$fixed } from "./ValueScale$fixed";
import { ValueScale$nice } from "./ValueScale$nice";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { unwrap as $eq$nullable$value } from "../../utils/nullable";

export function BarChartLayout$ticks(series: ChartSeries[], visible: boolean[], categoryCount: number, layout: string, axis: ValueAxis) {
    if ((axis.min != null) && (axis.max != null)) return ValueScale$fixed($eq$nullable$value(axis.min), $eq$nullable$value(axis.max), axis.ticks);
    let low = 0;
    let high = 0;
    for (let c = 0; c < categoryCount; c = c + 1 | 0) {
        let positive = 0;
        let negative = 0;
        for (let s = 0; s < $eq$collections$count(series); s = s + 1 | 0) {
            if (!$eq$collections$item(visible, s)) continue;
            let v = $eq$collections$item(series, s).at(c);
            if (layout === 'stacked') {
                if (v >= 0) positive += v; else negative += v;
            } else {
                if (v > high) high = v;
                if (v < low) low = v;
            }
        }
        if (layout === 'stacked') {
            if (positive > high) high = positive;
            if (negative < low) low = negative;
        }
    }
    if ((axis.min != null)) low = $eq$nullable$value(axis.min);
    if ((axis.max != null)) high = $eq$nullable$value(axis.max);
    return ValueScale$nice(low, high, axis.ticks);
}

