import { Rect } from "../runtime-exports";
import { ArcFlight$along } from "./ArcFlight$along";

export function ArcFlight$at(begin: Rect, end: Rect, t: number) {
    if (t === 0) return begin;
    if (t === 1) return end;
    let left = begin.x;
    let top = begin.y;
    let right = left + begin.width;
    let bottom = top + begin.height;
    let endLeft = end.x;
    let endTop = end.y;
    let endRight = endLeft + end.width;
    let endBottom = endTop + end.height;
    let across = endLeft + endRight - left - right;
    let down = endTop + endBottom - top - bottom;
    let falls = across * down >= 0;
    let a = ArcFlight$along(left, falls ? top : bottom, endLeft, falls ? endTop : endBottom, t);
    let b = ArcFlight$along(right, falls ? bottom : top, endRight, falls ? endBottom : endTop, t);
    return new Rect(Math.fround(Math.min(a[0], b[0])), Math.fround(Math.min(a[1], b[1])), Math.fround(Math.abs(b[0] - a[0])), Math.fround(Math.abs(b[1] - a[1])));
}

