import { $HitTestBehaviorValue, VisualNode } from "../runtime-exports";
import { GestureRecognizerFactory } from "./GestureRecognizerFactory";
import { RawGestureDetector } from "../raw-gesture-detector-node";

export function UI$rawGestureDetector(child: VisualNode, gestures: GestureRecognizerFactory[], behavior: $HitTestBehaviorValue = 'deferToChild', key: string | null = null) {
    return Object.assign(new RawGestureDetector(child, gestures), { behavior: behavior, key: key });
}

