import { $LoopEffectValue, LoopMotion, VisualNode } from "../runtime-exports";

export function UI$loopMotion(child: VisualNode, effect: $LoopEffectValue, fromX: number, toX: number, durationMs: number, hideAtRest: boolean = false, key: string | null = null) {
    return new LoopMotion(child, effect, fromX, toX, durationMs, { hideAtRest: hideAtRest, key: key });
}

