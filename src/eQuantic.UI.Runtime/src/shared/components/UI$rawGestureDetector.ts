import { $HitTestBehaviorValue, GestureRecognizerFactory, RawGestureDetector, VisualNode } from "../runtime-exports";

export function UI$rawGestureDetector(child: VisualNode, gestures: GestureRecognizerFactory[], behavior: $HitTestBehaviorValue = 'deferToChild') {
    return Object.assign(new RawGestureDetector(child, gestures), { behavior: behavior });
}

