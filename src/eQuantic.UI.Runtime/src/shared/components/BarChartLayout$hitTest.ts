import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { BarChartGeometry } from "./BarChartGeometry";
import { BarChartLayout$hitSlack } from "./BarChartLayout$hitSlack";

export function BarChartLayout$hitTest(geometry: BarChartGeometry, x: number, y: number) {
    let bars = geometry.bars;
    for (let i = 0; i < $eq$collections$count(bars); i = i + 1 | 0) {
        let box = $eq$collections$item(bars, i).box;
        if (x >= Math.fround(box.left - BarChartLayout$hitSlack) && x <= Math.fround(box.right + BarChartLayout$hitSlack) && y >= Math.fround(box.top - BarChartLayout$hitSlack) && y <= Math.fround(box.bottom + BarChartLayout$hitSlack)) return i;
    }
    return -1;
}

