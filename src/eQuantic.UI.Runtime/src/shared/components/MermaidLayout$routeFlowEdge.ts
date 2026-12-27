import { MermaidArrowhead } from "./MermaidArrowhead";
import { MermaidEdge } from "./MermaidEdge";
import { MermaidLabel } from "./MermaidLabel";
import { MermaidLayout$addCurve } from "./MermaidLayout$addCurve";
import { MermaidPlacedNode } from "./MermaidPlacedNode";
import { MermaidScene } from "./MermaidScene";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";

export function MermaidLayout$routeFlowEdge(scene: MermaidScene, vertical: boolean, from: MermaidPlacedNode, to: MermaidPlacedNode, edge: MermaidEdge) {
    let x0 = null;
    let y0 = null;
    let x1 = null;
    let y1 = null;
    if (vertical) {
        x0 = Math.fround(from.x + Math.fround(from.w / 2));
        y0 = Math.fround(from.y + from.h);
        x1 = Math.fround(to.x + Math.fround(to.w / 2));
        y1 = to.y;
    } else {
        x0 = Math.fround(from.x + from.w);
        y0 = Math.fround(from.y + Math.fround(from.h / 2));
        x1 = to.x;
        y1 = Math.fround(to.y + Math.fround(to.h / 2));
    }
    let mid = vertical ? Math.fround(Math.fround(y0 + y1) / 2) : Math.fround(Math.fround(x0 + x1) / 2);
    if (vertical) {
        MermaidLayout$addCurve(scene, x0, y0, x0, mid, x1, mid, x1, y1);
        if (edge.arrow) {
            let $n0: MermaidArrowhead; 
            $eq$collections$listAdd(scene.arrows, ($n0 = new MermaidArrowhead(), $n0.x = x1, $n0.y = y1, $n0.direction = y1 >= mid ? 0 : 2, $n0));
        }
        if (edge.label.length > 0) {
            let $n1: MermaidLabel; 
            $eq$collections$listAdd(scene.labels, ($n1 = new MermaidLabel(), $n1.text = edge.label, $n1.x = Math.fround(Math.fround(x0 + x1) / 2), $n1.y = mid, $n1));
        }
    } else {
        MermaidLayout$addCurve(scene, x0, y0, mid, y0, mid, y1, x1, y1);
        if (edge.arrow) {
            let $n2: MermaidArrowhead; 
            $eq$collections$listAdd(scene.arrows, ($n2 = new MermaidArrowhead(), $n2.x = x1, $n2.y = y1, $n2.direction = x1 >= mid ? 1 : 3, $n2));
        }
        if (edge.label.length > 0) {
            let $n3: MermaidLabel; 
            $eq$collections$listAdd(scene.labels, ($n3 = new MermaidLabel(), $n3.text = edge.label, $n3.x = mid, $n3.y = Math.fround(Math.fround(y0 + y1) / 2), $n3));
        }
    }
}

