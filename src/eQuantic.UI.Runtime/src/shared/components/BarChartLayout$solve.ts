import { BarChartGeometry } from "./BarChartGeometry";
import { BarChartLayout$gap } from "./BarChartLayout$gap";
import { BarChartLayout$maxThickness } from "./BarChartLayout$maxThickness";
import { BarChartLayout$offset } from "./BarChartLayout$offset";
import { BarChartLayout$rect } from "./BarChartLayout$rect";
import { BarChartLayout$ticks } from "./BarChartLayout$ticks";
import { BarRect } from "./BarRect";
import { ChartSeries } from "./ChartSeries";
import { ValueAxis } from "./ValueAxis";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { held as $eq$held } from "../../utils/marks";

export function BarChartLayout$solve(series: ChartSeries[], visible: boolean[], categoryCount: number, layout: string, orientation: string, axis: ValueAxis, width: number, height: number) {
    let ticks = BarChartLayout$ticks(series, visible, categoryCount, layout, axis);
    let vertical = orientation === 'vertical';
    let along = vertical ? width : height;
    let across = vertical ? height : width;
    let baseValue = ticks.min > 0 ? ticks.min : ticks.max < 0 ? ticks.max : 0;
    let baseline = BarChartLayout$offset(ticks, baseValue, across);
    let shown: number[] = [];
    for (let s = 0; s < $eq$collections$count(series); s = s + 1 | 0) {
        if ($eq$collections$item(visible, s)) $eq$collections$listAdd(shown, s);
    }
    let slot = categoryCount === 0 ? along : Math.fround(along / Math.fround(categoryCount));
    let bars: BarRect[] = [];
    for (let c = 0; c < categoryCount; c = c + 1 | 0) {
        let categoryStart = Math.fround(Math.fround(c) * slot);
        if (layout === 'grouped') {
            let n = shown.length;
            if (n === 0) continue;
            let thickness = Math.min(BarChartLayout$maxThickness, Math.fround(Math.fround(slot - Math.fround(BarChartLayout$gap * Math.fround(n + 1 | 0))) / Math.fround(n)));
            if (thickness < 1) thickness = 1;
            let group = Math.fround(Math.fround(Math.fround(n) * thickness) + Math.fround(Math.fround(n - 1 | 0) * BarChartLayout$gap));
            let start = Math.fround(categoryStart + Math.fround(Math.fround(slot - group) / 2));
            for (let k = 0; k < n; k = k + 1 | 0) {
                let s = shown[k];
                let v = $eq$collections$item(series, s).at(c);
                let from = BarChartLayout$offset(ticks, baseValue, across);
                let to = BarChartLayout$offset(ticks, v, across);
                $eq$collections$listAdd(bars, BarChartLayout$rect(vertical, across, c, s, Math.fround(start + Math.fround(Math.fround(k) * Math.fround(thickness + BarChartLayout$gap))), thickness, Math.min(from, to), Math.max(from, to), v < baseValue, true));
            }
        } else {
            let thickness = Math.min(BarChartLayout$maxThickness, Math.fround(slot - Math.fround(2 * BarChartLayout$gap)));
            if (thickness < 1) thickness = 1;
            let position = Math.fround(categoryStart + Math.fround(Math.fround(slot - thickness) / 2));
            let lastPositive = -1;
            let lastNegative = -1;
            for (const s of $eq$collections$listWalk(shown)) {
                if ($eq$collections$item(series, s).at(c) >= 0) lastPositive = s; else lastNegative = s;
            }
            let positiveTop = baseValue;
            let negativeBottom = baseValue;
            for (const s of $eq$collections$listWalk(shown)) {
                let v = $eq$collections$item(series, s).at(c);
                let from = null;
                let to = null;
                let dataEnd = null;
                if (v >= 0) {
                    from = positiveTop;
                    to = positiveTop + v;
                    positiveTop = to;
                    dataEnd = s === lastPositive;
                } else {
                    to = negativeBottom;
                    from = negativeBottom + v;
                    negativeBottom = from;
                    dataEnd = s === lastNegative;
                }
                let low = BarChartLayout$offset(ticks, Math.min(from, to), across);
                let high = BarChartLayout$offset(ticks, Math.max(from, to), across);
                if (!dataEnd) {
                    if (v >= 0) high = Math.fround(high - BarChartLayout$gap); else low = Math.fround(low + BarChartLayout$gap);
                    if (high < low) high = low;
                }
                $eq$collections$listAdd(bars, BarChartLayout$rect(vertical, across, c, s, position, thickness, low, high, v < 0, dataEnd));
            }
        }
    }
    return new BarChartGeometry(width, height, orientation, ticks, vertical ? Math.fround(height - baseline) : baseline, $eq$held(bars, 'System.Collections.Generic.List`1[eQuantic.UI.Charts.BarRect]'));
}

