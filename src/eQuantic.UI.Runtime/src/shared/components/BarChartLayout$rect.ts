import { Rect } from "../runtime-exports";
import { BarRect } from "./BarRect";

export function BarChartLayout$rect(vertical: boolean, across: number, category: number, series: number, position: number, thickness: number, low: number, high: number, negative: boolean, dataEnd: boolean) {
    let length = Math.fround(high - low);
    return vertical ? new BarRect(category, series, new Rect(position, Math.fround(across - high), thickness, length), negative, dataEnd) : new BarRect(category, series, new Rect(low, position, length, thickness), negative, dataEnd);
}

