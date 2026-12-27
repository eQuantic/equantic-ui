import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { MermaidLayout$lineThickness } from "./MermaidLayout$lineThickness";
import { MermaidScene } from "./MermaidScene";
import { MermaidSegment } from "./MermaidSegment";

export function MermaidLayout$addSegment(scene: MermaidScene, x0: number, y0: number, x1: number, y1: number) {
    if (x0 === x1 && y0 === y1) return;
    if (x0 === x1) {
        let top = y0 < y1 ? y0 : y1;
        let h = y0 < y1 ? Math.fround(y1 - y0) : Math.fround(y0 - y1);
        let $n0: MermaidSegment; 
        $eq$collections$listAdd(scene.segments, ($n0 = new MermaidSegment(), $n0.x = Math.fround(x0 - Math.fround(MermaidLayout$lineThickness / 2)), $n0.y = top, $n0.w = MermaidLayout$lineThickness, $n0.h = h, $n0));
        return;
    }
    let left = x0 < x1 ? x0 : x1;
    let w = x0 < x1 ? Math.fround(x1 - x0) : Math.fround(x0 - x1);
    let $n1: MermaidSegment; 
    $eq$collections$listAdd(scene.segments, ($n1 = new MermaidSegment(), $n1.x = left, $n1.y = Math.fround(y0 - Math.fround(MermaidLayout$lineThickness / 2)), $n1.w = w, $n1.h = MermaidLayout$lineThickness, $n1));
}

