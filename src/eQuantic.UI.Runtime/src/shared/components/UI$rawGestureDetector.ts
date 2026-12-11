import { $HitTestBehaviorValue, RawGestureDetector, VisualNode } from "../runtime-exports";
import { GestureRecognizerFactory } from "./GestureRecognizerFactory";

export function UI$rawGestureDetector(child: VisualNode, gestures: GestureRecognizerFactory[], behavior: $HitTestBehaviorValue = 'deferToChild') {
    return Object.assign(new RawGestureDetector(child, gestures), { behavior: behavior });
}

