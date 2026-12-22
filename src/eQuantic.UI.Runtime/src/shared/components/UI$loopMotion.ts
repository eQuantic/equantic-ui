import { $AnimationRepeatValue, $LoopEffectValue, Curve, LoopMotion, VisualNode } from "../runtime-exports";

export function UI$loopMotion(child: VisualNode, effect: $LoopEffectValue, from: number, to: number, durationMs: number, curve: Curve | null = null, repeat: $AnimationRepeatValue = 'restart', phase: number = 0, hideAtRest: boolean = false, key: string | null = null) {
    return Object.assign(new LoopMotion(child, effect, from, to, durationMs, curve, repeat, phase, hideAtRest), { key: key });
}

