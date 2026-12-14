import { $LoopEffectValue, LoopMotion, VisualNode } from "../runtime-exports";

export function UI$loopMotion(child: VisualNode, effect: $LoopEffectValue, fromX: number, toX: number, durationMs: number, hideAtRest: boolean = false) {
    return new LoopMotion(child, effect, fromX, toX, durationMs, { hideAtRest: hideAtRest });
}

