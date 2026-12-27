import { asNumber as $eq$text$asNumber, stringFormatInvariant as $eq$text$stringFormatInvariant } from "../../utils/format";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { MermaidCurve } from "./MermaidCurve";
import { MermaidLayout$curvePad } from "./MermaidLayout$curvePad";
import { MermaidLayout$max4 } from "./MermaidLayout$max4";
import { MermaidLayout$min4 } from "./MermaidLayout$min4";
import { MermaidLayout$whole } from "./MermaidLayout$whole";
import { MermaidScene } from "./MermaidScene";

export function MermaidLayout$addCurve(scene: MermaidScene, x0: number, y0: number, c1x: number, c1y: number, c2x: number, c2y: number, x1: number, y1: number) {
    let sx = MermaidLayout$whole(x0);
    let sy = MermaidLayout$whole(y0);
    let k1x = MermaidLayout$whole(c1x);
    let k1y = MermaidLayout$whole(c1y);
    let k2x = MermaidLayout$whole(c2x);
    let k2y = MermaidLayout$whole(c2y);
    let ex = MermaidLayout$whole(x1);
    let ey = MermaidLayout$whole(y1);
    let minX = MermaidLayout$min4(sx, k1x, k2x, ex) - MermaidLayout$curvePad | 0;
    let maxX = MermaidLayout$max4(sx, k1x, k2x, ex) + MermaidLayout$curvePad | 0;
    let minY = MermaidLayout$min4(sy, k1y, k2y, ey) - MermaidLayout$curvePad | 0;
    let maxY = MermaidLayout$max4(sy, k1y, k2y, ey) + MermaidLayout$curvePad | 0;
    let $n0: MermaidCurve; 
    $eq$collections$listAdd(scene.curves, ($n0 = new MermaidCurve(), $n0.x = Math.fround(minX), $n0.y = Math.fround(minY), $n0.w = Math.fround(maxX - minX | 0), $n0.h = Math.fround(maxY - minY | 0), $n0.path = $eq$text$stringFormatInvariant('M {0} {1} C {2} {3}, {4} {5}, {6} {7}', $eq$text$asNumber(sx, 'int32'), $eq$text$asNumber(sy, 'int32'), $eq$text$asNumber(k1x, 'int32'), $eq$text$asNumber(k1y, 'int32'), $eq$text$asNumber(k2x, 'int32'), $eq$text$asNumber(k2y, 'int32'), $eq$text$asNumber(ex, 'int32'), $eq$text$asNumber(ey, 'int32')), $n0.viewBox = $eq$text$stringFormatInvariant('{0} {1} {2} {3}', $eq$text$asNumber(minX, 'int32'), $eq$text$asNumber(minY, 'int32'), $eq$text$asNumber(maxX - minX | 0, 'int32'), $eq$text$asNumber(maxY - minY | 0, 'int32')), $n0));
}

