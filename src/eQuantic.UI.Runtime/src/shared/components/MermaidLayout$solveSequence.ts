import { MermaidArrowhead } from "./MermaidArrowhead";
import { MermaidGraph } from "./MermaidGraph";
import { MermaidLabel } from "./MermaidLabel";
import { MermaidLayout$addSegment } from "./MermaidLayout$addSegment";
import { MermaidLayout$labelWidth } from "./MermaidLayout$labelWidth";
import { MermaidLayout$lifelineTop } from "./MermaidLayout$lifelineTop";
import { MermaidLayout$margin } from "./MermaidLayout$margin";
import { MermaidLayout$messageGap } from "./MermaidLayout$messageGap";
import { MermaidLayout$nodeHeight } from "./MermaidLayout$nodeHeight";
import { MermaidLayout$participantGap } from "./MermaidLayout$participantGap";
import { MermaidPlacedNode } from "./MermaidPlacedNode";
import { MermaidScene } from "./MermaidScene";
import { dictionary as $eq$collections$dictionary } from "../../utils/dictionary";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk } from "../../utils/list-version";
import { mapGet as $eq$mapGet, mapSet as $eq$mapSet } from "../../utils/overflow";

export function MermaidLayout$solveSequence(graph: MermaidGraph) {
    let scene = new MermaidScene();
    let centers: any = $eq$collections$dictionary<string, number>();
    let at = MermaidLayout$margin;
    for (const participant of $eq$collections$listWalk(graph.nodes)) {
        let w = MermaidLayout$labelWidth(participant.label, 28, 80, 220);
        let $n0: MermaidPlacedNode; 
        $eq$collections$listAdd(scene.nodes, ($n0 = new MermaidPlacedNode(), $n0.node = participant, $n0.x = at, $n0.y = MermaidLayout$margin, $n0.w = w, $n0.h = MermaidLayout$nodeHeight, $n0));
        $eq$mapSet(centers, participant.id, Math.fround(at + Math.fround(w / 2)));
        at = Math.fround(at + Math.fround(w + MermaidLayout$participantGap));
    }
    let bottom = Math.fround(Math.fround(Math.fround(MermaidLayout$margin + MermaidLayout$lifelineTop) + Math.fround(Math.fround(graph.messages.length) * MermaidLayout$messageGap)) + MermaidLayout$margin);
    for (const placed of $eq$collections$listWalk(scene.nodes)) {
        let x = Math.fround(placed.x + Math.fround(placed.w / 2));
        MermaidLayout$addSegment(scene, x, Math.fround(placed.y + placed.h), x, Math.fround(bottom - MermaidLayout$margin));
    }
    let y = Math.fround(Math.fround(MermaidLayout$margin + MermaidLayout$lifelineTop) + Math.fround(MermaidLayout$messageGap / 2));
    for (const message of $eq$collections$listWalk(graph.messages)) {
        let x0 = $eq$mapGet(centers, message.from);
        let x1 = $eq$mapGet(centers, message.to);
        if (x0 === x1) {
            MermaidLayout$addSegment(scene, x0, Math.fround(y - 12), Math.fround(x0 + 36), Math.fround(y - 12));
            MermaidLayout$addSegment(scene, Math.fround(x0 + 36), Math.fround(y - 12), Math.fround(x0 + 36), y);
            MermaidLayout$addSegment(scene, Math.fround(x0 + 36), y, x0, y);
            let $n1: MermaidArrowhead; 
            $eq$collections$listAdd(scene.arrows, ($n1 = new MermaidArrowhead(), $n1.x = x0, $n1.y = y, $n1.direction = 3, $n1));
            if (message.label.length > 0) {
                let $n2: MermaidLabel; 
                $eq$collections$listAdd(scene.labels, ($n2 = new MermaidLabel(), $n2.text = message.label, $n2.x = Math.fround(Math.fround(x0 + 36) + 12), $n2.y = Math.fround(y - 12), $n2));
            }
        } else {
            MermaidLayout$addSegment(scene, x0, y, x1, y);
            let $n3: MermaidArrowhead; 
            $eq$collections$listAdd(scene.arrows, ($n3 = new MermaidArrowhead(), $n3.x = x1, $n3.y = y, $n3.direction = x1 > x0 ? 1 : 3, $n3));
            if (message.label.length > 0) {
                let $n4: MermaidLabel; 
                $eq$collections$listAdd(scene.labels, ($n4 = new MermaidLabel(), $n4.text = message.label, $n4.x = Math.fround(Math.fround(x0 + x1) / 2), $n4.y = Math.fround(y - 12), $n4));
            }
        }
        y = Math.fround(y + MermaidLayout$messageGap);
    }
    scene.width = Math.fround(Math.fround(at - MermaidLayout$participantGap) + MermaidLayout$margin);
    scene.height = bottom;
    return scene;
}

